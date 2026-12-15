/**
 * Types for the Clinical Scheduler management pages.
 */

interface YearSettings {
    gradYear: number
    openDate: string
    closeDate: string
    numWeeks: number
    saStreamCrn: string | null
    laStreamCrn: string | null
    extRequestOpen: string | null
    extRequestDeadline: string | null
    extRequestReopen: string | null
    defaultGradYear: boolean
    defaultSelectionYear: boolean
    publishSchedule: boolean
}

type YearSettingsUpdate = Omit<YearSettings, "gradYear">

interface RolloverResult {
    gradYear: number
    weeksCreated: number
    weeksReused: number
    didacticsCopied: number
    weeklyPrefsCreated: number
}

interface ManagedWeek {
    weekId: number
    weekNum: number
    dateStart: string
    dateEnd: string
    termCode: number
    extendedRotation: boolean
    startWeek: boolean
    forcedVacation: boolean
    sharedWithGradYears: number[]
}

type WeekUpdate = Pick<ManagedWeek, "dateStart" | "dateEnd" | "termCode" | "extendedRotation" | "startWeek">

export type { YearSettings, YearSettingsUpdate, RolloverResult, ManagedWeek, WeekUpdate }
