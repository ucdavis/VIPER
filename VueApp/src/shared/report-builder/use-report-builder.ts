import { computed, ref, toValue, watch } from "vue"
import type { MaybeRefOrGetter } from "vue"
import { watchDebounced } from "@vueuse/core"
import { useRoute, useRouter } from "vue-router"
import { hasRequiredValues, initialValues, toQuery, toRequestParameters } from "./report-builder-query"
import { reportBuilderService } from "./report-builder-service"
import type {
    ReportExportFormat,
    ReportParameterValues,
    ReportRunRequest,
    ReportRunResult,
    ReportViewerDefinition,
} from "./report-builder-types"

/** The table's paging and sorting, in Quasar's QTable pagination shape. */
interface ReportPagination {
    page: number
    rowsPerPage: number
    sortBy: string | null
    descending: boolean
    rowsNumber: number
}

interface ReportBuilderOptions {
    /** Values for the form when the URL doesn't give them, such as from an embedding page. */
    params?: MaybeRefOrGetter<Record<string, string | string[]> | undefined>
    /**
     * Whether the form's values are written to and read from the URL query, so the page can be
     * bookmarked. Off for an embedded report, whose page owns its own URL.
     */
    syncQuery?: boolean
}

const ALL_ROWS = 0

// How long the form must be still before a change runs the report, so typing a name doesn't
// send a request per keystroke.
const AUTO_RUN_DELAY_MS = 500

function emptyPagination(): ReportPagination {
    return { page: 1, rowsPerPage: ALL_ROWS, sortBy: null, descending: false, rowsNumber: 0 }
}

/** A stable key for a URL query, so two queries with the same values in a different key order compare equal. */
function queryKey(query: Record<string, unknown>): string {
    return JSON.stringify(Object.fromEntries(Object.entries(query).toSorted(([a], [b]) => a.localeCompare(b))))
}

/**
 * A row count for the table's pager. A source that can't count its rows still gets a next page
 * when this one came back full.
 */
function rowsNumber(result: ReportRunResult, pagination: ReportPagination): number {
    if (result.totalRows !== null) {
        return result.totalRows
    }
    const before = (result.page - 1) * result.perPage
    const more = pagination.rowsPerPage > 0 && result.rows.length === pagination.rowsPerPage ? 1 : 0
    return before + result.rows.length + more
}

/**
 * State for one admin-built report: loads its definition whenever the slug changes, fills the
 * form from the URL query, the embedding page or the report's defaults, and runs, pages, sorts,
 * searches and downloads it. A report whose required fields are all filled runs straight away,
 * and runs again shortly after the form changes; emptying a required field clears the rows.
 * Only the latest load and the latest run may update the state, so a slow reply never overwrites
 * a newer one.
 */
// oxlint-disable-next-line max-lines-per-function -- one report's state and the actions on it belong together
function useReportBuilder(slug: MaybeRefOrGetter<string>, options: ReportBuilderOptions = {}) {
    const route = useRoute()
    const router = useRouter()
    const syncQuery = options.syncQuery ?? true

    const definition = ref<ReportViewerDefinition | null>(null)
    const values = ref<ReportParameterValues>({})
    const result = ref<ReportRunResult | null>(null)
    const errors = ref<string[]>([])
    const loading = ref(true)
    const notFound = ref(false)
    const running = ref(false)
    const exporting = ref<ReportExportFormat | null>(null)
    const nothingToExport = ref(false)
    const search = ref("")
    const pagination = ref<ReportPagination>(emptyPagination())

    // The request behind the rows on screen, so a download matches what the user sees even
    // after the form has been edited.
    let shownRequest: ReportRunRequest | null = null
    let loadId = 0
    let runId = 0
    // The form's values as last run (or as loaded), so a change back to them, or the load
    // itself, doesn't run the report again.
    let settledValues = ""
    // The query we last wrote to the URL ourselves (run() and clearRows() both keep it in sync
    // with the form), so a later change to the URL is reseeded into the form only when it's the
    // user following a different link to this same report (with different parameters) rather
    // than an echo of our own write.
    let lastSyncedQuery: string | null = null

    const canExport = computed(() => result.value !== null && result.value.rows.length > 0)

    /** Whether every required field has a value, so the report can run. */
    const ready = computed(
        () => definition.value !== null && hasRequiredValues(definition.value.parameters, values.value),
    )

    function valuesKey(report: ReportViewerDefinition): string {
        return JSON.stringify(toRequestParameters(report.parameters, values.value))
    }

    function buildRequest(report: ReportViewerDefinition): ReportRunRequest {
        const { page, rowsPerPage, sortBy, descending } = pagination.value
        return {
            parameters: toRequestParameters(report.parameters, values.value),
            page,
            perPage: report.paginate ? rowsPerPage : null,
            sortBy,
            sortDescending: descending,
            search: search.value.trim() === "" ? null : search.value.trim(),
        }
    }

    async function fetchRows(): Promise<void> {
        const report = definition.value
        if (report === null) {
            return
        }
        runId += 1
        const id = runId
        running.value = true
        errors.value = []
        nothingToExport.value = false
        const request = buildRequest(report)
        const outcome = await reportBuilderService.run(report.slug, request)
        if (id !== runId) {
            return
        }
        result.value = outcome.result
        errors.value = outcome.errors
        shownRequest = outcome.result === null ? null : request
        if (outcome.result !== null) {
            pagination.value = { ...pagination.value, rowsNumber: rowsNumber(outcome.result, pagination.value) }
        }
        running.value = false
    }

    /** Runs the report from the first page with the form's values, recording them in the URL. */
    async function run(): Promise<void> {
        const report = definition.value
        if (report === null) {
            return
        }
        settledValues = valuesKey(report)
        pagination.value = { ...pagination.value, page: 1 }
        if (syncQuery) {
            const query = toQuery(report.parameters, values.value)
            // Set before awaiting the replace, so the URL watcher below (which could run before
            // this function resumes) still recognizes this write as our own, not a navigation to
            // reseed from.
            lastSyncedQuery = queryKey(query)
            await router.replace({ query })
        }
        await fetchRows()
    }

    /** Drops the rows on screen (and any run still on its way) when a required field is emptied. */
    async function clearRows(report: ReportViewerDefinition): Promise<void> {
        runId += 1
        settledValues = valuesKey(report)
        running.value = false
        result.value = null
        errors.value = []
        nothingToExport.value = false
        shownRequest = null
        if (syncQuery) {
            const query = toQuery(report.parameters, values.value)
            lastSyncedQuery = queryKey(query)
            await router.replace({ query })
        }
    }

    /** Runs the report again once the form has settled on new values. */
    async function valuesChanged(): Promise<void> {
        const report = definition.value
        if (report === null || loading.value || valuesKey(report) === settledValues) {
            return
        }
        await (ready.value ? run() : clearRows(report))
    }

    /** A page or sort change from the table. */
    async function changePage(next: Omit<ReportPagination, "rowsNumber">): Promise<void> {
        pagination.value = { ...pagination.value, ...next }
        await fetchRows()
    }

    async function changeSearch(text: string | null): Promise<void> {
        search.value = text ?? ""
        pagination.value = { ...pagination.value, page: 1 }
        await fetchRows()
    }

    /** Downloads the report on screen; does nothing until a run has produced rows. */
    async function exportAs(format: ReportExportFormat): Promise<void> {
        const report = definition.value
        if (report === null || shownRequest === null) {
            return
        }
        // So a reply that outlasts the load or run it started under can't update feedback that
        // no longer belongs to what's on screen (a different report loaded, or this one ran
        // again, while the export was still in flight).
        const generation = loadId
        const started = runId
        exporting.value = format
        const outcome = await reportBuilderService.exportReport(report, format, shownRequest)
        if (generation === loadId && started === runId) {
            nothingToExport.value = outcome === "empty"
        }
        exporting.value = null
    }

    async function load(reportSlug: string): Promise<void> {
        loadId += 1
        const id = loadId
        runId += 1
        running.value = false
        loading.value = true
        result.value = null
        errors.value = []
        nothingToExport.value = false
        shownRequest = null
        search.value = ""
        const report = await reportBuilderService.getDefinition(reportSlug)
        if (id !== loadId) {
            return
        }
        definition.value = report
        notFound.value = report === null
        values.value = report
            ? initialValues(report.parameters, syncQuery ? route.query : {}, toValue(options.params))
            : {}
        // The report's default sort (if any) is applied by the server when sortBy is empty; it
        // isn't sent here as an explicit request, because the default sort column may be a
        // hidden or unsortable one (only an explicit, user-chosen sort must be visible and
        // sortable), or the source may be a procedure that pages itself and rejects any explicit
        // sort, even one that just repeats its own default order.
        pagination.value = report
            ? { ...emptyPagination(), rowsPerPage: report.paginate ? report.pageSize : ALL_ROWS }
            : emptyPagination()
        settledValues = report ? valuesKey(report) : ""
        lastSyncedQuery = syncQuery ? queryKey(route.query) : null
        loading.value = false
        if (report && hasRequiredValues(report.parameters, values.value)) {
            await fetchRows()
        }
    }

    watch(() => toValue(slug), load, { immediate: true })
    watchDebounced(values, valuesChanged, { debounce: AUTO_RUN_DELAY_MS, deep: true })

    // A change to the URL while staying on this same report - following a different link to it,
    // or the browser's back/forward - restores the form from the new query, the same way load()
    // does for a fresh visit. Skipped while load() is already in charge of the query (it guards
    // its own read of it above), and ignored when it's merely the echo of run() or clearRows()
    // writing the form's own values back to the URL.
    watch(
        () => route.query,
        (query) => {
            const report = definition.value
            if (!syncQuery || report === null || loading.value) {
                return
            }
            const key = queryKey(query)
            if (key === lastSyncedQuery) {
                return
            }
            lastSyncedQuery = key
            values.value = initialValues(report.parameters, query, toValue(options.params))
        },
    )

    return {
        definition,
        values,
        result,
        errors,
        loading,
        notFound,
        running,
        exporting,
        nothingToExport,
        search,
        pagination,
        canExport,
        ready,
        run,
        changePage,
        changeSearch,
        exportAs,
    }
}

export { rowsNumber, useReportBuilder }
export type { ReportPagination }
