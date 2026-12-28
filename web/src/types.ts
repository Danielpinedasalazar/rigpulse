// export = other files can import it
// type = describes the shape of an object, like a C# record
export type LiveReading = {
    equipmentId: number,    // C# int, long and double are all just "number" in TS
    runId: string,          // there is no Guid type, it arrives as text
    timestamp: string,      // dates also arrives as text
    rpm: number,
    torque: number,
    weightOnBit: number,
    vibration: number,
    temperature: number
}

// "This or that": a Severity can only be one of those texts
// severity === 'Critical' would be a compile error
export type Severity = 'Warning' | 'Critical'

export type Alert = {
    id: number,
    runId: string,
    equipmentId: number,
    readingId: number,
    metric: string,
    value: number,
    score: number,
    severity: Severity,
    createdAt: string,
    acknowledged: boolean
}

// One machine, as GET /api/equipment returns it
export type Equipment = {
    id: number,         // the same number as equipmentId in a reading
    name: string,       // "Rig Alpha"
    type: string        // "Top drive"
}

// One working session of a machine. Run.id identiefies the session, equipmentId the machine
export type Run = {
    id: string
    equipmentId: number
    startedAt: string
}

// The calculated numbers of one metric
export type MetricKpi = {
    metric: string
    average: number
    max: number
    secondsAboveAlarm: number
    alarmCount: number
}

// The answer for one whole run
export type RunKpis = {
    readingCount: number
    metrics: MetricKpi[]
}

// A saved reading of a run.
// Omit<A, 'x'> = a copy of type A without the property x (here the API sends no equipmentId).
export type Reading = Omit<LiveReading, 'equipmentId'>

// What /api/ask sends back (C#: AskResponse)
export type AskResponse = {
    answer: string,
    toolsUsed: string[]      // for example ["GetAlerts"]
}