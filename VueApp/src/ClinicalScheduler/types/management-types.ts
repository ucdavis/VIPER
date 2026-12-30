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

/** Null when there is nothing to compare with */
interface ExpectedYearSettings {
    saStreamCrn: string | null
    laStreamCrn: string | null
    numWeeks: number | null
}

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

export type { YearSettings, YearSettingsUpdate, ExpectedYearSettings, RolloverResult, ManagedWeek, WeekUpdate }

interface ServiceChief {
    id: number
    mothraId: string
    fullName: string
}

interface ServiceSettings {
    serviceName: string
    shortName: string
    minWeeks: number | null
    maxWeeks: number | null
    minConsecutiveWeeks: number | null
    minStudents: number | null
    maxStudents: number | null
    hardMin: number | null
    hardMax: number | null
    cereCode: string | null
    vmacsService: string | null
    canvasCourseId: number | null
    scheduleEditPermission: string | null
    description: string | null
    equipment: string | null
    intensive: boolean
    approval: boolean
    externship: boolean
    summerUnderclass: boolean
    summerVisiting: boolean
    eligForECWeekend: boolean
    countsForVMTHWeeks: boolean
    requestable: boolean
    rateCrowding: boolean
    active: boolean
    saService: boolean
    laService: boolean
}

interface ManagedService extends ServiceSettings {
    serviceId: number
    lastModified: string | null
    modifiedBy: string | null
    modifiedByName: string | null
    chiefs: ServiceChief[]
}

/** A service in a list, which leaves out the two long texts */
type ServiceSummary = Omit<ManagedService, "description" | "equipment">

type ServiceSave = ServiceSettings & { applyStudentLimitsToGradYear: number | null }

interface RotationSettings {
    name: string
    abbreviation: string
    subjectCode: string | null
    courseNumber: string | null
    serviceId: number
    assignable: boolean
    active: boolean
}

interface ManagedRotation extends RotationSettings {
    rotId: number
    serviceName: string
    serviceActive: boolean
}

type GradeMode = "letter" | "pnp" | "any"

/** A Banner course a rotation can point to */
interface RotationCourse {
    subjectCode: string
    courseNumber: string
    title: string
}

/** A rotation's grade mode for one grad year: none set, one, or (needing a reset) several */
interface RotationGradeModes {
    rotId: number
    gradeModes: GradeMode[]
    hasOtherWeekModes: boolean
}

interface WeeklyPref {
    rotationWeeklyPrefId: number
    weekId: number
    weekNum: number
    dateStart: string
    dateEnd: string
    startWeek: boolean
    minStudents: number
    maxStudents: number
    closed: boolean
    virtual: boolean
    gradeMode: string | null
    gradeModeLevel: string | null
}

/** The student limits of a rotation's service */
interface ServiceLimits {
    minStudents: number | null
    maxStudents: number | null
    hardMin: number | null
    hardMax: number | null
}

interface RotationWeeklyPrefs {
    serviceLimits?: ServiceLimits | null
    rotId: number
    gradYear: number
    gradeMode: GradeMode | null
    weeks: WeeklyPref[]
}

type WeeklyPrefUpdate = Pick<WeeklyPref, "rotationWeeklyPrefId" | "minStudents" | "maxStudents" | "closed" | "virtual">

export type {
    ServiceChief,
    ServiceSettings,
    ManagedService,
    ServiceSummary,
    ServiceSave,
    RotationSettings,
    ManagedRotation,
    GradeMode,
    RotationGradeModes,
    RotationCourse,
    WeeklyPref,
    RotationWeeklyPrefs,
    ServiceLimits,
    WeeklyPrefUpdate,
}

interface ClinicalEmphasis {
    clinicalEmphasisId: number
    name: string
}

interface CoreServiceSettings {
    coreName: string
    emphasisId: number
    numWeeks: number | null
    minWeeks: number | null
    maxWeeks: number | null
    coreOrder: number | null
}

interface CoreService extends CoreServiceSettings {
    coreId: number
    inUse: boolean
    services: { serviceId: number; serviceName: string }[]
}

type CoreServiceSave = CoreServiceSettings & { serviceIds: number[] }

interface EmailTemplateSettings {
    label: string
    text: string
    fromEmail: string
    fromName: string
    isDefault: boolean
    externshipLetter: boolean
    html: boolean
}

interface EmailTemplate extends EmailTemplateSettings {
    templateId: number
    modified: string
    modifiedBy: string
}

export type {
    ClinicalEmphasis,
    CoreServiceSettings,
    CoreService,
    CoreServiceSave,
    EmailTemplateSettings,
    EmailTemplate,
}

interface DidacticSettings {
    name: string
    courseNum: string | null
    /** "B" for a block, "SE" for a secondary emphasis */
    didacticType: string | null
    numWeeks: number | null
    startWeekId: number | null
    endWeekId: number | null
    /** Emphasis type a student needs, such as "SA" */
    requires: string | null
    /** Abbreviation of the primary emphasis a student needs */
    requiresPrimaryEmphasis: string | null
    forcesClinicalEmphasisId: number | null
}

interface Didactic extends DidacticSettings {
    didacticId: number
    studentCount: number
}

interface DidacticCourse {
    termCode: number
    courseNum: string
    title: string
}

interface PrimaryEmphasis {
    abbreviation: string
    name: string
    emphasisType: string
}

export type { DidacticSettings, Didactic, DidacticCourse, PrimaryEmphasis }
