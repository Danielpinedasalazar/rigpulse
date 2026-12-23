// One small box: a title and a big value. You write it once and use it 4 times.
// props = what the parent passes in: <KpiTile title="..." value="..." />.
// value accepts a number or a text ("string | number" = either one).
export function KpiTile({ title, value }: { title: string; value: string | number }) {
    return (
        <div className="rounded-xl border border-neutral-800 bg-neutral-900 p-4">
            {/* {title} = put the variable's content here. */}
            <p className="text-sm text-neutral-400">{title}</p>
            <p className="mt-1 text-2xl font-semibold">{value}</p>
        </div>
    )
}