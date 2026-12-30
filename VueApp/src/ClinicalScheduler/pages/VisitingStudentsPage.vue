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

        <div class="control-row q-mb-md">
            <q-select
                :model-value="gradYear"
                :options="availableGradYears"
                label="Grad Year"
                dense
                options-dense
                outlined
                class="year-select"
                @update:model-value="setGradYear"
            />
            <q-input
                v-if="showSearch"
                v-model="search"
                label="Search students"
                dense
                outlined
                clearable
                type="search"
            />
        </div>

        <section
            class="q-mb-lg"
            aria-labelledby="visitors-heading"
        >
            <div class="control-row q-mb-sm">
                <h2 id="visitors-heading">Have TAF and VIPER access</h2>
                <q-btn
                    ref="addVisitorButton"
                    color="positive"
                    icon="add"
                    label="Add visitor"
                    :disable="cannotAdd"
                    @click="openVisitor(null)"
                />
            </div>
            <ManagementTable
                :rows="visitors"
                :columns="visitorColumns"
                title-column="fullName"
                row-key="id"
                :loading="loading"
                :filter="filter"
                :no-data-label="
                    visitorsFailed || yearError
                        ? 'The visiting students could not be loaded.'
                        : 'No visitors for this year.'
                "
            >
                <template #cell-actions="{ row }">
                    <q-btn
                        flat
                        dense
                        round
                        icon="delete"
                        color="negative"
                        :aria-label="`Remove ${row.fullName}`"
                        @click="removeVisitor(row)"
                    />
                    <q-btn
                        flat
                        dense
                        round
                        icon="event"
                        color="primary"
                        :href="studentScheduleLink(row.mothraId)"
                        :aria-label="`Schedule for ${row.fullName} in Clinical Scheduler 1.0`"
                    />
                </template>
                <template #cell-fullName="{ row }">
                    <EditNameButton
                        :name="row.fullName"
                        @click="openVisitor(row)"
                    />
                </template>
            </ManagementTable>
        </section>

        <section aria-labelledby="external-heading">
            <div class="control-row q-mb-sm">
                <h2 id="external-heading">No TAF yet</h2>
                <q-btn
                    ref="addExternalButton"
                    color="positive"
                    icon="add"
                    label="Add external student"
                    :disable="cannotAdd"
                    @click="openExternal(null)"
                />
                <q-toggle
                    v-model="includePromoted"
                    label="Show promoted students"
                />
            </div>
            <ManagementTable
                :rows="shownExternals"
                :columns="externalColumns"
                title-column="name"
                row-key="externalStudentId"
                :loading="loading"
                :filter="filter"
                :no-data-label="
                    externalFailed || yearError
                        ? 'The external students could not be loaded.'
                        : 'No external students for this year.'
                "
            >
                <template #cell-schedule="{ row }">
                    <q-btn
                        flat
                        dense
                        round
                        icon="event"
                        color="primary"
                        :href="externalScheduleLink(row)"
                        :aria-label="`Schedule for ${row.firstName} ${row.lastName} in Clinical Scheduler 1.0`"
                    />
                </template>
                <template #cell-name="{ row }">
                    <!-- A promoted student is changed through their visitor row -->
                    <template v-if="row.mothraId">{{ row.lastName }}, {{ row.firstName }}</template>
                    <EditNameButton
                        v-else
                        :name="`${row.lastName}, ${row.firstName}`"
                        @click="openExternal(row)"
                    />
                </template>
                <template #cell-promote="{ row }">
                    <q-btn
                        v-if="!row.mothraId"
                        flat
                        dense
                        no-caps
                        color="primary"
                        label="Promote"
                        :aria-label="`Promote ${row.firstName} ${row.lastName}`"
                        @click="openPromote(row)"
                    />
                </template>
            </ManagementTable>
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
                    label="Person (name or email ID) *"
                    dense
                    options-dense
                    outlined
                    reactive-rules
                    :rules="[required, notYetVisitor]"
                    @filter="searchPeople"
                />
                <p v-else>Visitor: <strong>{{ editingVisitor.fullName }}</strong></p>
            </template>

            <template v-if="dialog === 'external'">
                <div class="row q-col-gutter-sm">
                    <q-input
                        v-model="externalForm.firstName"
                        label="First name *"
                        maxlength="100"
                        dense
                        outlined
                        class="col-12 col-sm-6"
                        :rules="[required]"
                    />
                    <q-input
                        v-model="externalForm.lastName"
                        label="Last name *"
                        maxlength="100"
                        dense
                        outlined
                        class="col-12 col-sm-6"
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
                    class="col-12 col-sm-6"
                    reactive-rules
                    :rules="startRules"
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
                    class="col-12 col-sm-6"
                    reactive-rules
                    :rules="endRules"
                />
            </div>

            <template v-if="dialog === 'promote' && promoting">
                <p>
                    {{ promoting.firstName }} {{ promoting.lastName }} becomes a visitor for {{ gradYear }}.
                    <template v-if="promoting.scheduledWeeks">
                        Their {{ promoting.scheduledWeeks }} scheduled
                        {{ inflect("week", promoting.scheduledWeeks) }} move with them.
                    </template>
                </p>
                <q-input
                    v-model="campusEmail"
                    type="email"
                    label="UC Davis email *"
                    dense
                    outlined
                    :rules="[required, ucDavisEmail]"
                />
            </template>

            <!-- Kept in the page while empty, so a screen reader hears a warning when it appears -->
            <div aria-live="polite">
                <StatusBanner
                    v-for="check in checks"
                    :key="check.message"
                    :type="check.type"
                >
                    {{ check.message }}
                </StatusBanner>
            </div>

            <template #actions>
                <template v-if="dialog === 'external' && editingExternal">
                    <q-btn
                        flat
                        dense
                        no-caps
                        color="negative"
                        label="Delete"
                        :disable="editingExternal.scheduledWeeks > 0 || saving"
                        :aria-describedby="editingExternal.scheduledWeeks > 0 ? 'external-scheduled' : undefined"
                        @click="deleteExternal(editingExternal)"
                    />
                    <span
                        v-if="editingExternal.scheduledWeeks > 0"
                        id="external-scheduled"
                        class="text-grey"
                    >
                        Has scheduled weeks.
                    </span>
                    <q-space />
                </template>
            </template>
        </ManagementDialog>
    </div>
</template>

<script setup lang="ts">
import { computed, nextTick, reactive, ref, useTemplateRef, watch } from "vue"
import type { QTableColumn } from "quasar"
import { inflect } from "inflection"
import StatusBanner from "@/components/StatusBanner.vue"
import YearErrorBanner from "../components/YearErrorBanner.vue"
import { showStatusNotification } from "@/composables/status-notification"
import { useConfirmDialog } from "@/composables/use-confirm-dialog"
import { usePersonSearch } from "@/composables/use-person-search"
import { useDateFunctions } from "@/composables/DateFunctions"
import EditNameButton from "../components/EditNameButton.vue"
import ManagementDialog from "../components/ManagementDialog.vue"
import ManagementTable from "../components/ManagementTable.vue"
import { useViperOneLink } from "../composables/use-viper-one-link"
import { useYearContext } from "../composables/use-year-context"
import { VisitingStudentService } from "../services/visiting-student-service"
import { YearSettingsService } from "../services/year-settings-service"
import { required } from "../utils/form-rules"
import { toWeekOptions } from "../utils/week-options"
import { UC_DAVIS_EMAIL, externalWarnings, promoteCheck, visitorWarnings } from "../utils/visiting-student-checks"
import type { ManagedWeek } from "../types/management-types"
import type { ExternalStudent, ExternalStudentSettings, PersonOption, Visitor } from "../types/visiting-types"

type Dialog = "visitor" | "external" | "promote"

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
        fullName: p.fullName,
        label: p.mailId ? `${p.fullName} (${p.mailId})` : p.fullName,
        value: p.mothraId,
    }))
})

const { formatDate } = useDateFunctions()
const weeksById = computed(() => new Map(weeks.value.map((w) => [w.weekId, w])))
const weekOptions = computed(() => toWeekOptions(weeks.value))
const weekLabels = computed(() => new Map(weekOptions.value.map((o) => [o.value, o.label])))
// "?" is a week that is not one of this grad year's
const weekLabel = (id: number) => weekLabels.value.get(id) ?? "?"
function dateRange({ startWeekId, endWeekId }: ExternalStudent) {
    const start = weeksById.value.get(startWeekId ?? 0)?.dateStart ?? ""
    const end = weeksById.value.get(endWeekId ?? 0)?.dateEnd ?? ""
    return [formatDate(start), formatDate(end)].filter(Boolean).join(" - ")
}

// Promoted students are always loaded, so the duplicate checks see them while they are hidden
const shownExternals = computed(() =>
    includePromoted.value ? externalStudents.value : externalStudents.value.filter((s) => !s.mothraId),
)
const search = ref<string | null>("")
const showSearch = computed(() => Math.max(visitors.value.length, shownExternals.value.length) > 15)
const filter = computed(() => (showSearch.value ? (search.value ?? "") : ""))

const allErrors = computed(() => [loadError.value, error.value].filter(Boolean).join(" ") || null)
// While a dialog is open it shows the errors itself
const pageError = computed(() => (dialog.value ? null : allErrors.value))
const isEdit = computed(
    () =>
        (dialog.value === "visitor" && editingVisitor.value !== null) ||
        (dialog.value === "external" && editingExternal.value !== null),
)
const submitLabel = computed(() => (dialog.value === "promote" ? "Promote" : "Save"))
// A visitor needs both weeks; an external student may have neither, but not just one
const weekRule = (other: number | null) => (v: number | null) =>
    v !== null || (dialog.value === "external" && other === null) || "Required"
const inOrder = (end: number | null) => {
    const startNum = weeksById.value.get(weekRange.startWeekId ?? 0)?.weekNum
    const endNum = weeksById.value.get(end ?? 0)?.weekNum
    return startNum === undefined || endNum === undefined || endNum >= startNum || "Before the start week"
}
const startRules = computed(() => [weekRule(weekRange.endWeekId)])
const endRules = computed(() => [weekRule(weekRange.startWeekId), inOrder])
const weekSuffix = computed(() => (dialog.value === "visitor" ? " *" : ""))
const notYetVisitor = (id: string | null) =>
    !visitors.value.some((v) => v.mothraId === id) || "Already a visitor this year"
const ucDavisEmail = (v: string) => UC_DAVIS_EMAIL.test(v.trim()) || "Use name@ucdavis.edu"

// Null until the typed campus email has been looked up
const emailOwner = ref<{ person: PersonOption | null } | null>(null)
watch(campusEmail, async (value) => {
    emailOwner.value = null
    const email = value.trim()
    if (!UC_DAVIS_EMAIL.test(email)) return
    const mailId = email.slice(0, email.indexOf("@")).toLowerCase()
    const response = await VisitingStudentService.searchPeople(mailId)
    if (!response.success || email !== campusEmail.value.trim()) return
    emailOwner.value = { person: response.result.find((p) => p.mailId?.toLowerCase() === mailId) ?? null }
})

const warning = (message: string) => ({ type: "warning" as const, message })
const checks = computed(() => {
    if (dialog.value === "external") {
        const others = externalStudents.value.filter(
            (s) => s.externalStudentId !== editingExternal.value?.externalStudentId,
        )
        const listed = { externals: others, visitors: visitors.value }
        return externalWarnings(externalForm, listed, editingExternal.value !== null).map(warning)
    }
    if (dialog.value === "visitor") {
        const picked = peopleOptions.value.find((p) => p.value === visitorForm.mothraId)
        return picked ? visitorWarnings(picked.fullName, externalStudents.value).map(warning) : []
    }
    return dialog.value === "promote" && promoting.value && emailOwner.value
        ? [promoteCheck(emailOwner.value.person, promoting.value)]
        : []
})
const dialogTitle = computed(() => {
    if (dialog.value === "visitor") return editingVisitor.value ? "Change visitor weeks" : "Add visitor"
    if (dialog.value === "external") return editingExternal.value ? "Edit external student" : "Add external student"
    return "Promote to UC Davis account"
})

// Student schedules are not in VIPER 2 yet, so the schedule buttons open them in VIPER 1
const viperOneLink = useViperOneLink(gradYear)
const scheduleLink = (query: string) => viperOneLink("schedule", query)
const studentScheduleLink = (mothraId: string) => scheduleLink(`page=student&mothraId=${encodeURIComponent(mothraId)}`)
// VIPER 1 does not open a promoted student's external record, so theirs is under their UC Davis account
function externalScheduleLink(student: ExternalStudent) {
    return student.mothraId
        ? studentScheduleLink(student.mothraId)
        : scheduleLink(`page=scheduleExternal&externalStudentId=${student.externalStudentId}`)
}

// VIPER 1's columns, in its order
const visitorColumns: QTableColumn<Visitor>[] = [
    { name: "actions", label: "Actions", field: "id", align: "left" },
    { name: "fullName", label: "Name", field: "fullName", align: "left", sortable: true },
    { name: "startWeek", label: "Start week", field: (v) => weekLabel(v.startWeekId), align: "left" },
    { name: "endWeek", label: "End week", field: (v) => weekLabel(v.endWeekId), align: "left" },
]
const externalColumns = computed<QTableColumn<ExternalStudent>[]>(() => [
    { name: "schedule", label: "Schedule", field: "externalStudentId", align: "left" },
    { name: "name", label: "Student", field: (s) => `${s.lastName}, ${s.firstName}`, align: "left", sortable: true },
    { name: "email", label: "Email", field: "email", align: "left" },
    { name: "dates", label: "Dates", field: dateRange, align: "left" },
    { name: "promote", label: "Actions", field: (s) => (s.mothraId ? "" : s.externalStudentId), align: "left" },
    ...(includePromoted.value
        ? [
              {
                  name: "campusEmail",
                  label: "UC Davis email",
                  field: (s: ExternalStudent) => (s.mailId ? `${s.mailId}@ucdavis.edu` : ""),
                  align: "left" as const,
              },
          ]
        : []),
])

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
        VisitingStudentService.getExternalStudents(year, true),
        sameYear ? Promise.resolve(ok(weeks.value)) : YearSettingsService.getWeeks(year),
    ])
    // A newer load has started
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
    campusEmail.value = UC_DAVIS_EMAIL.test(student.email) ? student.email : ""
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
    const opened = openCount
    const response = await VisitingStudentService.deleteExternalStudent(year, student.externalStudentId)
    if (!response.success) {
        const reason = response.errors.join(" ") || "The change could not be saved."
        error.value = opened === openCount ? reason : `${name} was not deleted: ${reason}`
        return
    }
    if (opened === openCount) {
        error.value = null
        dialog.value = null
    }
    showStatusNotification(`Deleted ${name}.`)
    await load()
    void refocusIfLost(addExternalButton.value)
}

watch(gradYear, load, { immediate: true })
// The dialog's weeks and wording are the page year's, so it cannot outlive a year change
watch(gradYear, () => {
    dialog.value = null
})
</script>

<style scoped>
/* Gap rather than gutter classes, whose negative margins shift the row off the table's edge */
.control-row {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.5rem 1rem;
}

.control-row h2 {
    margin: 0;
}

.year-select {
    min-width: 8rem;
}
</style>
