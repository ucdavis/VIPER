import { useFetch } from "../../composables/ViperFetch"
import type { ApiResult } from "../types/api"
import type { ExternalStudent, ExternalStudentSettings, PersonOption, Visitor } from "../types/visiting-types"

const BASE_URL = `${import.meta.env.VITE_API_URL}clinicalscheduler/manage/visiting-students`

type WeekRange = { startWeekId: number; endWeekId: number }

/**
 * Visitors with UC Davis accounts and external students without, for one grad year.
 */
class VisitingStudentService {
    static searchPeople(search: string): Promise<ApiResult<PersonOption[]>> {
        return useFetch().get(`${BASE_URL}/people?search=${encodeURIComponent(search)}`)
    }

    static getVisitors(gradYear: number): Promise<ApiResult<Visitor[]>> {
        return useFetch().get(`${BASE_URL}/${gradYear}/visitors`)
    }

    static addVisitor(gradYear: number, mothraId: string, weeks: WeekRange): Promise<ApiResult<Visitor>> {
        return useFetch().post(`${BASE_URL}/${gradYear}/visitors`, { mothraId, ...weeks })
    }

    static updateVisitor(gradYear: number, id: number, weeks: WeekRange): Promise<ApiResult<Visitor>> {
        return useFetch().put(`${BASE_URL}/${gradYear}/visitors/${id}`, weeks)
    }

    static removeVisitor(gradYear: number, id: number): Promise<ApiResult<unknown>> {
        return useFetch().del(`${BASE_URL}/${gradYear}/visitors/${id}`)
    }

    static getExternalStudents(gradYear: number, includePromoted: boolean): Promise<ApiResult<ExternalStudent[]>> {
        return useFetch().get(`${BASE_URL}/${gradYear}/external-students?includePromoted=${includePromoted}`)
    }

    static saveExternalStudent(
        gradYear: number,
        id: number | null,
        student: ExternalStudentSettings,
    ): Promise<ApiResult<ExternalStudent>> {
        return id === null
            ? useFetch().post(`${BASE_URL}/${gradYear}/external-students`, student)
            : useFetch().put(`${BASE_URL}/${gradYear}/external-students/${id}`, student)
    }

    static deleteExternalStudent(gradYear: number, id: number): Promise<ApiResult<unknown>> {
        return useFetch().del(`${BASE_URL}/${gradYear}/external-students/${id}`)
    }

    static promote(gradYear: number, id: number, campusEmail: string): Promise<ApiResult<ExternalStudent>> {
        return useFetch().post(`${BASE_URL}/${gradYear}/external-students/${id}/promote`, { campusEmail })
    }
}

export { VisitingStudentService }
