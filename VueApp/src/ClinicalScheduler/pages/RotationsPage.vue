<template>
    <div class="q-pa-md">
        <h1>Rotations</h1>

        <StatusBanner
            v-if="error && !editing"
            type="error"
        >
            {{ error }}
        </StatusBanner>
        <StatusBanner
            v-if="gradeModeError"
            type="error"
        >
            {{ gradeModeError }}
        </StatusBanner>
        <YearErrorBanner :error="yearError" />

        <div class="row items-center q-gutter-md q-mb-md">
            <q-btn
                ref="addButton"
                color="positive"
                icon="add"
                label="Add Rotation"
                @click="startEdit(null)"
            />
            <q-toggle
                v-model="showInactive"
                label="Show inactive rotations"
            />
            <q-input
                v-model="search"
                label="Search"
                dense
                outlined
                clearable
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

        <q-table
            :rows="visibleRotations"
            :columns="columns"
            row-key="rotId"
            :filter="search"
            :loading="loading"
            :pagination="{ rowsPerPage: 0 }"
            hide-pagination
            dense
            flat
            bordered
        >
            <template #body-cell-name="props">
                <q-td :props="props">
                    <q-btn
                        flat
                        no-caps
                        color="primary"
                        :label="props.row.name"
                        :aria-label="`Edit ${props.row.name}`"
                        @click="startEdit(props.row)"
                    />
                    <StatusBadge
                        v-if="!props.row.active"
                        color="grey"
                        label="Inactive"
                        class="q-ml-sm"
                    />
                </q-td>
            </template>
            <template #body-cell-gradeMode="props">
                <q-td :props="props">
                    <span
                        v-if="(gradeModes?.get(props.row.rotId)?.gradeModes.length ?? 0) > 1"
                        class="text-negative"
                    >
                        <q-icon
                            name="warning"
                            aria-hidden="true"
                        />
                        More than one rotation grade mode. Set it again on Weekly preferences.
                    </span>
                    <template v-else>{{ gradeModeText(props.row.rotId) }}</template>
                </q-td>
            </template>
            <template #body-cell-prefs="props">
                <q-td :props="props">
                    <router-link
                        :to="{ name: 'ManageWeeklyPrefs', query: { ...route.query, rotation: props.row.rotId } }"
                        :aria-label="`Weekly preferences for ${props.row.name}`"
                    >
                        Weekly preferences
                    </router-link>
                </q-td>
            </template>
        </q-table>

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
                label="Abbreviation *"
                maxlength="10"
                dense
                outlined
                :rules="[required]"
            />
            <div class="row q-col-gutter-sm">
                <q-input
                    v-model="form.subjectCode"
                    label="Subject Code"
                    maxlength="3"
                    dense
                    outlined
                    class="col-6"
                />
                <q-input
                    v-model="form.courseNumber"
                    label="Course Number"
                    maxlength="4"
                    dense
                    outlined
                    class="col-6"
                />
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
import StatusBanner from "@/components/StatusBanner.vue"
import { showStatusNotification } from "@/composables/status-notification"
import ManagementDialog from "../components/ManagementDialog.vue"
import YearErrorBanner from "../components/YearErrorBanner.vue"
import { useYearContext } from "../composables/use-year-context"
import { gradeModeName } from "../constants/rotation-constants"
import { ManagementService } from "../services/management-service"
import { required } from "../utils/form-rules"
import type { ManagedRotation, ManagedService, RotationGradeModes, RotationSettings } from "../types/management-types"

const columns: QTableColumn<ManagedRotation>[] = [
    { name: "name", label: "Rotation", field: "name", align: "left", sortable: true },
    { name: "abbreviation", label: "Abbreviation", field: "abbreviation", align: "left", sortable: true },
    { name: "serviceName", label: "Service", field: "serviceName", align: "left", sortable: true },
    {
        name: "course",
        label: "Course",
        field: (r) => [r.subjectCode, r.courseNumber].filter(Boolean).join(" "),
        align: "left",
    },
    {
        name: "assignable",
        label: "Assignable",
        field: "assignable",
        format: (v: boolean) => (v ? "Yes" : ""),
        align: "left",
    },
    { name: "gradeMode", label: "Grade Mode", field: "rotId", align: "left" },
    { name: "prefs", label: "Weekly Preferences", field: "rotId" },
]

const route = useRoute()
const { gradYear, availableGradYears, setGradYear, error: yearError } = useYearContext()

const rotations = ref<ManagedRotation[]>([])
const services = ref<ManagedService[]>([])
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

// As ColdFusion lists it: an unset rotation grades Letter Only, and blocks that differ are flagged
function gradeModeText(rotId: number) {
    if (!gradeModes.value) return ""
    const summary = gradeModes.value.get(rotId)
    const mode = summary?.gradeModes[0]
    if (!mode) return "Letter Only (default, not set)"
    const name = gradeModeName(mode)
    return summary.hasOtherWeekModes ? `${name}, some blocks differ` : name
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
watch(gradYear, loadGradeModes, { immediate: true })
</script>

<style scoped>
.year-select {
    width: 10rem;
}
</style>
