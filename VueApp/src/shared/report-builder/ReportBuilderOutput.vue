<template>
    <StatusBanner
        v-if="errors.length > 0"
        type="error"
    >
        <ul class="q-my-none q-pl-md">
            <li
                v-for="error in errors"
                :key="error"
            >
                {{ error }}
            </li>
        </ul>
    </StatusBanner>

    <!--
        One instance for every state (loading, a failed run, an empty result, a populated one), so
        a run settling never remounts it mid-search and drops the user's cursor or an unsubmitted,
        still-debouncing keystroke along with it. ReportBuilderResults no longer hosts its own copy.
    -->
    <div
        v-if="showToolbar"
        class="row items-center justify-end q-mb-sm"
    >
        <ExportToolbar
            v-bind="toolbarProps"
            @update:filter="changeSearch"
        />
    </div>
    <StatusBanner
        v-if="nothingToExport"
        type="info"
        live="assertive"
    >
        There's nothing to download: the report has no rows.
    </StatusBanner>

    <ReportBuilderResults
        v-if="result !== null"
        :result="result"
        :pagination="pagination"
        :paginate="definition.paginate"
        :can-sort="definition.canSort"
        :title="definition.title"
        :running="running"
        :has-active-filter="hasActiveFilter"
        @request="changePage"
    />
</template>

<script setup lang="ts">
import { computed } from "vue"
import ExportToolbar from "@/components/ExportToolbar.vue"
import StatusBanner from "@/components/StatusBanner.vue"
import ReportBuilderResults from "./ReportBuilderResults.vue"
import type { ReportPagination } from "./use-report-builder"
import type { ReportExportFormat, ReportRunResult, ReportViewerDefinition } from "./report-builder-types"

/**
 * The errors, export toolbar and results for a loaded report, split out of ReportViewerLoaded so
 * each stays under the Vue template complexity threshold.
 */
const props = defineProps<{
    definition: ReportViewerDefinition
    result: ReportRunResult | null
    errors: string[]
    running: boolean
    showToolbar: boolean
    pagination: ReportPagination
    search: string
    hasActiveFilter: boolean
    canExport: boolean
    exporting: ReportExportFormat | null
    nothingToExport: boolean
    exportAs: (format: ReportExportFormat) => Promise<void>
    changePage: (next: Omit<ReportPagination, "rowsNumber">) => Promise<void>
    changeSearch: (text: string | null) => Promise<void>
}>()

const excelExport = computed(() =>
    props.definition.allowExcel && props.canExport ? () => props.exportAs("xlsx") : undefined,
)
const pdfExport = computed(() =>
    props.definition.allowPdf && props.canExport ? () => props.exportAs("pdf") : undefined,
)

const toolbarProps = computed(() => ({
    filter: props.search,
    showSearch: props.definition.canSearch,
    excelExport: excelExport.value,
    pdfExport: pdfExport.value,
    busy: props.exporting !== null,
}))
</script>
