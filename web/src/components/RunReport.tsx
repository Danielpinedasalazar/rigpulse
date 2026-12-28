import { useMutation } from '@tanstack/react-query'
import { getRunReport } from '../api'

export function RunReport({ runId }: { runId: string }) {
    // useMutation even though it's a GET: we want it only when the button is clicked.
    // useQuery would ask the model by itself as soon as the page opens.
    const report = useMutation({ mutationFn: getRunReport })

    return (
        <div className="mt-4">
            <button
                className="rounded-lg border border-neutral-700 px-3 py-2 text-sm hover:bg-neutral-800 disabled:opacity-50"
                onClick={() => report.mutate(runId)}
                disabled={report.isPending}
            >
                {report.isPending ? 'Writing...' : 'Generate report'}
            </button>

            {report.isError && <p className="mt-2 text-red-500">Could not write the report.</p>}

            {/* report.data = the answer. whitespace-pre-line keeps the 5 line breaks. */}
            {report.data && (
                <p className="mt-2 whitespace-pre-line rounded-xl border border-neutral-800 bg-neutral-900 p-4 text-sm">
                    {report.data.report}
                </p>
            )}
        </div>
    )
}