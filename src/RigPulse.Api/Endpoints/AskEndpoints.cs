using Microsoft.Extensions.AI;      // for IChatClient, ChatMessage, AIFunctionFactory
using RigPulse.Api.Ai;              // for RigPulseTools
using RigPulse.Core.Dtos;           // for AskRequest, AskResponse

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
                    """),
                new(ChatRole.User, request.Question)
            };

            // The methods the model may call. AIFunctionFactory describes each one to it,
            // using the method name, its parameters and the [Description] texts.
            var options = new ChatOptions
            {
                Tools =
                [
                    AIFunctionFactory.Create(tools.GetFleetStatus),
                    AIFunctionFactory.Create(tools.GetRunKpis),
                    AIFunctionFactory.Create(tools.GetAlerts),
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
    }
}