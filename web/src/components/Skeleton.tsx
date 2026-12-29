// A temporary loading placeholder.
// The optional className prop lets each caller supply a height such as h-48 for a card or
// h-64 for a table.
// Example: Overview supplies h-48 while Alerts supplies h-64.
export function Skeleton({ className }: { className?: string }) {
    // String interpolation combines the caller's dimensions with shared Tailwind utilities for
    // pulsing, curved corners and a neutral background.
    return <div className={`animate-pulse rounded-xl bg-neutral-800 ${className}`} />
}
