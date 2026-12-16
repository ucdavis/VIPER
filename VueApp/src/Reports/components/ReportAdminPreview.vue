<template>
    <section
        aria-labelledby="report-admin-preview"
        class="q-mb-lg"
    >
        <h2 id="report-admin-preview">Preview</h2>
        <p class="text-grey">
            Runs the report as the form now stands, without saving it, {{ PREVIEW_ROWS }} rows at a time. Parameters
            start at their defaults; change them below to test a particular value.
        </p>
        <ReportBuilderForm
            v-if="previewParameters.length > 0"
            v-model="previewValues"
            :parameters="previewParameters"
            @submit="preview(1)"
        />
        <q-btn
            outline
            no-caps
            color="primary"
            icon="visibility"
            label="Preview"
            :loading="running"
            @click="preview(1)"
        >
            <template #loading>
                <q-spinner
                    size="1em"
                    class="q-mr-sm"
                />
                Preview
            </template>
        </q-btn>
        <StatusBanner
            v-if="errors.length > 0"
            type="error"
            class="q-mt-md"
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
        <ReportBuilderTable
            v-if="result !== null"
            class="q-mt-md"
            :columns="result.columns"
            :rows="result.rows"
            :pagination="pagination"
            :paginate="true"
            :can-sort="!selfPaging"
            fixed-page-size
            title="Preview"
            :loading="running"
            @request="changePage"
        />
    </section>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue"
import StatusBanner from "@/components/StatusBanner.vue"
import ReportBuilderForm from "@/shared/report-builder/ReportBuilderForm.vue"
import ReportBuilderTable from "@/shared/report-builder/ReportBuilderTable.vue"
import { rowsNumber } from "@/shared/report-builder/use-report-builder"
import type { ReportPagination } from "@/shared/report-builder/use-report-builder"
import { initialValues, toRequestParameters } from "@/shared/report-builder/report-builder-query"
import type {
    ReportParameterValues,
    ReportRunResult,
    ReportViewerParameter,
} from "@/shared/report-builder/report-builder-types"
import { reportAdminService } from "../admin/report-admin-service"
import type { ReportEditRequest, ReportParameterEdit } from "../admin/report-admin-types"

/**
 * A page of the unsaved report, so the admin can check it before saving. `selfPaging` is true
 * for a procedure that pages itself in SQL: its rows come back in the source's own order, so
 * ReportRunService.Sort() always rejects a requested sort, same as the real viewer.
 */
const { report, selfPaging = false } = defineProps<{ report: ReportEditRequest; selfPaging?: boolean }>()

// The server's preview page size (ReportLimits.PreviewRows).
const PREVIEW_ROWS = 50

/**
 * Only a user-entered parameter needs a preview input: the others (computed, fixed) never
 * take a run-time value. A choice list that comes from a `choicesSource` view can't be resolved
 * here, so that parameter previews as free text instead of an empty, unusable dropdown. A
 * MultiChoice one stays a single text field too (there's no known list to drive a multi-select
 * from), but keeps taking more than one value: see `toFreeTextMultiChoiceValues` below.
 */
function toPreviewParameters(parameters: ReportParameterEdit[]): ReportViewerParameter[] {
    return parameters
        .filter((parameter) => parameter.binding === "UserInput")
        .map((parameter) => {
            const hasChoices = (parameter.choicesList?.length ?? 0) > 0
            const unresolvableChoices = (parameter.type === "Choice" || parameter.type === "MultiChoice") && !hasChoices
            return {
                name: parameter.name,
                label: parameter.label ?? parameter.name,
                type: unresolvableChoices ? "Text" : parameter.type,
                required: parameter.required,
                defaultValue: parameter.defaultValue,
                choices: unresolvableChoices ? null : parameter.choicesList,
            }
        })
}

/** Names of the MultiChoice parameters previewed as free text, since their one field can still
 *  stand for several values: a comma splits them apart when the preview actually runs. */
const freeTextMultiChoiceNames = computed(
    () =>
        new Set(
            report.parameters
                .filter(
                    (parameter) =>
                        parameter.binding === "UserInput" &&
                        parameter.type === "MultiChoice" &&
                        (parameter.choicesList?.length ?? 0) === 0,
                )
                .map((parameter) => parameter.name),
        ),
)

/** Splits each free-text MultiChoice field's typed value into the several it stands for. */
function toFreeTextMultiChoiceValues(values: Record<string, string[]>): Record<string, string[]> {
    const next = { ...values }
    for (const name of freeTextMultiChoiceNames.value) {
        const [text] = next[name] ?? []
        next[name] = text
            ? text
                  .split(",")
                  .map((value) => value.trim())
                  .filter((value) => value !== "")
            : []
    }
    return next
}

const previewParameters = computed(() => toPreviewParameters(report.parameters))
const previewValues = ref<ReportParameterValues>(initialValues(previewParameters.value, {}))

// Seeds defaults for a parameter the admin just added, without clobbering one they're already
// editing; a parameter whose type changed (even keeping the same name) gets reseeded too, since
// its old value may be the wrong shape for the new type (a list where a scalar is now expected,
// or the reverse).
let previousTypes = new Map(previewParameters.value.map((parameter) => [parameter.name, parameter.type]))
watch(previewParameters, (parameters) => {
    const seeded = initialValues(parameters, {})
    const next: ReportParameterValues = { ...previewValues.value }
    for (const parameter of parameters) {
        if (!(parameter.name in next) || previousTypes.get(parameter.name) !== parameter.type) {
            next[parameter.name] = seeded[parameter.name]
        }
    }
    previewValues.value = next
    previousTypes = new Map(parameters.map((parameter) => [parameter.name, parameter.type]))
})

const result = ref<ReportRunResult | null>(null)
const errors = ref<string[]>([])
const running = ref(false)
const pagination = ref<ReportPagination>({
    page: 1,
    rowsPerPage: PREVIEW_ROWS,
    sortBy: null,
    descending: false,
    rowsNumber: 0,
})

// So the last request's reply wins, not whichever reply happens to arrive first.
let requestId = 0

/** The columns a sort request can still use; one the admin just removed or hid can't. */
const sortableColumns = computed(
    () =>
        new Set(
            report.columns.filter((column) => column.visible && column.sortable).map((column) => column.sourceColumn),
        ),
)

async function preview(page: number): Promise<void> {
    requestId += 1
    const id = requestId

    // A sort from before the admin removed, hid or renamed that column (or switched to a
    // self-paging procedure, which the viewer never lets sort at all) would otherwise fail every
    // preview from here on, since nothing else ever clears it.
    if (pagination.value.sortBy !== null && (selfPaging || !sortableColumns.value.has(pagination.value.sortBy))) {
        pagination.value = { ...pagination.value, sortBy: null, descending: false }
    }

    running.value = true
    const { sortBy, descending } = pagination.value
    const outcome = await reportAdminService.preview(report, {
        parameters: toFreeTextMultiChoiceValues(toRequestParameters(previewParameters.value, previewValues.value)),
        page,
        perPage: null,
        sortBy,
        sortDescending: descending,
        search: null,
    })
    if (id !== requestId) {
        return
    }

    running.value = false
    result.value = outcome.result
    errors.value = outcome.errors
    pagination.value = {
        ...pagination.value,
        page,
        rowsNumber:
            outcome.result === null ? pagination.value.rowsNumber : rowsNumber(outcome.result, pagination.value),
    }
}

async function changePage(next: Omit<ReportPagination, "rowsNumber">): Promise<void> {
    pagination.value = { ...pagination.value, sortBy: next.sortBy, descending: next.descending }
    await preview(next.page)
}
</script>
