<template>
    <div>
        <StatusBanner
            v-if="result.truncated"
            type="warning"
        >
            Only the first {{ ROW_CAP }} rows are shown. Narrow the filters to see the rest.
        </StatusBanner>
        <StatusBanner
            v-if="showEmptyMessage"
            type="info"
        >
            {{ hasActiveFilter ? "No rows match these filters." : "No rows found." }}
        </StatusBanner>
        <ReportBuilderTable
            v-else
            :columns="result.columns"
            :rows="result.rows"
            :pagination="pagination"
            :paginate="paginate"
            :can-sort="canSort"
            :title="title"
            :loading="running"
            @request="emit('request', $event)"
        />
    </div>
</template>

<script setup lang="ts">
import { computed } from "vue"
import StatusBanner from "@/components/StatusBanner.vue"
import ReportBuilderTable from "./ReportBuilderTable.vue"
import type { ReportPagination } from "./use-report-builder"
import type { ReportRunResult } from "./report-builder-types"

/**
 * A run's rows, and notes for a result that was cut short or is empty. The search box and
 * downloads live in the viewer around this component instead (ReportBuilderOutput), so a single
 * instance of them survives this component being swapped in and out across a run that fails,
 * empties out or returns rows, rather than being recreated with each.
 */
const props = defineProps<{
    result: ReportRunResult
    pagination: ReportPagination
    paginate: boolean
    /** False for a source that pages itself in SQL: neither applies to rows it never returned. */
    canSort: boolean
    title: string
    running: boolean
    /** Whether a search or parameter filter narrowed this run, so an empty result can say which
     *  of "no rows found" or "no rows match these filters" actually fits. */
    hasActiveFilter?: boolean
}>()

const emit = defineEmits<{
    (e: "request", pagination: Omit<ReportPagination, "rowsNumber">): void
}>()

// The server's row cap (ReportLimits.MaxRows).
const ROW_CAP = "50,000"

const showEmptyMessage = computed(() => props.result.rows.length === 0 && !props.running && props.pagination.page === 1)
</script>
