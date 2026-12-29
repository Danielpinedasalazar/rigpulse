// AskAi owns the text being edited and a local history of successful answers.
// The API receives one question per request.
// Earlier exchanges are displayed only in this mounted page.
import { useState } from 'react'                      // Remember values between renders.
import { useMutation } from '@tanstack/react-query'   // Track an operation started by the user.
import Markdown from 'react-markdown'                 // Render the model’s Markdown answer.
import { askQuestion } from '../api'                  // HTTP functions that call the C# API.
import type { AskResponse } from '../types'           // TypeScript shapes for API data.

// ------------------------------------------------------------
// STEP 1: Prepare the sample questions and response type.
// ------------------------------------------------------------

// Keep the fixed prompts outside the component so each render reuses the same array.
// A suggestion uses the same send function as a typed question.
const SUGGESTIONS = [
    'Which machine had the most vibration alerts today?',
    'What is the status of the fleet?',
    'How many critical alerts were there today?',
    'What are the KPIs of the latest run of Rig Alpha?',
]

// The intersection operator & requires both the AskResponse properties and a question
// string.
// Each entry therefore has question, answer and toolsUsed.
type Exchange = AskResponse & { question: string }

export function AskAi() {

    // ------------------------------------------------------------
    // STEP 2: Keep the text field and displayed history in memory.
    // ------------------------------------------------------------

    // An empty string initializes the controlled input.
    // Exchange[] gives the empty history array an element type.
    // Setters schedule a render with the new state.
    const [input, setInput] = useState('')

    const [history, setHistory] = useState<Exchange[]>([])

    // ------------------------------------------------------------
    // STEP 3: Define what happens after a successful answer.
    // ------------------------------------------------------------

    // useMutation tracks a request that starts on demand.
    // Passing askQuestion by name registers the function without making a request yet.
    const ask = useMutation({
        mutationFn: askQuestion,      // Pass the question to POST /api/ask.
        // data is the server's AskResponse and question is the argument originally passed to mutate.
        // This preserves the submitted question even if the user has started typing a different one.
        onSuccess: (data, question) =>  // data is AskResponse. question is the original input.
            // Array spread copies earlier exchanges.
            // Object spread combines the submitted question with answer and toolsUsed.
            // Return a new array so React can detect the update.
            setHistory(previous => [...previous, { question, ...data }]),
    })

    // ------------------------------------------------------------
    // STEP 4: Validate and submit one question.
    // ------------------------------------------------------------

    // trim removes surrounding whitespace for the emptiness check. ! rejects an empty result and
    // || also blocks a second send while pending.
    // The original untrimmed string is sent.
    function send(question: string) {
        if (!question.trim() || ask.isPending) return

        // Start the request and clear the field immediately.
        // The mutation retains the submitted text as variables.
        // Only successful responses are added to history.
        ask.mutate(question)
        setInput('')
    }

    // ------------------------------------------------------------
    // STEP 5: Render the suggested prompts and previous exchanges.
    // ------------------------------------------------------------

    return (
        <div className="max-w-3xl">
            <h2 className="mb-4 text-xl font-semibold">Ask AI</h2>

            <div className="mb-4 flex flex-wrap gap-2">
                {/* Each unique prompt is both a key and visible button text. The arrow callback
                    delays send until a click. Calling send directly in JSX would run it during
                    rendering. */}
                {SUGGESTIONS.map(suggestion => (
                    <button
                        key={suggestion}
                        className="rounded-full border border-neutral-700 px-3 py-1 text-sm hover:bg-neutral-800"
                        onClick={() => send(suggestion)}
                    >
                        {suggestion}
                    </button>
                ))}
            </div>

            {/* map receives each exchange and its position. The index remains stable while
                history only grows at the end. Reordering or deleting items would make a
                permanent ID preferable. */}
            {history.map((item, index) => (
                <div key={index} className="mb-4">
                    <p className="mb-2 font-semibold">{item.question}</p>

                    <div className="rounded-xl border border-neutral-800 bg-neutral-900 p-4 [&_ul]:list-disc [&_ul]:pl-5 [&_ol]:list-decimal [&_ol]:pl-5">
                        {/* The API returns answer text. Markdown converts formatting such as
                            lists into React elements. The parent Tailwind selectors style
                            nested unordered and ordered lists. */}
                        <Markdown>{item.answer}</Markdown>

                        {/* Display the distinct tool names supplied by the API as badges. An
                            empty toolsUsed array gets an explicit fallback. */}
                        <div className="mt-3 flex gap-2 text-xs text-neutral-400">
                            Tools used:
                            {item.toolsUsed.length === 0 && <span>none</span>}
                            {item.toolsUsed.map(tool => (
                                <span key={tool} className="rounded-full bg-neutral-800 px-2">{tool}</span>
                            ))}
                        </div>
                    </div>
                </div>
            ))}

            {/* The pending label uses the submitted variables while the field can already be
                empty. A rejected request displays the Error message thrown by api.ts. */}
            {ask.isPending && <p className="mb-4 text-neutral-400">Thinking about "{ask.variables}"...</p>}

            {ask.isError && <p className="mb-4 text-red-500">{ask.error.message}</p>}

            {/* ------------------------------------------------------------
                STEP 6: Handle typed questions and form submission.
                ------------------------------------------------------------ */}

            {/* A form handles Enter and a submit-button click through one callback.
                preventDefault stops the native page navigation so state and the SignalR
                connection survive. */}
            <form
                className="flex gap-2"
                onSubmit={event => {
                    event.preventDefault()   // Keep this page mounted.
                    send(input)              // Use the same validation as a suggestion button.
                }}
            >
                {/* The rendered value comes from input state. Each edit calls setInput with the
                    current DOM text. The 500-character cap mirrors the API's length check. */}
                <input
                    className="flex-1 rounded-lg border border-neutral-800 bg-neutral-900 p-2"
                    value={input}                                      // React state supplies the displayed text.
                    onChange={event => setInput(event.target.value)}   // Copy the edited string into state.
                    maxLength={500}                                    // Same limit enforced by the C# endpoint.
                    placeholder="Ask about your machines"
                />
                {/* type="submit" triggers the form handler. The pending flag disables this
                    button until the request settles. send also guards the suggestion buttons. */}
                <button
                    type="submit"
                    className="rounded-lg bg-neutral-100 px-4 text-neutral-900 disabled:opacity-50"
                    disabled={ask.isPending}      // Reject duplicate submissions during a request.
                >
                    Send
                </button>
            </form>
        </div>
    )
}
