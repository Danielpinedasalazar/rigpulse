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