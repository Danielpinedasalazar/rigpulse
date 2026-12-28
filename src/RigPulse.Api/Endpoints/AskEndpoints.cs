using Microsoft.Extensions.AI;      // for IChatClient, ChatMessage, AIFunctionFactory
using RigPulse.Api.Ai;              // for RigPulseTools
using RigPulse.Core.Dtos;           // for AskRequest, AskResponse
using RigPulse.Core.Kpis;               // for RunKpis
using Microsoft.EntityFrameworkCore;    // for AnyAsync, GroupBy queries
using RigPulse.Data;

namespace RigPulse.Api.Endpoints;

public static class AskEndpoints
{
    public static void MapAskEndpoints(this WebApplication app)
    {
        // POST /api/ask. chat and tools are handed to us from the toolbox.
        app.MapPost("/api/ask", async (
            AskRequest request,
            IChatClient chat,
            RigPulseTools tools,
            CancellationToken ct) =>
        {
            // Guardrail: no empty or huge questions.
            if (string.IsNullOrWhiteSpace(request.Question) || request.Question.Length > 500)
            {
                return Results.BadRequest("The question must have between 1 and 500 characters.");
            }

            // The conversation: first our rules (System), then the person's question (User).
            var messages = new List<ChatMessage>
            {
                // $""" ... """ = a text over several lines, with {variables} inside.
                // The model doesn't know what time it is, so we tell it.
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
                new(ChatRole.User, request.Question)
            };

            // The methods the model may call. AIFunctionFactory describes each one to it,
            // using the method name, its parameters and the [Description] texts.
            var options = new ChatOptions
            {
                // 0 = no randomness: the model takes its most likely choice every time.
                Temperature = 0,
                Tools =
                [
                    // the most used tool first
                    AIFunctionFactory.Create(tools.GetAlerts),
                    AIFunctionFactory.Create(tools.GetFleetStatus),
                    AIFunctionFactory.Create(tools.GetRunKpis),
                    AIFunctionFactory.Create(tools.CompareRuns)
                ]
            };

            // A token that cancels by itself after 60 seconds, or if the caller leaves.
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(60));

            try
            {
                // Ask. UseFunctionInvocation runs the tools the model requests,
                // gives it the results, and repeats until it writes a final answer.
                var response = await chat.GetResponseAsync(messages, options, timeout.Token);

                // (memory) look through all the messages for "call this tool" entries
                var toolsUsed = response.Messages
                    .SelectMany(m => m.Contents)        // all the parts of all messages
                    .OfType<FunctionCallContent>()      // keep only the tool calls
                    .Select(c => c.Name)                // their names
                    .Distinct()                         // no repeats
                    .ToList();

                return Results.Ok(new AskResponse(response.Text, toolsUsed));
            }
            // "when" = only if it was our 60 seconds, not the caller leaving
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                return Results.Problem("The model took too long.", statusCode: 504);
            }
            // Ollama is closed or unreachable
            catch (HttpRequestException)
            {
                return Results.Problem("Cannot reach the AI model. Is Ollama running?", statusCode: 503);
            }
        })
        // at most 10 questions per minute (the rule is defined in Program.cs)
        .RequireRateLimiting("ask");

        // GET /api/runs/{id}/report: a short summary of one run, written by the model
        app.MapGet("/api/runs/{id:guid}/report", async(
            Guid id,
            IChatClient chat,
            RigPulseTools tools,
            RigPulseDbContext db,
            CancellationToken ct
        ) =>
        {
            if (!await db.Runs.AnyAsync(r => r.Id == id, ct))
            {
                return Results.NotFound($"Run {id} does not exist.");
            }

           // "is not RunKpis run" = if it isn't a RunKpis, stop. If it is call it "run"
           if (await tools.GetRunKpis(id, ct) is not RunKpis run)
            {
                return Results.Ok(new { report = "No readings found for this run" });
            }

            // (database) count this run's alerts for each metric and severity
            var alerts = await db.Alerts
                .Where(a => a.RunId == id)
                .GroupBy(a => new { a.Metric, a.Severity })
                .Select(g => new { g.Key.Metric, g.Key.Severity, Count = g.Count()})
                .ToListAsync(ct);

                        // The 4 lines with numbers are written by C#, so they are always right.
            // First = the first item that matches (there is one per metric).
            var vibration = run.Metrics.First(m => m.Metric == "Vibration");
            var temperature = run.Metrics.First(m => m.Metric == "Temperature");

            // "is ... or ..." = matches any of these three names
            var others = run.Metrics.Where(m => m.Metric is "Rpm" or "Torque" or "WeightOnBit");

            // Sum = add up one number from each item
            var facts = $"""
                The run has {run.ReadingCount} readings and {alerts.Sum(a => a.Count)} alerts.
                Vibration: average {vibration.Average:F2}, maximum {vibration.Max:F2}, {vibration.AlarmCount} readings above the alarm limit.
                Temperature: average {temperature.Average:F2}, maximum {temperature.Max:F2}, {temperature.AlarmCount} readings above the alarm limit.
                {string.Join(", ", others.Select(m => $"{m.Metric} average {m.Average:F2}"))}: {others.Sum(m => m.AlarmCount)} readings above their limits.
                """;

                        // C# decides what matters: the metric with the most readings above its limit.
            var worst = run.Metrics.OrderByDescending(m => m.AlarmCount).First();

            // condition ? a : b = "if the condition is true use a, otherwise b"
            var priority = worst.AlarmCount > 0
                ? $"The metric to check first is {worst.Metric}."
                : "No metric is above its alarm limit.";

            var messages = new List<ChatMessage>
            {
                new(ChatRole.System, """
                    You advise drilling equipment technicians.
                    Write one short sentence of advice that agrees with the last line of the facts.
                    Do not repeat any numbers.
                    """),
                new(ChatRole.User, $"{facts}\n{priority}")
            };

            // same 60 second limit as /api/ask
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(60));

            try
            {
                // no ChatOptions here, so the model has no tools: it only writes
                var response = await chat.GetResponseAsync(messages,
                cancellationToken: timeout.Token);

                // our 4 lines, then the model's line. Trim = remove extra spaces and line breaks.
                return Results.Ok(new { report = $"{facts}\n{response.Text.Trim()}" });
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                return Results.Problem("The model took too long.", statusCode: 504);
            }
            catch (HttpRequestException)
            {
                return Results.Problem("Cannot reach the AI model. Is Ollama running?", statusCode: 503);
            }
        }).RequireRateLimiting("ask");
    }
}