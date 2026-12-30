import { useFetch } from "../../composables/ViperFetch"
import type { ApiResult } from "../types/api"
import type {
    GradeMode,
    ManagedRotation,
    ManagedService,
    ServiceSummary,
    RotationCourse,
    RotationGradeModes,
    RotationSettings,
    RotationWeeklyPrefs,
    ServiceSave,
    WeeklyPrefUpdate,
    ClinicalEmphasis,
    CoreService,
    CoreServiceSave,
    EmailTemplate,
    EmailTemplateSettings,
} from "../types/management-types"

const SERVICES_URL = `${import.meta.env.VITE_API_URL}clinicalscheduler/manage/services`
const ROTATIONS_URL = `${import.meta.env.VITE_API_URL}clinicalscheduler/manage/rotations`
const CORE_SERVICES_URL = `${import.meta.env.VITE_API_URL}clinicalscheduler/manage/core-services`
const TEMPLATES_URL = `${import.meta.env.VITE_API_URL}clinicalscheduler/manage/templates`

/**
 * Services, chiefs, rotations, weekly preferences and grade modes for the management pages.
 */
class ManagementService {
    /** All services, or only the active or inactive ones */
    static getServices(active?: boolean): Promise<ApiResult<ServiceSummary[]>> {
        return useFetch().get(active === undefined ? SERVICES_URL : `${SERVICES_URL}?active=${active}`)
    }

    static getService(serviceId: number): Promise<ApiResult<ManagedService>> {
        return useFetch().get(`${SERVICES_URL}/${serviceId}`)
    }

    static saveService(serviceId: number | null, service: ServiceSave): Promise<ApiResult<ManagedService>> {
        return serviceId === null
            ? useFetch().post(SERVICES_URL, service)
            : useFetch().put(`${SERVICES_URL}/${serviceId}`, service)
    }

    /** Resolves to "Deleted", or "Inactivated" when the service is in use */
    static deleteService(serviceId: number): Promise<ApiResult<"Deleted" | "Inactivated">> {
        return useFetch().del(`${SERVICES_URL}/${serviceId}`)
    }

    /** RAPS permission names a service's schedule edit permission can use */
    static getEditPermissions(): Promise<ApiResult<string[]>> {
        return useFetch().get(`${SERVICES_URL}/edit-permissions`)
    }

    static addChief(serviceId: number, email: string): Promise<ApiResult<ManagedService>> {
        return useFetch().post(`${SERVICES_URL}/${serviceId}/chiefs`, { email })
    }

    static removeChief(serviceId: number, chiefId: number): Promise<ApiResult<ManagedService>> {
        return useFetch().del(`${SERVICES_URL}/${serviceId}/chiefs/${chiefId}`)
    }

    static getRotations(): Promise<ApiResult<ManagedRotation[]>> {
        return useFetch().get(ROTATIONS_URL)
    }

    static getRotationCourses(): Promise<ApiResult<RotationCourse[]>> {
        return useFetch().get(`${ROTATIONS_URL}/courses`)
    }

    static getGradeModes(gradYear: number): Promise<ApiResult<RotationGradeModes[]>> {
        return useFetch().get(`${ROTATIONS_URL}/grade-modes/${gradYear}`)
    }

    static saveRotation(rotId: number | null, rotation: RotationSettings): Promise<ApiResult<ManagedRotation>> {
        return rotId === null
            ? useFetch().post(ROTATIONS_URL, rotation)
            : useFetch().put(`${ROTATIONS_URL}/${rotId}`, rotation)
    }

    static getWeeklyPrefs(rotId: number, gradYear: number): Promise<ApiResult<RotationWeeklyPrefs>> {
        return useFetch().get(`${ROTATIONS_URL}/${rotId}/weekly-prefs/${gradYear}`)
    }

    static updateWeeklyPrefs(
        rotId: number,
        gradYear: number,
        weeks: WeeklyPrefUpdate[],
    ): Promise<ApiResult<RotationWeeklyPrefs>> {
        return useFetch().put(`${ROTATIONS_URL}/${rotId}/weekly-prefs/${gradYear}`, { weeks })
    }

    static setRotationGradeMode(
        rotId: number,
        gradYear: number,
        gradeMode: GradeMode,
    ): Promise<ApiResult<RotationWeeklyPrefs>> {
        return useFetch().put(`${ROTATIONS_URL}/${rotId}/weekly-prefs/${gradYear}/grade-mode`, { gradeMode })
    }

    static setBlockGradeMode(
        rotId: number,
        gradYear: number,
        startWeekId: number,
        gradeMode: GradeMode | null,
    ): Promise<ApiResult<RotationWeeklyPrefs>> {
        return useFetch().put(`${ROTATIONS_URL}/${rotId}/weekly-prefs/${gradYear}/blocks/${startWeekId}/grade-mode`, {
            gradeMode,
        })
    }

    static getEmphases(): Promise<ApiResult<ClinicalEmphasis[]>> {
        return useFetch().get(`${CORE_SERVICES_URL}/emphases`)
    }

    static getCoreServices(emphasisId: number): Promise<ApiResult<CoreService[]>> {
        return useFetch().get(`${CORE_SERVICES_URL}?emphasisId=${emphasisId}`)
    }

    static saveCoreService(coreId: number | null, core: CoreServiceSave): Promise<ApiResult<CoreService>> {
        return coreId === null
            ? useFetch().post(CORE_SERVICES_URL, core)
            : useFetch().put(`${CORE_SERVICES_URL}/${coreId}`, core)
    }

    static deleteCoreService(coreId: number): Promise<ApiResult<unknown>> {
        return useFetch().del(`${CORE_SERVICES_URL}/${coreId}`)
    }

    static getTemplates(): Promise<ApiResult<EmailTemplate[]>> {
        return useFetch().get(TEMPLATES_URL)
    }

    static saveTemplate(templateId: number | null, template: EmailTemplateSettings): Promise<ApiResult<EmailTemplate>> {
        return templateId === null
            ? useFetch().post(TEMPLATES_URL, template)
            : useFetch().put(`${TEMPLATES_URL}/${templateId}`, template)
    }

    static deleteTemplate(templateId: number): Promise<ApiResult<unknown>> {
        return useFetch().del(`${TEMPLATES_URL}/${templateId}`)
    }
}

export { ManagementService }
