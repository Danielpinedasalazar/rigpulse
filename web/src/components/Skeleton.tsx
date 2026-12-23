// A grey pulsing block shown where content will appear.
// className = the size, chosen by whoever uses it. The ? makes it optional.
export function Skeleton({ className }: { className?: string }) {
    return <div className={`animate-pulse rounded-xl bg-neutral-800 ${className}`} />
}