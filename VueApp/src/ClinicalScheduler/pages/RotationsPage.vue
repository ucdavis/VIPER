<template>
    <div class="q-pa-md">
        <h1>Rotations</h1>

        <MessageBanner
            type="error"
            :messages="editing ? null : error"
        />
        <MessageBanner
            type="error"
            :messages="gradeModeError"
        />
        <YearErrorBanner :error="yearError" />

        <div class="row items-center controls q-mb-md">
            <q-btn
                ref="addButton"
                color="positive"
                icon="add"
                label="Add Rotation"
                @click="startEdit(null)"
            />
            <q-input
                v-model="search"
                label="Search"
                type="search"
                dense
                outlined
                clearable
            />
            <q-toggle
                v-model="showInactive"
                label="Show inactive"
            />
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
        </div>

        <ManagementTable
            :rows="visibleRotations"
            :columns="columns"
            row-key="rotId"
            :filter="search"
            :loading="loading"
        >
            <template #cell-name="{ row }">
                <EditNameButton
                    :name="row.name"
                    @click="startEdit(row)"
                />
                <StatusBadge
                    v-if="!row.active"
                    color="grey"
                    label="Inactive"
                    class="q-ml-sm"
                />
            </template>
            <template #cell-gradeMode="{ row }">
                <router-link
                    v-if="gradeModes"
                    :to="prefsLink(row.rotId)"
                    :aria-label="`Grade mode for ${row.name}: ${gradeModeText(row.rotId)}`"
                    class="row-link"
                >
                    <span
                        v-if="(gradeModes.get(row.rotId)?.gradeModes.length ?? 0) > 1"
                        class="text-negative"
                    >
                        <q-icon
                            name="warning"
                            aria-hidden="true"
                        />
                        More than one mode. Set it again.
                    </span>
                    <template v-else>{{ gradeModeText(row.rotId) }}</template>
                </router-link>
            </template>
            <template #cell-actions="{ row }">
                <div
                    class="row row-links"
                    :class="{ 'no-wrap': !$q.screen.lt.md }"
                >
                    <router-link
                        :to="prefsLink(row.rotId)"
                        :aria-label="`Weekly prefs for ${row.name}`"
                        class="row-link"
                    >
                        Weekly Prefs
                    </router-link>
                    <a
                        v-if="gradYear !== null"
                        :href="preScheduleLink(row.rotId)"
                        :aria-label="`Pre-Schedule for ${row.name} in Clinical Scheduler 1.0`"
                        class="row-link"
                    >
                        Pre-Schedule
                    </a>
                </div>
            </template>
        </ManagementTable>
        <div
            v-if="anyWeeksDiffer"
            class="text-caption q-mt-xs"
        >
            * Some weeks differ
        </div>

        <ManagementDialog
            v-if="form"
            v-model="editing"
            :title="editingRotation?.name ?? 'New Rotation'"
            :form="form"
            :is-edit="editingId !== null"
            :saving="saving"
            :error="error"
            :return-focus="addButton"
            @submit="save"
            @hide="error = null"
        >
            <MessageBanner
                type="warning"
                :messages="warnings"
            />
            <q-input
                v-model="form.name"
                label="Name *"
                maxlength="50"
                dense
                outlined
                :rules="[required]"
            />
            <q-input
                v-model="form.abbreviation"
                label="VOLES abbreviation *"
                maxlength="10"
                dense
                outlined
                :rules="[required]"
            />
            <div class="row q-col-gutter-sm">
                <q-input
                    v-model="form.subjectCode"
                    label="Subject code"
                    maxlength="3"
                    dense
                    outlined
                    class="col-6"
                />
                <q-input
                    v-model="form.courseNumber"
                    label="Course number"
                    maxlength="4"
                    inputmode="numeric"
                    dense
                    outlined
                    class="col-6"
                    :rules="[digitsOnly]"
                />
            </div>
            <div
                v-if="courseTitle"
                class="text-caption"
            >
                {{ courseTitle }}
            </div>
            <q-select
                v-model="form.serviceId"
                :options="serviceOptions"
                emit-value
                map-options
                label="Service *"
                dense
                options-dense
                outlined
                class="q-mt-md"
                :rules="[(v: number) => v > 0 || 'Required']"
            />
            <q-checkbox
                v-model="form.assignable"
                label="Assignable"
            />
            <q-checkbox
                v-model="form.active"
                label="Active"
            />
        </ManagementDialog>
    </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, useTemplateRef, watch } from "vue"
import { useRoute } from "vue-router"
import type { QTableColumn } from "quasar"
import StatusBadge from "@/components/StatusBadge.vue"
import { showStatusNotification } from "@/composables/status-notification"
import EditNameButton from "../components/EditNameButton.vue"
import ManagementTable from "../components/ManagementTable.vue"
import MessageBanner from "../components/MessageBanner.vue"
import ManagementDialog from "../components/ManagementDialog.vue"
import YearErrorBanner from "../components/YearErrorBanner.vue"
import { useViperOneLink } from "../composables/use-viper-one-link"
import { useYearContext } from "../composables/use-year-context"
import { gradeModeName } from "../constants/rotation-constants"
import { ManagementService } from "../services/management-service"
import { required } from "../utils/form-rules"
import type {
    ManagedRotation,
    ServiceSummary,
    RotationCourse,
    RotationGradeModes,
    RotationSettings,
} from "../types/management-types"

// ColdFusion's columns, in its order
const columns: QTableColumn<ManagedRotation>[] = [
    { name: "name", label: "Rotation", field: "name", align: "left", sortable: true },
    { name: "abbreviation", label: "VOLES", field: "abbreviation", align: "left", sortable: true },
    {
        name: "course",
        label: "Course",
        field: (r) => r.courseNumber ?? "",
        align: "left",
        sortable: true,
        headerClasses: "text-no-wrap",
    },
    { name: "serviceName", label: "Service", field: "serviceName", align: "left", sortable: true },
    { name: "assignable", label: "Assignable by Brain", field: "assignable", align: "left" },
    // The slots draw these; the id keeps them on the phone cards
    { name: "gradeMode", label: "Grade mode", field: "rotId", align: "left" },
    { name: "actions", label: "Actions", field: "rotId", align: "left", classes: "text-no-wrap" },
]

const route = useRoute()
const { gradYear, availableGradYears, setGradYear, error: yearError } = useYearContext()

const rotations = ref<ManagedRotation[]>([])
const services = ref<ServiceSummary[]>([])
const showInactive = ref(false)
const search = ref("")
const loading = ref(false)
const error = ref<string | null>(null)
// Its own message, so the rotations load finishing later cannot clear it
const gradeModeError = ref<string | null>(null)
const editing = ref(false)
const editingId = ref<number | null>(null)
const form = ref<RotationSettings | null>(null)
const saving = ref(false)
// Null until the selected year's modes load, so another year's modes or a failure never show as set
const gradeModes = ref<Map<number, RotationGradeModes> | null>(null)
// Null until Banner's courses load, so a failed load never warns
const courses = ref<Map<string, string> | null>(null)

const addButton = useTemplateRef<{ $el: HTMLElement }>("addButton")
// The saved rotation, so the dialog title does not follow the name as it is typed
const editingRotation = computed(() => rotations.value.find((r) => r.rotId === editingId.value) ?? null)

const visibleRotations = computed(() => rotations.value.filter((r) => showInactive.value || r.active))
// Active services, plus the rotation's own service if it is inactive, which the rotation may keep
const serviceOptions = computed(() => {
    const ownServiceId = editingRotation.value?.serviceId
    return services.value
        .filter((s) => s.active || s.serviceId === ownServiceId)
        .map((s) => ({ label: s.active ? s.serviceName : `${s.serviceName} (inactive)`, value: s.serviceId }))
})

const courseKey = (subject: string | null, number: string | null) =>
    `${subject?.trim().toUpperCase() ?? ""} ${number?.trim() ?? ""}`.trim()

const courseTitle = computed(() => courses.value?.get(courseKey(form.value!.subjectCode, form.value!.courseNumber)))

const digitsOnly = (v: string | null) => /^\s*\d*\s*$/.test(v ?? "") || "Digits only"

// Unusual but allowed, so these warn and never block the save
const warnings = computed(() => (form.value ? [...activeWarnings(form.value), ...courseWarnings(form.value)] : []))

/** What an active rotation should not share with others */
function activeWarnings(edited: RotationSettings) {
    if (!edited.active) return []
    const found: string[] = []
    const others = rotations.value.filter((r) => r.active && r.rotId !== editingId.value)
    const same = (a: string, b: string) => a.trim() !== "" && a.trim().toLowerCase() === b.trim().toLowerCase()
    const named = others.find((r) => same(edited.name, r.name))
    if (named) found.push(`Another active rotation is already named ${named.name}.`)
    const abbreviated = others.find((r) => same(edited.abbreviation, r.abbreviation))
    if (abbreviated) found.push(`${abbreviated.name} already uses the VOLES abbreviation ${abbreviated.abbreviation}.`)
    const service = services.value.find((s) => s.serviceId === edited.serviceId)
    if (service && !service.active) found.push(`The service ${service.serviceName} is inactive.`)
    return found
}

function courseWarnings(edited: RotationSettings) {
    // No course number is normal (Vacation, Didactic Instruction)
    const number = edited.courseNumber?.trim()
    if (!number || !courses.value || courseTitle.value) return []
    return [`Course ${courseKey(edited.subjectCode, number)} is not in Banner. Check the subject code and number.`]
}

const anyWeeksDiffer = computed(() =>
    visibleRotations.value.some((r) => gradeModes.value?.get(r.rotId)?.hasOtherWeekModes),
)

const prefsLink = (rotId: number) => ({ name: "ManageWeeklyPrefs", query: { ...route.query, rotation: rotId } })

// Pre-Schedule is not in VIPER 2 yet
const viperOneLink = useViperOneLink(gradYear)
const preScheduleLink = (rotId: number) => viperOneLink("manage", `page=preSchedule&rotID=${rotId}`)

async function loadCourses() {
    const response = await ManagementService.getRotationCourses()
    // An empty list means Banner has nothing to compare against
    if (response.success && response.result.length > 0) {
        courses.value = new Map(
            response.result.map((c: RotationCourse) => [courseKey(c.subjectCode, c.courseNumber), c.title]),
        )
    }
}

async function load() {
    loading.value = true
    const [rotationResponse, serviceResponse] = await Promise.all([
        ManagementService.getRotations(),
        ManagementService.getServices(),
    ])
    loading.value = false
    rotations.value = rotationResponse.success ? rotationResponse.result : []
    services.value = serviceResponse.success ? serviceResponse.result : []
    const errors = [...rotationResponse.errors, ...serviceResponse.errors]
    error.value = errors.length ? errors.join(" ") : null
}

// As ColdFusion lists it: an unset rotation grades Letter Only, and a * marks weeks that differ
function gradeModeText(rotId: number) {
    const summary = gradeModes.value?.get(rotId)
    const mode = summary?.gradeModes[0]
    if (!mode) return "Letter Only (default, not set)"
    if (summary.gradeModes.length > 1) return "More than one mode. Set it again."
    const name = gradeModeName(mode)
    return summary.hasOtherWeekModes ? `${name} *` : name
}

async function loadGradeModes(year: number | null) {
    gradeModes.value = null
    gradeModeError.value = null
    if (year === null) return
    const response = await ManagementService.getGradeModes(year)
    if (year !== gradYear.value) return
    if (response.success) gradeModes.value = new Map(response.result.map((g) => [g.rotId, g]))
    else gradeModeError.value = response.errors.join(" ") || "The grade modes could not be loaded."
}

function startEdit(rotation: ManagedRotation | null) {
    editingId.value = rotation?.rotId ?? null
    form.value = rotation
        ? {
              name: rotation.name,
              abbreviation: rotation.abbreviation,
              subjectCode: rotation.subjectCode,
              courseNumber: rotation.courseNumber,
              serviceId: rotation.serviceId,
              assignable: rotation.assignable,
              active: rotation.active,
          }
        : {
              name: "",
              abbreviation: "",
              subjectCode: null,
              courseNumber: null,
              serviceId: 0,
              assignable: true,
              active: true,
          }
    error.value = null
    editing.value = true
}

async function save() {
    if (!form.value) return
    saving.value = true
    const response = await ManagementService.saveRotation(editingId.value, form.value)
    saving.value = false
    if (!response.success) {
        error.value = response.errors.join(" ") || "The rotation could not be saved."
        return
    }
    const saved = response.result
    const index = rotations.value.findIndex((r) => r.rotId === saved.rotId)
    if (index === -1) rotations.value.push(saved)
    else rotations.value[index] = saved
    editing.value = false
    showStatusNotification(`Saved ${saved.name}.`)
}

onMounted(load)
onMounted(loadCourses)
watch(gradYear, loadGradeModes, { immediate: true })
</script>

<style scoped>
/* gap, not q-gutter: its negative margins push the row out of line with the table */
.controls {
    gap: 1rem;
}

.year-select {
    width: 10rem;
}

.row-links {
    column-gap: 1rem;
}

/* Tall enough to tap; flex keeps a card label level with the first line of a long link */
.row-link {
    display: inline-flex;
    min-height: 1.5rem;
    padding: 0.125rem 0;
}
</style>
