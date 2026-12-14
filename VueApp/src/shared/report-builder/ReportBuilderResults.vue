<template>
    <div>
        <StatusBanner
            v-if="result.truncated"
            type="warning"
        >
            Only the first {{ ROW_CAP }} rows are shown. Narrow the filters to see the rest.
        </StatusBanner>
        <template v-if="showEmptyMessage">
            <!-- The toolbar still needs somewhere to go with no table to carry its #top-right
                 slot, so it's placed here instead, aligned the same way. -->
            <div class="row items-center justify-end q-mb-sm">
                <slot name="top-right" />
            </div>
            <StatusBanner type="info">
                {{ hasActiveFilter ? "No rows match these filters." : "No rows found." }}
            </StatusBanner>
        </template>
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
        >
            <template #top-right>
                <slot name="top-right" />
            </template>
        </ReportBuilderTable>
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
 * downloads live in the viewer around this component instead, so they survive a run that fails
 * and clears this component away; they're still passed in (as the #top-right slot) so they can
 * sit beside the table itself rather than floating above it.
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
