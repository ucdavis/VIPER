// Clinical Scheduler types will be defined here

// View context type for filtering clinicians
type ViewContext = "clinician" | "rotation"

interface Rotation {
    rotId: number
    serviceId: number
    name: string
    abbreviation: string
    subjectCode?: string
    courseNumber?: string
}

interface Service {
    serviceId: number
    serviceName: string
    shortName?: string
    scheduleEditPermission?: string | null
    userCanEdit?: boolean | null
}

// Permission-related types
interface User {
    mothraId: string
    displayName: string
}

// Mirrors ClinicalSchedulerCapabilities.cs: every SVMSecure.ClnSched permission mapped in one place
interface Capabilities {
    access: boolean
    manage: boolean
    viewOwnSchedule: boolean
    viewStudentSchedules: boolean
    viewClinicianSchedules: boolean
    viewRotationSchedules: boolean
    viewAccommodationSchedules: boolean
    editOwnSchedule: boolean
    editStudentSchedules: boolean
    editClinicianSchedules: boolean
    editServiceSchedule: boolean
    selectPrimaryEvaluator: boolean
    studentSelection: boolean
    externalRequestStudent: boolean
    externalRequestApprover: boolean
    externalRequestAdmin: boolean
    externshipTracking: boolean
    reports: boolean
    externshipReports: boolean
}

type Capability = keyof Capabilities

interface UserPermissions {
    user: User
    permissions: {
        hasAdminPermission: boolean
        hasManagePermission: boolean
        hasEditClnSchedulesPermission: boolean
        hasEditOwnSchedulePermission: boolean
        servicePermissions: Record<number, boolean>
        editableServiceCount: number
    }
    editableServices: Service[]
    capabilities?: Capabilities
}

interface ServicePermissionCheck {
    canEdit: boolean
}

interface RotationPermissionCheck {
    canEdit: boolean
}

interface InstructorSchedulePermissionCheck {
    canEditOwn: boolean
}

export {
    type ViewContext,
    type Rotation,
    type Service,
    type User,
    type UserPermissions,
    type Capabilities,
    type Capability,
    type ServicePermissionCheck,
    type RotationPermissionCheck,
    type InstructorSchedulePermissionCheck,
}
