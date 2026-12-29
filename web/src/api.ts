// This module translates UI actions into HTTP requests.
// Type-only imports describe the expected responses without adding JavaScript dependencies
// to the bundle.
import type { Alert, Equipment, Run, RunKpis, Severity, Reading, AskResponse } from './types'  // TypeScript shapes for API data.

// ============================================================
// SECTION 1: READ AND PARSE A JSON RESPONSE
// ============================================================

// T stands for the expected result type, chosen by each caller.
// For getJson<Equipment[]> the promise resolves to an array of machines.
// An async function reports failures through a rejected promise.
async function getJson<T>(url: string): Promise<T> {
    // A path beginning with a slash uses the page's origin.
    // Vite locally or nginx in Docker forwards /api to ASP.NET.
    // Await pauses this function until a Response arrives while the browser can continue
    // rendering.
    const response = await fetch(url)

    // fetch can resolve normally for HTTP errors such as 404.
    // Throwing for a non-2xx status lets TanStack Query treat it as a failed request.
    // The template string inserts the URL and status.
    if (!response.ok) {
        throw new Error(`GET ${url} failed: ${response.status}`)
    }

    // Read and parse the JSON body asynchronously.
    // The outer promise adopts that result.
    // The generic T tells the compiler what we expect, without checking the parsed fields.
    return response.json()
}

// ============================================================
// SECTION 2: GET THE MACHINE INVENTORY
// ============================================================

// Return the promise directly.
// The API queries Equipments, and several pages share this result under the same query key.
export function getEquipment() {
    return getJson<Equipment[]>('/api/equipment')
}

// ============================================================
// SECTION 3: FILTER ALERTS BY SEVERITY, MACHINE AND TIME
// ============================================================

// Each select element produces text.
// An empty string represents an unrestricted filter.
// URLSearchParams handles escaping and joins supplied filters into a query string.
export function getAlerts(severity: Severity | '', equipmentId: string, hours: string) {
    const params = new URLSearchParams()

    // An empty string is falsy.
    // For Critical and machine "2", these checks add severity=Critical&equipmentId=2.
    // The API binds the second value to a nullable integer.
    if (severity) params.set('severity', severity)            // Example: severity=Critical
    if (equipmentId) params.set('equipmentId', equipmentId)   // Example: equipmentId=2

    if (hours) {
        // Date.now() counts milliseconds since the Unix epoch.
        // Convert "24" to a number and subtract 86,400,000 ms. toISOString sends the cutoff in UTC.
        // The server compares it to Alert.CreatedAt.
        const from = new Date(Date.now() - Number(hours) * 60 * 60 * 1000)
        params.set('from', from.toISOString())  // The browser sends an ISO string ending in Z for UTC.
    }

    // The string interpolation calls params.toString().
    // Each new fetch recalculates the rolling time window, even if the hours selection stays the
    // same.
    return getJson<Alert[]>(`/api/alerts?${params}`)
}

// ============================================================
// SECTION 4: ACKNOWLEDGE AN ALERT
// ============================================================

// The route contains Alert.id.
// POST asks the API to set Acknowledged to true.
// A successful 204 response has no JSON body, so this async function resolves without a
// value.
export async function acknowledgeAlert(id: number) {
    const response = await fetch(`/api/alerts/${id}/ack`, {method: 'POST'})

    if (!response.ok){
        throw new Error(`Acknowledge failed: ${response.status}`)
    }
}

// ============================================================
// SECTION 5: GET RUNS, STATISTICS AND CHART SAMPLES
// ============================================================

// Filter sessions by Equipment.id.
// The API orders them by StartedAt descending, which is why EquipmentDetail can use index 0
// for the latest run.
export function getRuns(equipmentId: number) {
    return getJson<Run[]>(`/api/runs?equipmentId=${equipmentId}`)
}

// Here the path contains Run.id, a GUID string.
// The server summarizes the entire session and returns one RunKpis object.
export function getRunKpis(runId: string) {
    return getJson<RunKpis>(`/api/runs/${runId}/kpis`)
}

// The server takes the newest 600 samples at most, then returns them oldest first for the
// charts.
// This window can be shorter than the period covered by the KPI table.
export function getRunReadings(runId: string) {
    return getJson<Reading[]>(`/api/runs/${runId}/readings?last=600`)
}

// ============================================================
// SECTION 6: ASK A QUESTION OR REQUEST A REPORT
// ============================================================

// POST a single question.
// The Content-Type header describes the body and JSON.stringify converts the shorthand
// object { question } into the text ASP.NET binds to AskRequest.
export async function askQuestion(question: string): Promise<AskResponse> {
    const response = await fetch('/api/ask', {
        method: 'POST',                                    // Send the question in the HTTP body.
        headers: { 'Content-Type': 'application/json' },   // Tell ASP.NET how to read that body.
        body: JSON.stringify({ question }),                // Example body: {"question":"Which rigs are online?"}
    })

    // Check 429 first to give rate limiting a specific message.
    // Other unsuccessful HTTP responses receive the generic error.
    // AskAi displays the thrown message.
    if (response.status == 429) throw new Error('Too many questions. Wait a minute.')
    if (!response.ok) throw new Error('No answer. Are the API and Ollama running?')

    return response.json()            // Resolves to AskResponse with answer and toolsUsed.
}

// The type argument describes a JSON object with a single report string.
// The API combines C# calculations with a generated sentence of advice.
export function getRunReport(runId: string) {
    return getJson<{ report: string }>(`/api/runs/${runId}/report`)
}
