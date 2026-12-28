import { useState } from 'react'
import { useMutation } from '@tanstack/react-query'
// Markdown = a component that turns "**bold**" and "- item" into real bold text and lists.
import Markdown from 'react-markdown'
import { askQuestion } from '../api'
import type { AskResponse } from '../types'

// Questions that your 4 tools can answer, shown as buttons.
const SUGGESTIONS = [
    'Which machine had the most vibration alerts today?',
    'What is the status of the fleet?',
    'How many critical alerts were there today?',
    'What are the KPIs of the latest run of Rig Alpha?',
]

// One finished exchange: the answer's fields plus the question.
// "&" = combine two types into one.
type Exchange = AskResponse & { question: string }

export function AskAi() {
    // What is written in the text box.
    const [input, setInput] = useState('')

    // The questions already answered, oldest first.
    const [history, setHistory] = useState<Exchange[]>([])

    // useMutation: runs only when we call ask.mutate(...), not by itself like useQuery.
    const ask = useMutation({
        mutationFn: askQuestion,
        // data = the answer. question = what we passed to mutate.
        onSuccess: (data, question) =>
            // a new array: the previous ones plus this exchange
            setHistory(previous => [...previous, { question, ...data }]),
    })

    // Used by both the form and the suggestion buttons.
    function send(question: string) {
        // trim = remove spaces at both ends. Ignore empty text and double sends.
        if (!question.trim() || ask.isPending) return

        ask.mutate(question)
        setInput('')            // empty the text box
    }

    return (
        <div className="max-w-3xl">
            <h2 className="mb-4 text-xl font-semibold">Ask AI</h2>

            <div className="mb-4 flex flex-wrap gap-2">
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

            {/* index is fine as a key: items are only added at the end. */}
            {history.map((item, index) => (
                <div key={index} className="mb-4">
                    <p className="mb-2 font-semibold">{item.question}</p>

                    <div className="rounded-xl border border-neutral-800 bg-neutral-900 p-4 [&_ul]:list-disc [&_ul]:pl-5 [&_ol]:list-decimal [&_ol]:pl-5">
                        <Markdown>{item.answer}</Markdown>

                        {/* A badge for each tool the model called. */}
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

            {/* ask.variables = the question being sent right now. */}
            {ask.isPending && <p className="mb-4 text-neutral-400">Thinking about "{ask.variables}"...</p>}

            {/* ask.error.message = the text from "throw new Error(...)" in api.ts. */}
            {ask.isError && <p className="mb-4 text-red-500">{ask.error.message}</p>}

            {/* A form, so that pressing Enter also sends. */}
            <form
                className="flex gap-2"
                onSubmit={event => {
                    // By default a form reloads the whole page. Stop that.
                    event.preventDefault()
                    send(input)
                }}
            >
                <input
                    className="flex-1 rounded-lg border border-neutral-800 bg-neutral-900 p-2"
                    value={input}
                    onChange={event => setInput(event.target.value)}
                    maxLength={500}         // the same limit as the API
                    placeholder="Ask about your machines"
                />
                <button
                    type="submit"
                    className="rounded-lg bg-neutral-100 px-4 text-neutral-900 disabled:opacity-50"
                    disabled={ask.isPending}
                >
                    Send
                </button>
            </form>
        </div>
    )
}