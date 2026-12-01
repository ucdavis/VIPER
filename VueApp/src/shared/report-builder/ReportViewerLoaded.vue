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
        Kept mounted across a failed run (result null, errors not empty), not only a successful
        one, so a run that fails doesn't take the search box down with it and strand the user with
        no way to change what they searched for.
    -->
    <ExportToolbar
        v-if="showToolbar"
        class="q-mb-sm"
        :filter="search"
        :show-search="definition.canSearch"
        :excel-export="definition.allowExcel && canExport ? () => exportAs('xlsx') : undefined"
        :pdf-export="definition.allowPdf && canExport ? () => exportAs('pdf') : undefined"
        :busy="exporting !== null"
        @update:filter="changeSearch"
    />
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
        @request="changePage"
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
import { computed } from "vue"
import { inflect } from "inflection"
import ExportToolbar from "@/components/ExportToolbar.vue"
import StatusBanner from "@/components/StatusBanner.vue"
import ReportBuilderForm from "./ReportBuilderForm.vue"
import ReportBuilderResults from "./ReportBuilderResults.vue"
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

/**
 * The toolbar stays up once a run has settled, even one that failed, so a failed run doesn't
 * unmount the search box along with it and leave no way to change it and try again.
 */
const showToolbar = computed(() => props.ready && (props.result !== null || props.errors.length > 0))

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
