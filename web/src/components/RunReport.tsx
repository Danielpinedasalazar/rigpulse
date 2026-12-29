import { useMutation } from '@tanstack/react-query'   // Track an operation started by the user.
import { getRunReport } from '../api'                 // HTTP functions that call the C# API.

// The selected run GUID comes from EquipmentDetail.
// Its key on this component resets the previous report when the run changes.
export function RunReport({ runId }: { runId: string }) {

    // ------------------------------------------------------------
    // STEP 1: Prepare a user-triggered request for this run.
    // ------------------------------------------------------------

    // useMutation provides an explicitly triggered operation.
    // Although getRunReport sends HTTP GET, generating model text should happen only on demand.
    // The returned object tracks progress, errors and the result.
    const report = useMutation({ mutationFn: getRunReport })

    // ------------------------------------------------------------
    // STEP 2: Show the button, request status and returned text.
    // ------------------------------------------------------------

    return (
        <div className="mt-4">
            {/* The arrow function waits for a click before passing runId to getRunReport via
                mutate. While pending, disable repeat clicks and show a progress label. */}
            <button
                className="rounded-lg border border-neutral-700 px-3 py-2 text-sm hover:bg-neutral-800 disabled:opacity-50"
                onClick={() => report.mutate(runId)}   // Pass this Run.id only after a click.
                disabled={report.isPending}            // Block another click until the request settles.
            >
                {report.isPending ? 'Writing...' : 'Generate report'}
            </button>

            {/* An unsuccessful request shows a local message. The global QueryCache handler in
                main.tsx applies to queries, while this is a mutation. */}
            {report.isError && <p className="mt-2 text-red-500">Could not write the report.</p>}

            {/* The outer report variable holds the mutation state. Its data is the response
                object and the inner report is the server's text. whitespace-pre-line preserves
                line breaks when rendering it. */}
            {report.data && (
                <p className="mt-2 whitespace-pre-line rounded-xl border border-neutral-800 bg-neutral-900 p-4 text-sm">
                    {report.data.report}
                </p>
            )}
        </div>
    )
}
