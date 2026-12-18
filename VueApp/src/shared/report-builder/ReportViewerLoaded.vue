<template>
    <p v-if="definition.description">{{ definition.description }}</p>
    <StatusBanner
        v-if="definition.sensitiveNotice"
        type="info"
        icon="lock"
        live="off"
    >
        {{ definition.sensitiveNotice }}
    </StatusBanner>

    <ReportBuilderForm
        v-if="definition.parameters.length > 0"
        v-model="values"
        :parameters="definition.parameters"
        @submit="run"
    />

    <p
        v-if="!ready"
        class="text-grey-8"
    >
        Fill in the required fields to see the report.
    </p>
    <div
        v-else-if="running && result === null"
        class="q-my-md"
    >
        <!-- The hidden live region below announces this; the spinner is decorative. -->
        <q-spinner-dots
            size="2rem"
            color="primary"
            aria-hidden="true"
        />
    </div>

    <ReportBuilderOutput
        :definition="definition"
        :result="result"
        :errors="errors"
        :running="running"
        :show-toolbar="showToolbar"
        :pagination="pagination"
        :search="search"
        :has-active-filter="hasActiveFilter"
        :can-export="canExport"
        :exporting="exporting"
        :nothing-to-export="nothingToExport"
        :export-as="exportAs"
        :change-page="changePage"
        :change-search="changeSearch"
    />

    <!--
        Always mounted, starting empty, so a filter's auto-run (which replaces the table below
        without any navigation) is still announced. A banner shown only once the run settles
        would be too late: the screen reader needs this element in the page before its text
        changes to notice the change at all.
    -->
    <div
        role="status"
        class="sr-only"
    >
        {{ runStatus }}
    </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue"
import { inflect } from "inflection"
import StatusBanner from "@/components/StatusBanner.vue"
import ReportBuilderForm from "./ReportBuilderForm.vue"
import ReportBuilderOutput from "./ReportBuilderOutput.vue"
import { isEmptyValue } from "./report-builder-query"
import type { ReportPagination } from "./use-report-builder"
import type {
    ReportExportFormat,
    ReportParameterValues,
    ReportRunResult,
    ReportViewerDefinition,
} from "./report-builder-types"

/**
 * A loaded report's form, status and results - everything ReportViewer shows once the report's
 * definition has come back, split out so each stays under the Vue template complexity threshold.
 */
const props = defineProps<{
    definition: ReportViewerDefinition
    result: ReportRunResult | null
    errors: string[]
    running: boolean
    ready: boolean
    pagination: ReportPagination
    search: string
    canExport: boolean
    exporting: ReportExportFormat | null
    nothingToExport: boolean
    exportAs: (format: ReportExportFormat) => Promise<void>
    run: () => Promise<void>
    changePage: (next: Omit<ReportPagination, "rowsNumber">) => Promise<void>
    changeSearch: (text: string | null) => Promise<void>
}>()

const values = defineModel<ReportParameterValues>({ required: true })

/** True once the search box or any parameter has narrowed the run, for "no rows match these
 *  filters" vs. the plain "no rows found". */
const hasActiveFilter = computed(
    () =>
        props.search.trim().length > 0 || props.definition.parameters.some((p) => !isEmptyValue(values.value[p.name])),
)

/**
 * Once a run has settled (succeeded or failed), the toolbar stays up through a later retry too:
 * fetchRows() clears errors right when it starts, before result is filled in, which would
 * otherwise make the plain settled check below false again for the retry's whole duration and
 * unmount the search box along with it, losing focus and the way to change it and try again.
 * Reset for a newly loaded report, so its own first run still hides the toolbar until it settles.
 */
const settledOnce = ref(false)
watch(
    () => props.definition.slug,
    () => {
        settledOnce.value = false
    },
)
watch(
    () => props.result !== null || props.errors.length > 0,
    (settled) => {
        if (settled) {
            settledOnce.value = true
        }
    },
    { immediate: true },
)

/**
 * The toolbar stays up once a run has settled, even one that failed, so a failed run - or a
 * retry after one - doesn't unmount the search box along with it and leave no way to change it
 * and try again.
 */
const showToolbar = computed(
    () => props.ready && (settledOnce.value || props.result !== null || props.errors.length > 0),
)

/** What to tell a screen reader about the report's state, empty until there's something to say. */
const runStatus = computed(() => {
    if (!props.ready) {
        return ""
    }
    if (props.running) {
        return "Running report"
    }
    if (props.result === null) {
        return ""
    }
    return `${props.result.rows.length} ${inflect("row", props.result.rows.length)}`
})
</script>
