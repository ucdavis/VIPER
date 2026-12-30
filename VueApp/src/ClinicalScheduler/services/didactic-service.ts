import { useFetch } from "../../composables/ViperFetch"
import type { ApiResult } from "../types/api"
import type { Didactic, DidacticCourse, DidacticSettings, PrimaryEmphasis } from "../types/management-types"

const BASE_URL = `${import.meta.env.VITE_API_URL}clinicalscheduler/manage/didactics`

/**
 * Didactic blocks and secondary emphases of a grad year.
 */
class DidacticService {
    static getPrimaryEmphases(): Promise<ApiResult<PrimaryEmphasis[]>> {
        return useFetch().get(`${BASE_URL}/primary-emphases`)
    }

    static getDidactics(gradYear: number): Promise<ApiResult<Didactic[]>> {
        return useFetch().get(`${BASE_URL}/${gradYear}`)
    }

    static getCourses(gradYear: number): Promise<ApiResult<DidacticCourse[]>> {
        return useFetch().get(`${BASE_URL}/${gradYear}/courses`)
    }

    static saveDidactic(gradYear: number, id: number | null, didactic: DidacticSettings): Promise<ApiResult<Didactic>> {
        return id === null
            ? useFetch().post(`${BASE_URL}/${gradYear}`, didactic)
            : useFetch().put(`${BASE_URL}/${gradYear}/${id}`, didactic)
    }

    static deleteDidactic(gradYear: number, id: number): Promise<ApiResult<unknown>> {
        return useFetch().del(`${BASE_URL}/${gradYear}/${id}`)
    }
}

export { DidacticService }
