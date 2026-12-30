import { useFetch } from "../../composables/ViperFetch"
import type { ApiResult } from "../types/api"
import type {
    ExpectedYearSettings,
    ManagedWeek,
    RolloverResult,
    WeekUpdate,
    YearSettings,
    YearSettingsUpdate,
} from "../types/management-types"
import { PageDataService } from "./page-data-service"

const BASE_URL = `${import.meta.env.VITE_API_URL}clinicalscheduler/years`

/**
 * Grad year settings, creating the next grad year, and a year's weeks.
 */
class YearSettingsService {
    static getYears(): Promise<ApiResult<YearSettings[]>> {
        return useFetch().get(BASE_URL)
    }

    static getExpected(gradYear: number): Promise<ApiResult<ExpectedYearSettings>> {
        return useFetch().get(`${BASE_URL}/${gradYear}/expected`)
    }

    static async updateYear(gradYear: number, settings: YearSettingsUpdate): Promise<ApiResult<YearSettings>> {
        const response = await useFetch().put(`${BASE_URL}/${gradYear}`, settings)
        // The default grad and selection years come from page data
        if (response.success) PageDataService.clearCache()
        return response
    }

    static async rollover(newGradYear: number, startDate: string, endDate: string): Promise<ApiResult<RolloverResult>> {
        const response = await useFetch().post(`${BASE_URL}/rollover`, { newGradYear, startDate, endDate })
        // The new year must show up in every grad year picker
        if (response.success) PageDataService.clearCache()
        return response
    }

    static getWeeks(gradYear: number): Promise<ApiResult<ManagedWeek[]>> {
        return useFetch().get(`${BASE_URL}/${gradYear}/weeks`)
    }

    static updateWeek(gradYear: number, weekId: number, week: WeekUpdate): Promise<ApiResult<ManagedWeek>> {
        return useFetch().put(`${BASE_URL}/${gradYear}/weeks/${weekId}`, week)
    }
}

export { YearSettingsService }
