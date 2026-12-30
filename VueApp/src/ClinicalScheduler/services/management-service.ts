import { useFetch } from "../../composables/ViperFetch"
import type { ApiResult } from "../types/api"
import type {
    GradeMode,
    ManagedRotation,
    ManagedService,
    RotationGradeModes,
    RotationSettings,
    RotationWeeklyPrefs,
    ServiceSave,
    WeeklyPrefUpdate,
} from "../types/management-types"

const SERVICES_URL = `${import.meta.env.VITE_API_URL}clinicalscheduler/manage/services`
const ROTATIONS_URL = `${import.meta.env.VITE_API_URL}clinicalscheduler/manage/rotations`

/**
 * Services, chiefs, rotations, weekly preferences and grade modes for the management pages.
 */
class ManagementService {
    static getServices(): Promise<ApiResult<ManagedService[]>> {
        return useFetch().get(SERVICES_URL)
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

    static addChief(serviceId: number, email: string): Promise<ApiResult<ManagedService>> {
        return useFetch().post(`${SERVICES_URL}/${serviceId}/chiefs`, { email })
    }

    static removeChief(serviceId: number, chiefId: number): Promise<ApiResult<ManagedService>> {
        return useFetch().del(`${SERVICES_URL}/${serviceId}/chiefs/${chiefId}`)
    }

    static getRotations(): Promise<ApiResult<ManagedRotation[]>> {
        return useFetch().get(ROTATIONS_URL)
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
}

export { ManagementService }
