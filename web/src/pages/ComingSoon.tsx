// A reusable placeholder accepting one title string.
// JSX inserts that title before the fixed message.
// App.tsx currently routes all four navigation entries to implemented pages, so this
// component is unused.
// Example: passing title="Reports" displays "Reports: coming soon".
export function ComingSoon({ title }: { title: string }) {
    return <h2 className="text-xl font-semibold">{title}: coming soon</h2>
}
