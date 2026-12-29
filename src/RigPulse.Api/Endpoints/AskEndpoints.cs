using Microsoft.Extensions.AI;          // IChatClient, ChatMessage, ChatOptions and AI tools.
using RigPulse.Api.Ai;                  // RigPulseTools: functions the AI can use to obtain data.
using RigPulse.Core.Dtos;               // AskRequest and AskResponse.
using RigPulse.Core.Kpis;               // RunKpis: statistical summary of a drilling run.
using Microsoft.EntityFrameworkCore;    // Async database queries: AnyAsync, ToListAsync.
using RigPulse.Data;                    // RigPulseDbContext: access to the database.

namespace RigPulse.Api.Endpoints;

// Contains two AI endpoints:
// POST /api/ask: answers questions using tools to obtain data.
// GET /api/runs/{id}/report: generates a report with statistics and AI advice.
public static class AskEndpoints
{
    // Extension method: allows Program.cs to call app.MapAskEndpoints().
    public static void MapAskEndpoints(this WebApplication app)
    {
        // ============================================================
        // ENDPOINT 1: ASK THE AI A QUESTION
        // ============================================================

        app.MapPost("/api/ask", async (
            AskRequest request,       // Question received from the client's JSON body.
            IChatClient chat,         // Interface used to communicate with the AI model.
            RigPulseTools tools,      // C# methods the AI can use to retrieve real data.
            IConfiguration config,    // Reads settings: appsettings.json or environment variables.
            CancellationToken ct) =>  // Signals when the HTTP request is cancelled.
        {
            // IsNullOrWhiteSpace checks for null, empty or whitespace-only text.
            // || means OR: if either condition is true, reject the question.
            // If the first condition is true, Length is not evaluated.
            if (string.IsNullOrWhiteSpace(request.Question) || request.Question.Length > 500)
            {
                return Results.BadRequest("The question must have between 1 and 500 characters.");
            }

            // In Azure we set AI:Provider to "None", because there is no Ollama there.
            // On your Mac the setting doesn't exist (null), so this is skipped.
            if (config["AI:Provider"] == "None")
            {
                // [] = an empty list: no tools were used.
                return Results.Ok(new AskResponse("The AI runs in local mode, so it is off in this cloud demo.", []));
            }

            // Creates a new conversation for each HTTP request.
            // ChatMessage represents one message sent to or received from the AI.
            var messages = new List<ChatMessage>
            {
                // ChatRole.System: instructions that define how the AI should behave.
                // $ allows inserting C# values inside the string using {}.
                // """ allows writing a string across multiple lines.
                // UtcNow:O inserts the current UTC date and time in ISO 8601 format.
                new(ChatRole.System, $"""
                    You are the assistant of RigPulse, a drilling equipment monitor.
                    Answer only with data returned by the tools. Never invent numbers.
                    If the data is missing, say so. All the data is synthetic.
                    Keep answers short. The current time is {DateTimeOffset.UtcNow:O} (UTC).
                    "Today" means the last 24 hours: call GetAlerts without dates.
                    When asked which has the most, name that one first, with its number.
                    For anything about alerts, call GetAlerts.
                    If it has no entry for a metric, there were 0 alerts for that metric.
                    """),

                // ChatRole.User: the actual question written by the user.
                // request.Question comes from the AskRequest received above.
                new(ChatRole.User, request.Question)
            };

            // ChatOptions defines how the AI should generate its response
            // and which functions it is allowed to request.
            var options = new ChatOptions
            {
                // Lower temperature reduces randomness in the AI's answers.
                // 0 makes responses more consistent, but does not guarantee accuracy.
                Temperature = 0,

                // Registers the C# methods available to the AI.
                // AIFunctionFactory.Create converts each method into an AI-callable tool.
                // It describes the method and its parameters to the model.
                Tools =
                [
                    AIFunctionFactory.Create(tools.GetAlerts),       // Retrieves alerts.
                    AIFunctionFactory.Create(tools.GetFleetStatus),  // Retrieves equipment status.
                    AIFunctionFactory.Create(tools.GetRunKpis),      // Retrieves statistics for a run.
                    AIFunctionFactory.Create(tools.CompareRuns)      // Compares drilling runs.
                ]
            };

            // Creates a cancellation source linked to the original HTTP request.
            // The AI operation can now be cancelled by the client or by our timeout.
            // using automatically disposes the cancellation source when this block ends.
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);

            // Requests cancellation if the AI operation takes longer than 60 seconds.
            timeout.CancelAfter(TimeSpan.FromSeconds(60));

            // try: executes code that could fail.
            // catch: handles specific errors without crashing the request.
            try
            {
                // Sends the conversation and available tools to the AI model.
                // With function invocation configured, requested tools are executed in C#.
                // Their results are sent back to the AI so it can generate an answer.
                var response = await chat.GetResponseAsync(messages, options, timeout.Token);

                // Extracts the names of the function calls recorded in the AI response.
                var toolsUsed = response.Messages

                    // m represents one ChatMessage from the AI response.
                    // Each message can contain multiple contents: text, tool calls, etc.
                    // SelectMany combines all those contents into one collection.
                    .SelectMany(m => m.Contents)

                    // Keeps only FunctionCallContent objects, ignoring text and other content.
                    .OfType<FunctionCallContent>()

                    // c represents one FunctionCallContent object.
                    // c.Name is the name of the function requested by the AI.
                    .Select(c => c.Name)

                    // Removes repeated function names.
                    // Example: [GetAlerts, GetAlerts, GetFleetStatus]
                    // becomes [GetAlerts, GetFleetStatus].
                    .Distinct()

                    // Converts the result into a List<string> in memory.
                    .ToList();

                // Returns HTTP 200 with the AI's answer and the recorded tool names.
                // response.Text contains the text generated by the AI.
                return Results.Ok(new AskResponse(response.Text, toolsUsed));
            }

            // Handles cancellation only if the original HTTP request was NOT cancelled.
            // In this case, cancellation is treated as an AI timeout.
            // 504 = Gateway Timeout.
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                return Results.Problem("The model took too long.", statusCode: 504);
            }

            // Handles HTTP communication errors with the AI provider.
            // 503 = Service Unavailable.
            catch (HttpRequestException)
            {
                return Results.Problem("Cannot reach the AI model. Is Ollama running?", statusCode: 503);
            }
        })

        // Applies the rate-limiting policy named "ask", configured elsewhere.
        // Limits how frequently clients can call this endpoint.
        .RequireRateLimiting("ask");

        // ============================================================
        // ENDPOINT 2: GENERATE AN AI REPORT FOR A SPECIFIC RUN
        // ============================================================

        // {id:guid} = the URL must contain a valid GUID.
        // This id identifies a Run, not a Reading, Alert or Equipment.
        app.MapGet("/api/runs/{id:guid}/report", async(
            Guid id,                  // Run.Id received from the URL.
            IChatClient chat,         // Client used to communicate with the AI.
            RigPulseTools tools,      // Provides methods to retrieve drilling data.
            IConfiguration config,    // Reads settings: appsettings.json or environment variables.
            RigPulseDbContext db,     // Entity Framework context for database access.
            CancellationToken ct      // Signals HTTP request cancellation.
        ) =>
        {
            // r represents a Run entity from the database.
            // r.Id = the Run's primary key stored in the database.
            // id = the Run identifier received from the URL.
            // AnyAsync returns true if at least one matching Run exists.
            // ! reverses the result: enter the if when the Run does NOT exist.
            if (!await db.Runs.AnyAsync(r => r.Id == id, ct))
            {
                // $ allows inserting the requested id into the error message.
                // 404 = Not Found.
                return Results.NotFound($"Run {id} does not exist.");
            }

            // GetRunKpis retrieves the statistical summary for the requested Run.
            // "is not RunKpis run" checks whether the result is NOT a RunKpis object.
            // If it is a RunKpis object, C# stores it in the variable named run.
            if (await tools.GetRunKpis(id, ct) is not RunKpis run)
            {
                // Returns a message when no KPI summary is available.
                return Results.Ok(new { report = "No readings found for this run" });
            }

            // IMPORTANT: from here, "run" is a RunKpis object, NOT a Run entity.
            // It contains calculated statistics such as ReadingCount and Metrics.

            // --------------------------------------------------------
            // STEP 1: Retrieve and group the alerts from the database.
            // --------------------------------------------------------

            var alerts = await db.Alerts

                // a represents an Alert entity from the database.
                // a.RunId = foreign key identifying the Run that owns the alert.
                // id = Run.Id received from the URL.
                .Where(a => a.RunId == id)

                // Groups alerts that have the same Metric AND Severity.
                // new { ... } creates an anonymous object used as the grouping key.
                // Example: Vibration + Critical, Vibration + Warning.
                .GroupBy(a => new { a.Metric, a.Severity })

                // g represents one group of alerts with the same metric and severity.
                // g.Key contains the properties used to create that group.
                // g.Count() counts how many alerts belong to that group.
                .Select(g => new { g.Key.Metric, g.Key.Severity, Count = g.Count()})

                // Executes the SQL query and stores its results in a list in memory.
                .ToListAsync(ct);

            // Equivalent SQL (conceptually):
            // SELECT Metric, Severity, COUNT(*) AS Count
            // FROM Alerts
            // WHERE RunId = @id
            // GROUP BY Metric, Severity;

            // --------------------------------------------------------
            // STEP 2: Extract the statistics for each sensor.
            // --------------------------------------------------------

            // run.Metrics contains the calculated statistics for each sensor.
            // m represents one metric summary, not an individual Reading.
            // First returns the first matching element and throws if none exists.
            var vibration = run.Metrics.First(m => m.Metric == "Vibration");
            var temperature = run.Metrics.First(m => m.Metric == "Temperature");

            // Where filters the metrics, keeping only RPM, Torque and WeightOnBit.
            // "is ... or ..." checks whether the metric matches any of these names.
            // These LINQ operations work in memory, not in the database.
            var others = run.Metrics.Where(m => m.Metric is "Rpm" or "Torque" or "WeightOnBit");

            // --------------------------------------------------------
            // STEP 3: Build the report using calculated data.
            // --------------------------------------------------------

            // $""" creates a multiline string that can include C# expressions.
            // run.ReadingCount = total readings included in the RunKpis summary.
            // alerts.Sum(a => a.Count) = total alerts across all alert groups.
            // F2 formats a number with two decimal places: 12.345 becomes 12.35.
            // AlarmCount = number of readings above a metric's alarm limit.

            // string.Join combines multiple strings using a separator.
            // others.Select creates one string per metric with its name and average.
            // Example: "Rpm average 120.00, Torque average 450.00".

            var facts = $"""
                The run has {run.ReadingCount} readings and {alerts.Sum(a => a.Count)} alerts.
                Vibration: average {vibration.Average:F2}, maximum {vibration.Max:F2}, {vibration.AlarmCount} readings above the alarm limit.
                Temperature: average {temperature.Average:F2}, maximum {temperature.Max:F2}, {temperature.AlarmCount} readings above the alarm limit.
                {string.Join(", ", others.Select(m => $"{m.Metric} average {m.Average:F2}"))}: {others.Sum(m => m.AlarmCount)} readings above their limits.
                """;
            
            // Without AI we can still return the facts, because C# calculated them.
            // Only the advice line is missing.
            if (config["AI:Provider"] == "None")
            {
                return Results.Ok(new { report = facts });
            }

            // Note: AlarmCount counts high sensor values, not stored Alert records.
            // One Reading can exceed multiple sensor limits and be counted multiple times.

            // --------------------------------------------------------
            // STEP 4: Identify which metric needs attention first.
            // --------------------------------------------------------

            // OrderByDescending sorts metrics from highest to lowest AlarmCount.
            // First selects the metric with the most readings above its alarm limit.
            // worst is a metric summary object, not an individual sensor reading.
            var worst = run.Metrics.OrderByDescending(m => m.AlarmCount).First();

            // Ternary operator: condition ? valueIfTrue : valueIfFalse.
            // If at least one reading exceeded a limit, identify the worst metric.
            // Otherwise, indicate that no metric exceeded its alarm limit.
            var priority = worst.AlarmCount > 0
                ? $"The metric to check first is {worst.Metric}."
                : "No metric is above its alarm limit.";

            // --------------------------------------------------------
            // STEP 5: Prepare the AI conversation.
            // --------------------------------------------------------

            // Unlike /api/ask, this endpoint calculates all statistics in C# first.
            // The AI only receives those facts and generates a short recommendation.
            var messages = new List<ChatMessage>
            {
                // System message: defines the AI's responsibility and restrictions.
                new(ChatRole.System, """
                    You advise drilling equipment technicians.
                    Write one short sentence of advice that agrees with the last line of the facts.
                    Do not repeat any numbers.
                    """),

                // User message: contains the calculated facts and priority.
                // \n inserts a new line between both strings.
                new(ChatRole.User, $"{facts}\n{priority}")
            };

            // Links the HTTP request cancellation with a separate AI timeout.
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);

            // The 60-second timeout starts here, after the database queries.
            timeout.CancelAfter(TimeSpan.FromSeconds(60));

            // --------------------------------------------------------
            // STEP 6: Generate the advice and return the final report.
            // --------------------------------------------------------

            try
            {
                // Sends the calculated facts to the AI and waits for its advice.
                // No additional tools are registered in this call.
                // cancellationToken: explicitly names the parameter being supplied.
                var response = await chat.GetResponseAsync(messages,
                    cancellationToken: timeout.Token);

                // response.Text contains the advice generated by the AI.
                // Trim() removes unnecessary whitespace from the beginning and end.
                // Combines the calculated facts with the AI's advice.
                // new { report = ... } creates an anonymous object returned as JSON.
                return Results.Ok(new { report = $"{facts}\n{response.Text.Trim()}" });
            }

            // If the AI operation is cancelled but the HTTP request is still active,
            // treat the cancellation as a timeout and return HTTP 504.
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                return Results.Problem("The model took too long.", statusCode: 504);
            }

            // Returns HTTP 503 if communication with the AI provider fails.
            catch (HttpRequestException)
            {
                return Results.Problem("Cannot reach the AI model. Is Ollama running?", statusCode: 503);
            }
        })

        // Both AI endpoints share the same named rate-limiting policy.
        .RequireRateLimiting("ask");
    }
}
