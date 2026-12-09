import { downloadBlob, HTTP_STATUS, postForBlob, useFetch } from "@/composables/ViperFetch"
import type {
    PersonCollectorForm,
    PersonCollectorRequest,
    PersonCollectorResult,
} from "../types/person-collector-types"

const { get, post } = useFetch()
const baseUrl = `${import.meta.env.VITE_API_URL}personnel/person-collector`
const DEFAULT_FILENAME = "PersonCollector.xlsx"

type Response = Awaited<ReturnType<typeof get>>
type FormLoad = { form: PersonCollectorForm | null; permissionDenied: boolean }

/** The response's result, or null when the request failed or returned nothing. */
function resultOf(r: Response): unknown {
    if (!r.success || r.result === null || r.result === undefined) {
        return null
    }
    return r.result
}

/**
 * The form's choices and which ID columns this user will see, or null when it can't be loaded -
 * distinguishing a permission failure from any other failure, so the page can tell them apart.
 */
async function getForm(): Promise<FormLoad> {
    const r = await get(`${baseUrl}/form`)
    return { form: resultOf(r) as PersonCollectorForm | null, permissionDenied: r.status === HTTP_STATUS.FORBIDDEN }
}

/** The lists for the chosen groups, or null when the request fails. */
async function getResults(request: PersonCollectorRequest): Promise<PersonCollectorResult | null> {
    return resultOf(await post(`${baseUrl}/results`, request)) as PersonCollectorResult | null
}

/** Downloads the same lists as an Excel workbook, one sheet per list. */
async function exportExcel(request: PersonCollectorRequest): Promise<void> {
    const { blob, filename } = await postForBlob(`${baseUrl}/export`, request)
    downloadBlob(blob, filename ?? DEFAULT_FILENAME)
}

const personCollectorService = { getForm, getResults, exportExcel }
export { personCollectorService }
