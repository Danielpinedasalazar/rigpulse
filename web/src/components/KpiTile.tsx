// Overview reuses this component for four summary values.
// The first braces destructure the props object.
// The second braces describe its type.
// A union lets value be a number such as 0 or formatted text such as "2 / 3".
export function KpiTile({ title, value }: { title: string; value: string | number }) {
    // JSX braces insert the current values as text.
    // Tailwind's p-4 adds inner spacing, mt-1 separates the value from the title and text-2xl
    // makes the result easier to scan.
    return (
        <div className="rounded-xl border border-neutral-800 bg-neutral-900 p-4">
            {/* title is the caption passed by Overview. Braces insert its current value. */}
            <p className="text-sm text-neutral-400">{title}</p>
            {/* value can be a number such as 17 or formatted text such as "2 / 3". */}
            <p className="mt-1 text-2xl font-semibold">{value}</p>
        </div>
    )
}
