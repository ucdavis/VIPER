<template>
    <div class="q-pa-md">
        <h1>Visiting Students</h1>

        <StatusBanner
            v-if="pageError"
            type="error"
        >
            {{ pageError }}
        </StatusBanner>
        <YearErrorBanner :error="yearError" />

        <q-select
            :model-value="gradYear"
            :options="availableGradYears"
            label="Grad Year"
            dense
            options-dense
            outlined
            class="year-select q-mb-md"
            @update:model-value="setGradYear"
        />

        <section
            class="q-mb-lg"
            aria-labelledby="visitors-heading"
        >
            <div class="row items-center q-gutter-md q-mb-sm">
                <h2 id="visitors-heading">Visitors with UC Davis accounts</h2>
                <q-btn
                    ref="addVisitorButton"
                    color="positive"
                    icon="add"
                    label="Add Visitor"
                    :disable="cannotAdd"
                    @click="openVisitor(null)"
                />
            </div>
            <q-table
                :rows="visitors"
                :columns="visitorColumns"
                row-key="id"
                :loading="loading"
                :no-data-label="
                    visitorsFailed || yearError
                        ? 'The visiting students could not be loaded.'
                        : 'This grad year has no visiting students.'
                "
                :pagination="{ rowsPerPage: 0 }"
                hide-pagination
                dense
                flat
                bordered
            >
                <template #body-cell-actions="props">
                    <q-td :props="props">
                        <q-btn
                            flat
                            dense
                            round
                            icon="event"
                            color="primary"
                            :href="studentScheduleLink(props.row.mothraId)"
                            :aria-label="`Schedule for ${props.row.fullName} in Clinical Scheduler 1.0`"
                        />
                        <q-btn
                            flat
                            dense
                            round
                            icon="edit"
                            color="primary"
                            :aria-label="`Change weeks for ${props.row.fullName}`"
                            @click="openVisitor(props.row)"
                        />
                        <q-btn
                            flat
                            dense
                            round
                            icon="delete"
                            color="negative"
                            :aria-label="`Remove ${props.row.fullName}`"
                            @click="removeVisitor(props.row)"
                        />
                    </q-td>
                </template>
            </q-table>
        </section>

        <section aria-labelledby="external-heading">
            <div class="row items-center q-gutter-md q-mb-sm">
                <h2 id="external-heading">External students</h2>
                <q-btn
                    ref="addExternalButton"
                    color="positive"
                    icon="add"
                    label="Add External Student"
                    :disable="cannotAdd"
                    @click="openExternal(null)"
                />
                <q-toggle
                    v-model="includePromoted"
                    label="Show promoted students"
                />
            </div>
            <q-table
                :rows="externalStudents"
                :columns="externalColumns"
                row-key="externalStudentId"
                :loading="loading"
                :no-data-label="
                    externalFailed || yearError
                        ? 'The external students could not be loaded.'
                        : 'This grad year has no external students.'
                "
                :pagination="{ rowsPerPage: 0 }"
                hide-pagination
                dense
                flat
                bordered
            >
                <template #body-cell-actions="props">
                    <q-td :props="props">
                        <q-btn
                            flat
                            dense
                            round
                            icon="event"
                            color="primary"
                            :href="externalScheduleLink(props.row)"
                            :aria-label="`Schedule for ${props.row.firstName} ${props.row.lastName} in Clinical Scheduler 1.0`"
                        />
                        <template v-if="!props.row.mothraId">
                            <q-btn
                                flat
                                dense
                                round
                                icon="edit"
                                color="primary"
                                :aria-label="`Edit ${props.row.firstName} ${props.row.lastName}`"
                                @click="openExternal(props.row)"
                            />
                            <q-btn
                                flat
                                dense
                                no-caps
                                color="primary"
                                label="Promote"
                                :aria-label="`Promote ${props.row.firstName} ${props.row.lastName}`"
                                @click="openPromote(props.row)"
                            />
                            <q-btn
                                flat
                                dense
                                round
                                icon="delete"
                                color="negative"
                                :disable="props.row.scheduledWeeks > 0"
                                :aria-label="`Delete ${props.row.firstName} ${props.row.lastName}`"
                                aria-describedby="external-delete-hint"
                                @click="deleteExternal(props.row)"
                            />
                        </template>
                    </q-td>
                </template>
            </q-table>
            <p
                id="external-delete-hint"
                class="text-grey q-mt-sm"
            >
                An external student with scheduled weeks cannot be deleted.
            </p>
        </section>

        <ManagementDialog
            :model-value="dialog !== null"
            :title="dialogTitle"
            :form="{ visitorForm, externalForm, weekRange, campusEmail }"
            :is-edit="isEdit"
            :saving="saving"
            :error="allErrors"
            :submit-label="submitLabel"
            :return-focus="returnFocus"
            @update:model-value="dialog = null"
            @submit="submitDialog"
        >
            <template v-if="dialog === 'visitor'">
                <q-select
                    v-if="editingVisitor === null"
                    v-model="visitorForm.mothraId"
                    :options="peopleOptions"
                    :loading="searchingPeople"
                    emit-value
                    map-options
                    use-input
                    input-debounce="300"
                    label="Person (search by name, email ID or Mothra ID) *"
                    dense
                    options-dense
                    outlined
                    :rules="[required]"
                    @filter="searchPeople"
                />
                <p v-else>Visitor: <strong>{{ editingVisitor.fullName }}</strong></p>
            </template>

            <template v-if="dialog === 'external'">
                <div class="row q-col-gutter-sm">
                    <q-input
                        v-model="externalForm.firstName"
                        label="First Name *"
                        maxlength="100"
                        dense
                        outlined
                        class="col-6"
                        :rules="[required]"
                    />
                    <q-input
                        v-model="externalForm.lastName"
                        label="Last Name *"
                        maxlength="100"
                        dense
                        outlined
                        class="col-6"
                        :rules="[required]"
                    />
                </div>
                <q-input
                    v-model="externalForm.email"
                    type="email"
                    label="Email *"
                    maxlength="500"
                    dense
                    outlined
                    :rules="[required]"
                />
            </template>

            <div
                v-if="dialog === 'visitor' || dialog === 'external'"
                class="row q-col-gutter-sm"
            >
                <q-select
                    v-model="weekRange.startWeekId"
                    :options="weekOptions"
                    emit-value
                    map-options
                    clearable
                    :label="`Start week${weekSuffix}`"
                    dense
                    options-dense
                    outlined
                    class="col-6"
                    :rules="weekRules"
                />
                <q-select
                    v-model="weekRange.endWeekId"
                    :options="weekOptions"
                    emit-value
                    map-options
                    clearable
                    :label="`End week${weekSuffix}`"
                    dense
                    options-dense
                    outlined
                    class="col-6"
                    :rules="weekRules"
                />
            </div>

            <template v-if="dialog === 'promote' && promoting">
                <p>
                    Link {{ promoting.firstName }} {{ promoting.lastName }} to their UC Davis account. They become a
                    visitor for {{ gradYear }}, and their {{ promoting.scheduledWeeks }} scheduled
                    {{ inflect("week", promoting.scheduledWeeks) }} move to the account.
                </p>
                <q-input
                    v-model="campusEmail"
                    type="email"
                    label="UC Davis email *"
                    dense
                    outlined
                    :rules="[required]"
                />
            </template>
        </ManagementDialog>
    </div>
</template>

<script setup lang="ts">
import { computed, inject, nextTick, reactive, ref, useTemplateRef, watch } from "vue"
import type { QTableColumn } from "quasar"
import { inflect } from "inflection"
import StatusBanner from "@/components/StatusBanner.vue"
import YearErrorBanner from "../components/YearErrorBanner.vue"
import { showStatusNotification } from "@/composables/status-notification"
import { useConfirmDialog } from "@/composables/use-confirm-dialog"
import { usePersonSearch } from "@/composables/use-person-search"
import ManagementDialog from "../components/ManagementDialog.vue"
import { useYearContext } from "../composables/use-year-context"
import { VisitingStudentService } from "../services/visiting-student-service"
import { YearSettingsService } from "../services/year-settings-service"
import { required } from "../utils/form-rules"
import type { ManagedWeek } from "../types/management-types"
import type { ExternalStudent, ExternalStudentSettings, Visitor } from "../types/visiting-types"

type Dialog = "visitor" | "external" | "promote"

// Length of "YYYY-MM-DD"
const DATE_LENGTH = 10
const EMPTY_EXTERNAL: ExternalStudentSettings = {
    firstName: "",
    lastName: "",
    email: "",
    startWeekId: null,
    endWeekId: null,
}

const { gradYear, availableGradYears, setGradYear, error: yearError } = useYearContext()
const { confirmAction } = useConfirmDialog()

const visitors = ref<Visitor[]>([])
const externalStudents = ref<ExternalStudent[]>([])
const weeks = ref<ManagedWeek[]>([])
const includePromoted = ref(false)
const loading = ref(false)
// The dialogs offer the year's weeks, so adding waits for them to load
const cannotAdd = computed(() => gradYear.value === null || loading.value)
const saving = ref(false)
const error = ref<string | null>(null)
// Kept apart from error, so a list load cannot clear a save failure
const loadError = ref<string | null>(null)
const visitorsFailed = ref(false)
const externalFailed = ref(false)

const dialog = ref<Dialog | null>(null)
// Still set while the closed dialog hands focus back
const lastDialog = ref<Dialog | null>(null)
const addVisitorButton = useTemplateRef<{ $el: HTMLElement }>("addVisitorButton")
const addExternalButton = useTemplateRef<{ $el: HTMLElement }>("addExternalButton")
const returnFocus = computed(() => (lastDialog.value === "visitor" ? addVisitorButton.value : addExternalButton.value))
// The year can change while a dialog is open, such as with the Back button
const dialogYear = ref<number | null>(null)
const editingVisitor = ref<Visitor | null>(null)
const editingExternal = ref<ExternalStudent | null>(null)
const promoting = ref<ExternalStudent | null>(null)
const visitorForm = reactive({ mothraId: null as string | null })
const externalForm = reactive({ firstName: "", lastName: "", email: "" })
const weekRange = reactive({ startWeekId: null as number | null, endWeekId: null as number | null })
const campusEmail = ref("")
const {
    options: peopleOptions,
    loading: searchingPeople,
    searchPeople,
} = usePersonSearch(async (text) => {
    const response = await VisitingStudentService.searchPeople(text)
    if (!response.success) return null
    return response.result.map((p) => ({
        label: p.mailId ? `${p.fullName} (${p.mailId})` : p.fullName,
        value: p.mothraId,
    }))
})

const weekNums = computed(() => new Map(weeks.value.map((w) => [w.weekId, w.weekNum])))
const weekNum = (id: number | null) => (id === null ? undefined : weekNums.value.get(id))
const weekLabel = (start: number | null, end: number | null) =>
    start === null ? "" : `Weeks ${weekNum(start) ?? "?"} - ${weekNum(end) ?? "?"}`
const weekOptions = computed(() =>
    weeks.value.map((w) => ({ label: `Week ${w.weekNum} (${w.dateStart.slice(0, DATE_LENGTH)})`, value: w.weekId })),
)
const allErrors = computed(() => [loadError.value, error.value].filter(Boolean).join(" ") || null)
// While a dialog is open it shows the errors itself
const pageError = computed(() => (dialog.value ? null : allErrors.value))
const isEdit = computed(
    () =>
        (dialog.value === "visitor" && editingVisitor.value !== null) ||
        (dialog.value === "external" && editingExternal.value !== null),
)
const submitLabel = computed(() => (dialog.value === "promote" ? "Promote" : "Save"))
// An external student's weeks are optional
const weekRules = computed(() => (dialog.value === "visitor" ? [required] : []))
const weekSuffix = computed(() => (dialog.value === "visitor" ? " *" : ""))
const dialogTitle = computed(() => {
    if (dialog.value === "visitor") return editingVisitor.value ? "Change Visitor Weeks" : "Add Visitor"
    if (dialog.value === "external") return editingExternal.value ? "Edit External Student" : "Add External Student"
    return "Promote to UC Davis Account"
})

// Student schedules are not in VIPER 2 yet, so the schedule buttons open them in VIPER 1
const viperOneUrl = inject<string>("viperOneUrl", "/")
// VIPER 1 schedules show its session's grad year, so the link sets it to this page's year first
function scheduleLink(query: string) {
    const schedule = `/clinicalscheduler/schedule/default.cfm?${query}`
    return `${viperOneUrl}clinicalscheduler/default.cfm?page=gradYear&GradYear=${gradYear.value}&returnUrl=${encodeURIComponent(schedule)}`
}
const studentScheduleLink = (mothraId: string) => scheduleLink(`page=student&mothraId=${encodeURIComponent(mothraId)}`)
// VIPER 1 does not open a promoted student's external record, so theirs is under their UC Davis account
function externalScheduleLink(student: ExternalStudent) {
    return student.mothraId
        ? studentScheduleLink(student.mothraId)
        : scheduleLink(`page=scheduleExternal&externalStudentId=${student.externalStudentId}`)
}

const visitorColumns: QTableColumn<Visitor>[] = [
    { name: "fullName", label: "Name", field: "fullName", align: "left", sortable: true },
    { name: "mothraId", label: "Mothra ID", field: "mothraId", align: "left" },
    {
        name: "weeks",
        label: "Weeks",
        field: (v) => `Weeks ${v.startWeekNum ?? "?"} - ${v.endWeekNum ?? "?"}`,
        align: "left",
    },
    { name: "actions", label: "Actions", field: "id" },
]
const externalColumns: QTableColumn<ExternalStudent>[] = [
    { name: "name", label: "Name", field: (s) => `${s.lastName}, ${s.firstName}`, align: "left", sortable: true },
    { name: "email", label: "Email", field: "email", align: "left" },
    { name: "weeks", label: "Weeks", field: (s) => weekLabel(s.startWeekId, s.endWeekId), align: "left" },
    { name: "scheduledWeeks", label: "Scheduled Weeks", field: "scheduledWeeks", align: "left" },
    { name: "mothraId", label: "Promoted To", field: (s) => s.mothraId ?? "", align: "left" },
    { name: "actions", label: "Actions", field: "externalStudentId" },
]

function rowsOf<T>(response: { success: boolean; result: T[] }) {
    return response.success ? response.result : []
}

let latestLoadId = 0
// The year whose weeks are loaded; a reload for the same year keeps its rows and weeks
let loadedYear: number | null = null
function ok<T>(result: T) {
    return { result, success: true, errors: [] as string[] }
}

// So no action can send the previous year's row or week with the new year
function clearYear() {
    loadedYear = null
    visitors.value = []
    externalStudents.value = []
    weeks.value = []
}
async function load() {
    const loadId = ++latestLoadId
    const year = gradYear.value
    if (year === null) return
    const sameYear = year === loadedYear
    if (!sameYear) clearYear()
    loading.value = true
    const [visitorResponse, externalResponse, weekResponse] = await Promise.all([
        VisitingStudentService.getVisitors(year),
        VisitingStudentService.getExternalStudents(year, includePromoted.value),
        sameYear ? Promise.resolve(ok(weeks.value)) : YearSettingsService.getWeeks(year),
    ])
    // A newer year or filter has started its own load
    if (loadId !== latestLoadId) return
    loading.value = false
    visitorsFailed.value = !visitorResponse.success
    externalFailed.value = !externalResponse.success
    visitors.value = rowsOf(visitorResponse)
    externalStudents.value = rowsOf(externalResponse)
    weeks.value = rowsOf(weekResponse)
    // A failed weeks load is tried again by the next load
    if (weekResponse.success) loadedYear = year
    const errors = [...visitorResponse.errors, ...externalResponse.errors, ...weekResponse.errors]
    loadError.value = errors.join(" ") || null
}

// A removed or promoted row takes the focused button with it
async function refocusIfLost(button: { $el: HTMLElement } | null) {
    await nextTick()
    if (document.activeElement === document.body) button?.$el.focus()
}

// Counts dialog openings, so a save that ends after its dialog was replaced leaves the new one open
let openCount = 0

function open(kind: Dialog) {
    openCount++
    lastDialog.value = kind
    error.value = null
    dialogYear.value = gradYear.value
    dialog.value = kind
}

function openVisitor(visitor: Visitor | null) {
    editingVisitor.value = visitor
    visitorForm.mothraId = null
    weekRange.startWeekId = visitor?.startWeekId ?? null
    weekRange.endWeekId = visitor?.endWeekId ?? null
    open("visitor")
}

function openExternal(student: ExternalStudent | null) {
    editingExternal.value = student
    const { firstName, lastName, email, startWeekId, endWeekId } = student ?? EMPTY_EXTERNAL
    Object.assign(externalForm, { firstName, lastName, email })
    Object.assign(weekRange, { startWeekId, endWeekId })
    open("external")
}

function openPromote(student: ExternalStudent) {
    promoting.value = student
    campusEmail.value = ""
    open("promote")
}

function saveVisitor(year: number) {
    const { startWeekId, endWeekId } = weekRange
    if (startWeekId === null || endWeekId === null) return null
    return editingVisitor.value
        ? VisitingStudentService.updateVisitor(year, editingVisitor.value.id, { startWeekId, endWeekId })
        : VisitingStudentService.addVisitor(year, visitorForm.mothraId ?? "", { startWeekId, endWeekId })
}

function saveExternal(year: number) {
    const student: ExternalStudentSettings = { ...externalForm, ...weekRange }
    return VisitingStudentService.saveExternalStudent(year, editingExternal.value?.externalStudentId ?? null, student)
}

function dialogRequest(year: number): Promise<{ success: boolean; errors: string[] }> | null {
    if (dialog.value === "visitor") return saveVisitor(year)
    if (dialog.value === "external") return saveExternal(year)
    return promoting.value
        ? VisitingStudentService.promote(year, promoting.value.externalStudentId, campusEmail.value)
        : null
}

async function submitDialog() {
    const year = dialogYear.value
    const request = year === null ? null : dialogRequest(year)
    if (!request) return

    const opened = openCount
    const kind = dialog.value
    saving.value = true
    const response = await request
    saving.value = false
    if (!response.success) {
        const reason = response.errors.join(" ") || "The change could not be saved."
        // A dialog opened since then shows it too, so it must not read as that dialog's failure
        error.value = opened === openCount ? reason : `An earlier change was not saved: ${reason}`
        return
    }
    error.value = null
    showStatusNotification(kind === "promote" ? "Promoted the student." : "Saved.")
    if (opened === openCount) dialog.value = null
    await load()
    // The reload can drop the row whose button opened the dialog after the dialog has returned focus to it
    void refocusIfLost(kind === "visitor" ? addVisitorButton.value : addExternalButton.value)
}

async function removeVisitor(visitor: Visitor) {
    const year = gradYear.value
    if (year === null) return
    const confirmed = await confirmAction({
        title: `Remove ${visitor.fullName}?`,
        message: `They will no longer be a visiting student in ${year}.`,
        okLabel: "Remove",
        okColor: "negative",
    })
    if (!confirmed) return
    const response = await VisitingStudentService.removeVisitor(year, visitor.id)
    if (!response.success) {
        error.value = response.errors.join(" ") || "The change could not be saved."
        return
    }
    error.value = null
    showStatusNotification(`Removed ${visitor.fullName}.`)
    await load()
    void refocusIfLost(addVisitorButton.value)
}

async function deleteExternal(student: ExternalStudent) {
    const year = gradYear.value
    if (year === null) return
    const name = `${student.firstName} ${student.lastName}`
    const confirmed = await confirmAction({
        title: `Delete ${name}?`,
        message: "This cannot be undone.",
        okLabel: "Delete",
        okColor: "negative",
    })
    if (!confirmed) return
    const response = await VisitingStudentService.deleteExternalStudent(year, student.externalStudentId)
    if (!response.success) {
        error.value = response.errors.join(" ") || "The change could not be saved."
        return
    }
    error.value = null
    showStatusNotification(`Deleted ${name}.`)
    await load()
    void refocusIfLost(addExternalButton.value)
}

watch([gradYear, includePromoted], load, { immediate: true })
// The dialog's weeks and wording are the page year's, so it cannot outlive a year change
watch(gradYear, () => {
    dialog.value = null
})
</script>

<style scoped>
.year-select {
    max-width: 12rem;
}
</style>
