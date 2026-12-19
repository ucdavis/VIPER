<template>
    <div>
        <StatusBanner
            v-if="error"
            type="error"
        >
            <strong>Error: </strong>{{ error }}
        </StatusBanner>
        <StatusBanner
            v-if="optionsError"
            type="error"
        >
            <strong>Error: </strong>{{ optionsError }}
            <template #action>
                <q-btn
                    flat
                    color="negative"
                    label="Retry"
                    @click="loadOptions"
                />
            </template>
        </StatusBanner>
        <YearErrorBanner
            v-if="yearFilter"
            :error="yearError"
        />

        <q-expansion-item
            v-model="filtersOpen"
            icon="filter_list"
            label="Filters"
            header-class="bg-grey-2 lt-md"
            class="q-mb-md"
        >
            <div class="row q-col-gutter-sm">
                <div
                    v-for="filter in definition.filters"
                    :key="filter.key"
                    class="col-12 col-sm-6 col-md-3"
                >
                    <q-input
                        v-if="filter.kind === 'text'"
                        v-model="values[filter.key]"
                        :label="filter.label"
                        dense
                        outlined
                        clearable
                        :debounce="INPUT_DEBOUNCE_MS"
                    />
                    <q-select
                        v-else
                        v-model="values[filter.key]"
                        :options="selectOptions(filter)"
                        :label="filter.label"
                        dense
                        options-dense
                        outlined
                        clearable
                        emit-value
                        map-options
                    />
                </div>
                <div class="col-6 col-md-3">
                    <q-input
                        v-model="values.from"
                        type="date"
                        label="Date From"
                        dense
                        outlined
                        clearable
                    />
                </div>
                <div class="col-6 col-md-3">
                    <q-input
                        v-model="values.to"
                        type="date"
                        label="Date To"
                        dense
                        outlined
                        clearable
                    />
                </div>
            </div>
        </q-expansion-item>
        <p
            class="sr-only"
            aria-live="polite"
        >
            {{ resultSummary }}
        </p>

        <q-table
            :rows="rows"
            :columns="definition.columns"
            row-key="id"
            :loading="isLoading"
            :pagination="{ sortBy: 'timeStamp', descending: true, rowsPerPage: 25 }"
            :title="definition.label"
            flat
            bordered
            dense
            wrap-cells
        >
            <template #bottom-row>
                <q-tr v-if="rows.length >= MAX_ROWS">
                    <q-td :colspan="definition.columns.length">
                        Showing the newest {{ MAX_ROWS }} entries. Narrow the filters to see older ones.
                    </q-td>
                </q-tr>
            </template>
        </q-table>
    </div>
</template>

<script setup lang="ts">
import { reactive, ref, computed, watch } from "vue"
import { watchDebounced } from "@vueuse/core"
import { useQuasar } from "quasar"
import { inflect } from "inflection"
import StatusBanner from "@/components/StatusBanner.vue"
import YearErrorBanner from "./YearErrorBanner.vue"
import { AuditLogService } from "../services/audit-log-service"
import { useYearContext } from "../composables/use-year-context"
import type { AuditLogDefinition, FilterOption } from "../constants/audit-logs"

const props = defineProps<{ definition: AuditLogDefinition }>()

const INPUT_DEBOUNCE_MS = 300
// Server-side row cap (AuditViewerService.MaxRows)
const MAX_ROWS = 2500

const { selectionYear, availableGradYears, error: yearError } = useYearContext()
const values = reactive<Record<string, string | number | null>>({ from: null, to: null })
const options = ref<Record<string, unknown>>({})
const rows = ref<Record<string, unknown>[]>([])
const isLoading = ref(false)
const error = ref<string | null>(null)
const optionsError = ref<string | null>(null)

const $q = useQuasar()
const filtersExpanded = ref(false)
// Always open on desktop; collapsible on phones, where the filters would push the results off screen
const filtersOpen = computed({
    get: () => $q.screen.gt.sm || filtersExpanded.value,
    set: (open: boolean) => {
        filtersExpanded.value = open
    },
})
// Announces the results after the filters change, since they apply without a button
const resultSummary = computed(() => {
    if (isLoading.value || error.value) return ""
    const count = rows.value.length >= MAX_ROWS ? `The newest ${MAX_ROWS}` : `${rows.value.length}`
    return `${count} ${inflect("entry", rows.value.length)} shown`
})

const yearFilter = computed(() => props.definition.filters.find((f) => f.kind === "year")?.key)
const yearOptions = computed<FilterOption[]>(() => availableGradYears.value.map((y) => ({ label: `${y}`, value: y })))

function selectOptions(filter: AuditLogDefinition["filters"][number]): FilterOption[] {
    return filter.kind === "year" ? yearOptions.value : (filter.options?.(options.value) ?? [])
}

let latestRequestId = 0
async function loadRows() {
    const requestId = ++latestRequestId
    isLoading.value = true
    const params = props.definition.toParams ? props.definition.toParams({ ...values }) : { ...values }
    const response = await AuditLogService.getLog(props.definition.key, params)
    // A slower, older request must not overwrite the results of a newer one.
    if (requestId !== latestRequestId) return
    rows.value = response.success ? response.result : []
    error.value = response.success ? null : (response.errors[0] ?? "Failed to load the audit log")
    isLoading.value = false
}

let latestOptionsId = 0
async function loadOptions() {
    const requestId = ++latestOptionsId
    const year = yearFilter.value ? values[yearFilter.value] : undefined
    const response = await AuditLogService.getLogOptions(props.definition.key, year ? { gradYear: year } : {})
    if (requestId !== latestOptionsId) return
    if (response.success) options.value = response.result
    optionsError.value = response.success ? null : (response.errors[0] ?? "Failed to load the filter options")
}

// The externship log defaults to the student selection year, as in ColdFusion.
watch(
    selectionYear,
    (year) => {
        if (yearFilter.value && values[yearFilter.value] === undefined && year !== null) {
            values[yearFilter.value] = year
        }
    },
    { immediate: true },
)
watch(
    () => (yearFilter.value ? values[yearFilter.value] : null),
    () => {
        // The student list is per grad year, so a chosen student may not exist in the new one
        if ("student" in values) values.student = null
        // So old choices are not offered if the reload is slow or fails
        options.value = {}
        void loadOptions()
    },
    { immediate: true },
)
// Drops a response for the old filters that arrives during the debounce
watch(values, () => {
    latestRequestId++
    isLoading.value = true
})
watchDebounced(values, () => void loadRows(), { debounce: INPUT_DEBOUNCE_MS, deep: true, immediate: true })
</script>

<style scoped>
:deep(.audit-detail) {
    white-space: pre-line;
    min-width: 16rem;
}
</style>
