<template>
    <section aria-labelledby="didactics-heading">
        <div class="row items-center section-header q-mb-sm">
            <h2 id="didactics-heading">Didactics for {{ gradYear }}</h2>
            <q-btn
                ref="addButton"
                dense
                no-caps
                padding="xs sm"
                color="positive"
                icon="add"
                label="Add Didactic"
                :disable="loading"
                @click="startEdit(null)"
            />
        </div>
        <StatusBanner
            v-if="allErrors && !editing"
            type="error"
        >
            {{ allErrors }}
        </StatusBanner>
        <StatusBanner
            v-if="courseWarnings.length"
            type="warning"
        >
            <div
                v-for="warning in courseWarnings"
                :key="warning.id"
            >
                {{ warning.text }}
            </div>
        </StatusBanner>
        <ManagementTable
            :rows="didactics"
            :columns="columns"
            row-key="didacticId"
            :loading="loading"
            :no-data-label="listFailed ? 'The didactics could not be loaded.' : 'This grad year has no didactics.'"
        >
            <template #cell-name="{ row }">
                <EditNameButton
                    :name="row.name"
                    @click="startEdit(row)"
                />
            </template>
        </ManagementTable>

        <ManagementDialog
            v-model="editing"
            :title="editingDidactic?.name ?? 'New Didactic'"
            :form="form"
            :is-edit="editingDidactic !== null"
            :saving="saving"
            :error="allErrors"
            :return-focus="addButton"
            @submit="save"
        >
            <StatusBanner
                v-if="formCheck"
                :type="formCheck.matches ? 'success' : 'warning'"
            >
                {{ formCheck.text }}
            </StatusBanner>
            <div class="compact-form row q-col-gutter-sm">
                <q-select
                    v-model="bannerCourse"
                    :options="filteredCourses"
                    use-input
                    input-debounce="0"
                    label="Fill in from a Banner course"
                    dense
                    options-dense
                    outlined
                    class="col-12"
                    @filter="filterCourses"
                    @update:model-value="fillFromCourse"
                >
                    <template #no-option>
                        <q-item>
                            <q-item-section>No VET course in this grad year's terms matches.</q-item-section>
                        </q-item>
                    </template>
                </q-select>
                <q-input
                    v-model="form.name"
                    label="Name *"
                    maxlength="100"
                    dense
                    outlined
                    class="col-12"
                    :rules="[required]"
                />
                <q-select
                    v-model="form.didacticType"
                    :options="TYPE_OPTIONS"
                    emit-value
                    map-options
                    label="Type *"
                    dense
                    options-dense
                    outlined
                    class="col-12 col-sm-6"
                    :rules="[required]"
                />
                <q-input
                    v-model="form.courseNum"
                    label="Course Number *"
                    maxlength="4"
                    dense
                    outlined
                    class="col-6 col-sm-3"
                    :rules="[required]"
                />
                <q-input
                    v-model.number="form.numWeeks"
                    type="number"
                    label="Weeks *"
                    dense
                    outlined
                    class="col-6 col-sm-3"
                    :rules="[required, (v: number) => (v >= 0 && v <= 99) || 'Enter 0 to 99']"
                />
                <q-select
                    v-model="form.startWeekId"
                    :options="weekOptions"
                    emit-value
                    map-options
                    label="Start Week *"
                    dense
                    options-dense
                    outlined
                    class="col-12 col-sm-6"
                    :rules="[required]"
                />
                <q-select
                    v-model="form.endWeekId"
                    :options="weekOptions"
                    emit-value
                    map-options
                    label="End Week *"
                    dense
                    options-dense
                    outlined
                    class="col-12 col-sm-6"
                    reactive-rules
                    :rules="[required, endsAfterStart]"
                />
                <q-select
                    v-model="form.requires"
                    :options="emphasisTypes"
                    clearable
                    label="Requires Type"
                    dense
                    options-dense
                    outlined
                    class="col-12 col-sm-6"
                />
                <q-select
                    v-model="form.requiresPrimaryEmphasis"
                    :options="primaryEmphases"
                    option-label="name"
                    option-value="abbreviation"
                    emit-value
                    map-options
                    clearable
                    label="Requires Emphasis"
                    dense
                    options-dense
                    outlined
                    class="col-12 col-sm-6"
                />
                <q-select
                    v-model="form.forcesClinicalEmphasisId"
                    :options="clinicalEmphases"
                    option-label="name"
                    option-value="clinicalEmphasisId"
                    emit-value
                    map-options
                    clearable
                    label="Forces Clinical Emphasis"
                    dense
                    options-dense
                    outlined
                    class="col-12"
                />
            </div>
            <template #actions>
                <q-btn
                    v-if="editingDidactic"
                    flat
                    color="negative"
                    label="Delete"
                    :disable="editingDidactic.studentCount > 0 || saving"
                    :aria-describedby="editingDidactic.studentCount > 0 ? 'didactic-in-use' : undefined"
                    @click="remove"
                />
                <span
                    v-if="editingDidactic?.studentCount"
                    id="didactic-in-use"
                    class="text-grey"
                >
                    Chosen by {{ editingDidactic.studentCount }} {{ inflect("student", editingDidactic.studentCount) }}.
                </span>
                <q-space />
            </template>
        </ManagementDialog>
    </section>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, useTemplateRef } from "vue"
import type { QTableColumn } from "quasar"
import { inflect } from "inflection"
import "@/styles/compact-form.css"
import StatusBanner from "@/components/StatusBanner.vue"
import { showStatusNotification } from "@/composables/status-notification"
import { useConfirmDialog } from "@/composables/use-confirm-dialog"
import EditNameButton from "./EditNameButton.vue"
import ManagementTable from "./ManagementTable.vue"
import ManagementDialog from "./ManagementDialog.vue"
import { DidacticService } from "../services/didactic-service"
import { ManagementService } from "../services/management-service"
import { YearSettingsService } from "../services/year-settings-service"
import { required } from "../utils/form-rules"
import { toWeekOptions } from "../utils/week-options"
import type {
    ClinicalEmphasis,
    Didactic,
    DidacticCourse,
    DidacticSettings,
    ManagedWeek,
    PrimaryEmphasis,
} from "../types/management-types"

const TYPE_OPTIONS = [
    { label: "Block", value: "B" },
    { label: "Secondary Emphasis", value: "SE" },
]
const EMPTY: DidacticSettings = {
    name: "",
    courseNum: null,
    didacticType: "B",
    numWeeks: null,
    startWeekId: null,
    endWeekId: null,
    requires: null,
    requiresPrimaryEmphasis: null,
    forcesClinicalEmphasisId: null,
}

/** The page keys this component by grad year, so a new year starts it over */
const props = defineProps<{ gradYear: number }>()
const { confirmAction } = useConfirmDialog()

const didactics = ref<Didactic[]>([])
const weeks = ref<ManagedWeek[]>([])
const primaryEmphases = ref<PrimaryEmphasis[]>([])
const clinicalEmphases = ref<ClinicalEmphasis[]>([])
const courses = ref<DidacticCourse[]>([])
const loading = ref(true)
const saving = ref(false)
const error = ref<string | null>(null)
// Kept apart from error, which opening the editor clears
const listFailed = ref(false)
// Kept apart, so opening the editor does not hide why its choices are missing
const lookupError = ref<string | null>(null)
const allErrors = computed(() => [lookupError.value, error.value].filter(Boolean).join(" ") || null)
const editing = ref(false)
const editingDidactic = ref<Didactic | null>(null)
const form = ref<DidacticSettings>({ ...EMPTY })
const addButton = useTemplateRef<{ $el: HTMLElement }>("addButton")

const weekOptions = computed(() => toWeekOptions(weeks.value))
const emphasisTypes = computed(() => [...new Set(primaryEmphases.value.map((e) => e.emphasisType).filter(Boolean))])
const typeNames = new Map(TYPE_OPTIONS.map((o) => [o.value, o.label]))
const weekNums = computed(() => new Map(weeks.value.map((w) => [w.weekId, w.weekNum])))
const primaryNames = computed(() => new Map(primaryEmphases.value.map((e) => [e.abbreviation, e.name])))
const clinicalNames = computed(() => new Map(clinicalEmphases.value.map((e) => [e.clinicalEmphasisId, e.name])))
const weekLabels = computed(() => new Map(weekOptions.value.map((o) => [o.value, o.label])))
const weekLabel = (id: number | null) => weekLabels.value.get(id ?? 0) ?? "?"
// By week number, as the server checks it: a missing week is left to the required rule
const endsAfterStart = (end: number | null) =>
    (weekNums.value.get(end ?? 0) ?? Infinity) >= (weekNums.value.get(form.value.startWeekId ?? 0) ?? 0) ||
    "Before the start week"

type CourseOption = { label: string; value: string; title: string }
const courseOptions = computed((): CourseOption[] =>
    [...new Map(courses.value.map((c) => [c.courseNum, c])).values()].map((c) => ({
        label: `VET ${c.courseNum} ${c.title}`,
        value: c.courseNum,
        title: c.title,
    })),
)
const filteredCourses = ref<CourseOption[]>([])
const bannerCourse = ref<CourseOption | null>(null)

function filterCourses(text: string, update: (fn: () => void) => void) {
    update(() => {
        const needle = text.toLowerCase()
        filteredCourses.value = courseOptions.value.filter((o) => o.label.toLowerCase().includes(needle))
    })
}

// Names are often worded differently from Banner's titles, so one already entered stays
function fillFromCourse(course: CourseOption) {
    form.value.courseNum = course.value
    form.value.name = form.value.name.trim() || course.title
}

const weekTerms = computed(() => new Map(weeks.value.map((w) => [w.weekId, w.termCode])))
const bannerTerms = computed(() => new Set(courses.value.map((c) => c.termCode)))
const offerings = computed(() => new Set(courses.value.map((c) => `${c.termCode} ${c.courseNum}`)))

/** Null when there is nothing to compare: no course or start week, or a term without courses yet */
function checkCourse({ courseNum, startWeekId }: DidacticSettings): { matches: boolean; text: string } | null {
    const term = weekTerms.value.get(startWeekId ?? 0)
    const course = courseNum?.trim().toUpperCase()
    if (!course || !term || !bannerTerms.value.has(term)) return null
    const matches = offerings.value.has(`${term} ${course}`)
    return {
        matches,
        text: `VET ${course} is ${matches ? "" : "not "}in Banner for ${term}, the term of its start week.`,
    }
}
const formCheck = computed(() => checkCourse(form.value))
const courseWarnings = computed(() =>
    didactics.value.flatMap((d) => {
        const result = checkCourse(d)
        return result && !result.matches ? [{ id: d.didacticId, text: `${d.name}: ${result.text}` }] : []
    }),
)

const columns: QTableColumn<Didactic>[] = [
    { name: "name", label: "Didactic", field: "name", align: "left" },
    { name: "courseNum", label: "Course", field: "courseNum", align: "left" },
    {
        name: "type",
        label: "Type",
        field: (d) => typeNames.get(d.didacticType ?? "") ?? d.didacticType,
        align: "left",
    },
    { name: "numWeeks", label: "Weeks", field: "numWeeks", align: "left" },
    { name: "startWeek", label: "Start Week", field: (d) => weekLabel(d.startWeekId), align: "left" },
    { name: "endWeek", label: "End Week", field: (d) => weekLabel(d.endWeekId), align: "left" },
    { name: "requires", label: "Requires Type", field: "requires", align: "left" },
    {
        name: "requiresPrimaryEmphasis",
        label: "Requires Emphasis",
        field: (d) => primaryNames.value.get(d.requiresPrimaryEmphasis ?? "") ?? d.requiresPrimaryEmphasis,
        align: "left",
    },
    {
        name: "forcesClinicalEmphasisId",
        label: "Forces Clinical",
        field: (d) => clinicalNames.value.get(d.forcesClinicalEmphasisId ?? 0) ?? d.forcesClinicalEmphasisId,
        align: "left",
    },
]

async function loadAll() {
    const [didacticResponse, weekResponse, primaryResponse, clinicalResponse, courseResponse] = await Promise.all([
        DidacticService.getDidactics(props.gradYear),
        YearSettingsService.getWeeks(props.gradYear),
        DidacticService.getPrimaryEmphases(),
        ManagementService.getEmphases(),
        DidacticService.getCourses(props.gradYear),
    ])
    listFailed.value = !didacticResponse.success
    didactics.value = didacticResponse.success ? didacticResponse.result : []
    weeks.value = weekResponse.success ? weekResponse.result : []
    primaryEmphases.value = primaryResponse.success ? primaryResponse.result : []
    clinicalEmphases.value = clinicalResponse.success ? clinicalResponse.result : []
    courses.value = courseResponse.success ? courseResponse.result : []
    error.value = didacticResponse.errors.join(" ") || null
    lookupError.value =
        [weekResponse, primaryResponse, clinicalResponse, courseResponse].flatMap((r) => r.errors).join(" ") || null
    loading.value = false
}

function startEdit(didactic: Didactic | null) {
    editingDidactic.value = didactic
    bannerCourse.value = null
    if (didactic) {
        const { didacticId: _id, studentCount: _count, ...settings } = didactic
        form.value = settings
    } else {
        form.value = { ...EMPTY }
    }
    error.value = null
    editing.value = true
}

// The dialog stays busy until the list is reloaded, so it cannot reopen on the old values
async function finish(message: string, changed: Didactic[]) {
    showStatusNotification(message)
    const response = await DidacticService.getDidactics(props.gradYear)
    // The change is already stored, so a failed reload still shows it
    didactics.value = response.success ? response.result : changed
    if (response.success) listFailed.value = false
    error.value = response.errors.join(" ") || null
    saving.value = false
    editing.value = false
}

async function save() {
    saving.value = true
    const id = editingDidactic.value?.didacticId ?? null
    const response = await DidacticService.saveDidactic(props.gradYear, id, form.value)
    if (!response.success) {
        saving.value = false
        error.value = response.errors.join(" ") || "The didactic could not be saved."
        return
    }
    const saved = response.result
    await finish(
        `Saved ${saved.name}.`,
        id === null ? [...didactics.value, saved] : didactics.value.map((d) => (d.didacticId === id ? saved : d)),
    )
}

async function remove() {
    const didactic = editingDidactic.value
    if (!didactic) return
    const confirmed = await confirmAction({
        title: `Delete ${didactic.name}?`,
        message: `It is removed from ${props.gradYear} only. This cannot be undone.`,
        okLabel: "Delete",
        okColor: "negative",
    })
    if (!confirmed) return
    saving.value = true
    const response = await DidacticService.deleteDidactic(props.gradYear, didactic.didacticId)
    if (!response.success) {
        saving.value = false
        error.value = response.errors.join(" ") || "The didactic could not be deleted."
        return
    }
    await finish(
        `Deleted ${didactic.name}.`,
        didactics.value.filter((d) => d.didacticId !== didactic.didacticId),
    )
}

onMounted(loadAll)
</script>

<style scoped>
/* The global heading margins override Quasar's gutter classes */
.section-header {
    gap: 1rem;
}

.section-header h2 {
    margin: 0;
}
</style>
