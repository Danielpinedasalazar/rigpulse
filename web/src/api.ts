import type { Alert, Equipment, Run, RunKpis, Severity, Reading, AskResponse } from './types'

// A helper for every GET.
// async = this function waits for things. It returns a Promise (C#: Task).
// <T> = "the type I'll get back", chosen by whoever calls it (like generics in C#).
async function getJson<T>(url: string): Promise<T> {
    // await = pause here until the API answers.
    const response = await fetch(url)

    // fetch does NOT fail by itself on a 404 or 500, so we check it.
    // response.ok = true for status 200-299.
    if (!response.ok) {
        // `...${x}...` = text with variables inside (C#: $"...{x}...").
        throw new Error(`GET ${url} failed: ${response.status}`)
    }

    // Turns the JSON text into objects.
    return response.json()
}

// GET /api/equipment: T is Equipment[] here.
export function getEquipment() {
    return getJson<Equipment[]>('/api/equipment')
}

// GET /api/alerts with optional filters. An empty text '' means "no filter".
export function getAlerts(severity: Severity | '', equipmentId: string, hours: string) {
    // URLSearchParams builds the "?severity=Critical&equipmentId=1" part of the address.
    const params = new URLSearchParams()

    // In an if, '' counts as false, so empty filters are not added.
    if (severity) params.set('severity', severity)
    if (equipmentId) params.set('equipmentId', equipmentId)

    if (hours) {
        // Date.now() = milliseconds. Subtract the hours to get "since when".
        const from = new Date(Date.now() - Number(hours) * 60 * 60 * 1000)
        // toISOString = "2026-12-23T15:00:00.000Z", a format C# understands.
        params.set('from', from.toISOString())
    }

    return getJson<Alert[]>(`/api/alerts?${params}`)
}

// POST /api/alerts/{id}/ack: marks one alert as seen
export async function acknowledgeAlert(id: number) {
    // the second argument of fetch holds the options. Without it, fetch does a GET
    const response = await fetch(`/api/alerts/${id}/ack`, {method: 'POST'})

    // the API answers 204 (done, nothing to send back) or 404 (no such alert)
    // So there is no response.json here: there's no JSON to read
    if (!response.ok){
        throw new Error(`Acknowledge failed: ${response.status}`)
    }
}

// The runs of one machine, newest first
export function getRuns(equipmentId: number) {
    return getJson<Run[]>(`/api/runs?equipmentId=${equipmentId}`)
}

// The KPI's of one run. The API calculates them from the database
export function getRunKpis(runId: string) {
    return getJson<RunKpis>(`/api/runs/${runId}/kpis`)
}

// The newest 600 readings of one run, oldest first.
export function getRunReadings(runId: string) {
    return getJson<Reading[]>(`/api/runs/${runId}/readings?last=600`)
}

// POST /api/ask with { question: "..." }
export async function askQuestion(question: string): Promise<AskResponse> {
    const response = await fetch('/api/ask', {
        method: 'POST',
        // Tell the API "the body is JSON". Without it, the API rejects the request
        headers: { 'Content-Type': 'application/json' },
        //objects -> JSON text. { question } is short for { question: question }
        body: JSON.stringify({ question }),
    })

    // 429 = your rate limiter said "too many"
    if (response.status == 429) throw new Error('Too many questions. Wait a minute.')
    if (!response.ok) throw new Error('No answer. Are the API and Ollama running?')

    return response.json()
}

// The written summmary of one run. The model may take some seconds
export function getRunReport(runId: string) {
    return getJson<{ report: string }>(`/api/runs/${runId}/report`)
}