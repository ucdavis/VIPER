/**
 * Types for the visiting students management page.
 */

interface Visitor {
    id: number
    mothraId: string
    fullName: string
    startWeekId: number
    endWeekId: number
    startWeekNum: number | null
    endWeekNum: number | null
}

interface ExternalStudentSettings {
    firstName: string
    lastName: string
    email: string
    startWeekId: number | null
    endWeekId: number | null
}

interface ExternalStudent extends ExternalStudentSettings {
    externalStudentId: number
    gradYear: number
    mothraId: string | null
    /** The UC Davis mail ID of a promoted student */
    mailId?: string | null
    scheduledWeeks: number
}

interface PersonOption {
    mothraId: string
    fullName: string
    mailId: string | null
}

export type { Visitor, ExternalStudentSettings, ExternalStudent, PersonOption }
