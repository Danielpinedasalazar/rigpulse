// ============================================================
// CONTRACT 1: LIVE MEASUREMENTS FROM SIGNALR
// ============================================================

// These exported types describe JSON in browser memory.
// TypeScript checks code that uses them and erases the declarations during compilation.
// No incoming data is validated by this file.
export type LiveReading = {
    equipmentId: number,   // Equipment.id from the joined Run row.
    runId: string,         // Run.id arrives as a GUID string.
    timestamp: string,     // ISO date supplied by the simulator.
    rpm: number,           // Rotational speed.
    torque: number,        // Twisting force.
    weightOnBit: number,   // Load applied to the drill bit.
    vibration: number,     // Live chart measurement.
    temperature: number    // Included in the fleet temperature average.
}

// ============================================================
// CONTRACT 2: ALERT HISTORY AND LIVE NOTIFICATIONS
// ============================================================

// A union of string literals allows exactly these spellings in typed code.
// The API configures both HTTP and SignalR to serialize the C# enum by name.
export type Severity = 'Warning' | 'Critical'

// Both GET /api/alerts and the live alerts event carry AlertDto objects. id is the alert key
// used for acknowledgement. readingId identifies the original measurement row.
export type Alert = {
    id: number,            // Alert.Id used by the POST /ack request.
    runId: string,         // Run.Id for filtering the charts.
    equipmentId: number,   // Equipment.Id for finding the machine name.
    readingId: number,     // Reading.Id of the exact source sample.
    metric: string,        // Example: "Vibration".
    value: number,         // Measurement from that sample.
    score: number,         // Raw detector output.
    severity: Severity,    // The Severity union above.
    // Example: a reading sampled at 11:00:03 can be detected at 11:01:00.
    // The alert feed displays the second time.
    createdAt: string,      // Detection time shown on the Alerts page.
    acknowledged: boolean   // True hides the acknowledgement button.
}

// ============================================================
// CONTRACT 3: MACHINE INVENTORY AND MONITORING SESSIONS
// ============================================================

// An equipment row supplies the integer key, display name and equipment type.
// For example, machine 1 is Rig Alpha, a Top drive.
export type Equipment = {
    id: number,     // Equipment.Id used as the key in the readings dictionary.
    name: string,   // Human-readable label such as "Rig Alpha".
    type: string    // Equipment category such as "Top drive".
}

// The UI uses only these fields from the run response. id is a GUID string. equipmentId is
// the numeric parent key.
// Additional JSON fields may still exist at runtime.
export type Run = {
    id: string            // Run.Id identifies one monitoring session.
    equipmentId: number   // Links this Run to Equipment.id.
    startedAt: string     // Used for the dropdown label.
}

// ============================================================
// CONTRACT 4: CALCULATED STATISTICS AND READING HISTORY
// ============================================================

// One metric summary computed by KpiCalculator in C#.
// With two high samples three seconds apart, alarmCount and secondsAboveAlarm can differ.
// Neither counts stored alert rows.
export type MetricKpi = {
    metric: string              // Sensor name used as the KPI row key.
    average: number             // Mean across all samples in the chosen run.
    max: number                 // Highest observed value.
    secondsAboveAlarm: number   // Estimated time above AlarmMax.
    alarmCount: number          // Number of high samples, including the last one.
}

// readingCount counts all samples in the run.
// The [] suffix means an array of MetricKpi objects, one per sensor.
export type RunKpis = {
    readingCount: number   // Count of samples across the entire run.
    metrics: MetricKpi[]   // One MetricKpi for each sensor.
}

// Omit creates a type with one property removed.
// History responses use ReadingDto, so the caller already knows the machine from the
// selected run.
// This operation does not delete any runtime fields.
export type Reading = Omit<LiveReading, 'equipmentId'>

// ============================================================
// CONTRACT 5: AI RESPONSE
// ============================================================

// The API returns model text and a list of distinct tool names.
// AskAi adds the original question locally to display an exchange.
export type AskResponse = {
    answer: string,       // Text displayed by the Markdown component.
    toolsUsed: string[]   // Example: ["GetAlerts", "GetRunKpis"].
}
