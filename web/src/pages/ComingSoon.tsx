// One prop: the page title. { title }: { title: string } = take it out and say its type.
export function ComingSoon({ title }: { title: string }) {
    return <h2 className="text-xl font-semibold">{title}: coming soon</h2>
}