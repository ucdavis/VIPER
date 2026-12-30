import { computed } from "vue"
import { useRoute, useRouter } from "vue-router"
import { useAsyncState } from "@vueuse/core"
import type { LocationQuery, RouteLocationNormalized, RouteLocationRaw } from "vue-router"
import { PageDataService } from "../services/page-data-service"

/** Query keys that carry the working grad year and the student selection year */
const YEAR_QUERY_KEYS = ["year", "selectionYear"] as const

function parseYear(value: LocationQuery[string] | undefined): number | null {
    return typeof value === "string" && /^\d{4}$/u.test(value) ? Number(value) : null
}

/**
 * Router guard step: keeps the year context in the URL when navigating between pages that
 * did not set it themselves. Returns the redirected location, or undefined when nothing is missing.
 */
type YearRoute = Pick<RouteLocationNormalized, "path" | "hash" | "query">

function carryYearContext(to: YearRoute, from: YearRoute): RouteLocationRaw | undefined {
    const missing = YEAR_QUERY_KEYS.filter((key) => from.query[key] !== undefined && to.query[key] === undefined)
    if (missing.length === 0) {
        return undefined
    }
    const carried = Object.fromEntries(missing.map((key) => [key, from.query[key]]))
    return { path: to.path, hash: to.hash, query: { ...to.query, ...carried } }
}

/**
 * The working grad year and selection year. The URL query is the source of truth; when absent,
 * the defaults from the Status table apply. The server validates any year it is sent.
 */
function useYearContext() {
    const route = useRoute()
    const router = useRouter()
    const { state: defaults, error } = useAsyncState(() => PageDataService.getPageData(), null)

    const gradYear = computed(() => parseYear(route.query.year) ?? defaults.value?.currentGradYear ?? null)
    const selectionYear = computed(
        () => parseYear(route.query.selectionYear) ?? defaults.value?.currentSelectionYear ?? null,
    )

    function setGradYear(value: number) {
        return router.replace({ query: { ...route.query, year: String(value) } })
    }

    return {
        gradYear,
        selectionYear,
        availableGradYears: computed(() => defaults.value?.availableGradYears ?? []),
        error,
        setGradYear,
    }
}

export { useYearContext, carryYearContext, parseYear }
