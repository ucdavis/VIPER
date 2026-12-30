<template>
    <div class="q-pa-md">
        <h1>Services</h1>

        <StatusBanner
            v-if="pageError"
            type="error"
        >
            {{ pageError }}
        </StatusBanner>

        <div class="row items-center q-gutter-md q-mb-md">
            <q-btn
                ref="addButton"
                color="positive"
                icon="add"
                label="Add Service"
                :disable="loading"
                @click="startEdit(null)"
            />
            <q-toggle
                v-model="showInactive"
                label="Show inactive services"
            />
        </div>

        <q-table
            :rows="visibleServices"
            :columns="columns"
            row-key="serviceId"
            :loading="loading"
            :pagination="{ rowsPerPage: 0 }"
            hide-pagination
            dense
            flat
            bordered
        >
            <template #body-cell-serviceName="props">
                <q-td :props="props">
                    <q-btn
                        flat
                        no-caps
                        color="primary"
                        :label="props.row.serviceName"
                        :aria-label="`Edit ${props.row.serviceName}`"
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
        </q-table>

        <ManagementDialog
            v-if="form"
            v-model="editing"
            :title="dialogTitle"
            :form="{ form, applyLimits, chiefEmail }"
            :is-edit="editingService !== null"
            :saving="dialogBusy"
            :error="error"
            :return-focus="addButton"
            @submit="save"
            @hide="error = null"
        >
            <div class="row q-col-gutter-sm">
                <q-input
                    v-model="form.serviceName"
                    label="Name *"
                    maxlength="50"
                    dense
                    outlined
                    class="col-12 col-sm-6"
                    :rules="[required]"
                />
                <q-input
                    v-model="form.shortName"
                    label="Short Name *"
                    maxlength="50"
                    dense
                    outlined
                    class="col-12 col-sm-6"
                    :rules="[required]"
                />
                <q-input
                    v-for="field in NUMBER_FIELDS"
                    :key="field.key"
                    v-model.number="form[field.key]"
                    type="number"
                    :label="field.label"
                    dense
                    outlined
                    class="col-6 col-sm-3"
                />
                <q-input
                    v-model="form.cereCode"
                    label="CERE Code"
                    maxlength="25"
                    dense
                    outlined
                    class="col-12 col-sm-4"
                />
                <q-input
                    v-model="form.vmacsService"
                    label="VMACS Service"
                    maxlength="50"
                    dense
                    outlined
                    class="col-12 col-sm-4"
                />
                <q-input
                    v-model.number="form.canvasCourseId"
                    type="number"
                    label="Canvas Course ID"
                    dense
                    outlined
                    class="col-12 col-sm-4"
                />
                <q-input
                    v-model="form.scheduleEditPermission"
                    label="Schedule Edit Permission"
                    hint="RAPS permission that may edit this service's schedule"
                    maxlength="100"
                    dense
                    outlined
                    class="col-12"
                />
                <q-input
                    v-model="form.description"
                    type="textarea"
                    autogrow
                    label="Description"
                    dense
                    outlined
                    class="col-12"
                />
                <q-input
                    v-model="form.equipment"
                    type="textarea"
                    autogrow
                    label="Equipment"
                    dense
                    outlined
                    class="col-12"
                />
            </div>
            <div class="row q-mt-sm">
                <q-checkbox
                    v-for="flag in FLAGS"
                    :key="flag.key"
                    v-model="form[flag.key]"
                    :label="flag.label"
                    class="col-12 col-sm-6"
                />
            </div>
            <q-checkbox
                v-if="canApplyLimits"
                v-model="applyLimits"
                :label="`Also set min and max students on every ${gradYear} week of this service's active rotations`"
            />
            <StatusBanner
                v-if="sharedWarning"
                type="warning"
            >
                {{ sharedWarning }}
            </StatusBanner>

            <ServiceChiefsEditor
                v-if="editingService"
                ref="chiefsEditor"
                v-model:email="chiefEmail"
                :chiefs="editingService.chiefs"
                @add="addChief"
                @remove="removeChief"
            />
            <template #actions>
                <q-btn
                    v-if="editingService"
                    flat
                    color="negative"
                    label="Delete"
                    :disable="saving"
                    @click="remove"
                />
                <q-space />
            </template>
        </ManagementDialog>
    </div>
</template>

<script setup lang="ts">
import { computed, nextTick, onMounted, ref, useTemplateRef, watch } from "vue"
import type { QTableColumn } from "quasar"
import StatusBadge from "@/components/StatusBadge.vue"
import StatusBanner from "@/components/StatusBanner.vue"
import { showStatusNotification } from "@/composables/status-notification"
import { useConfirmDialog } from "@/composables/use-confirm-dialog"
import ServiceChiefsEditor from "../components/ServiceChiefsEditor.vue"
import ManagementDialog from "../components/ManagementDialog.vue"
import { useYearContext } from "../composables/use-year-context"
import { ManagementService } from "../services/management-service"
import { YearSettingsService } from "../services/year-settings-service"
import { required } from "../utils/form-rules"
import type { ManagedService, ServiceSettings } from "../types/management-types"

type NumberKey = "minWeeks" | "maxWeeks" | "minConsecutiveWeeks" | "minStudents" | "maxStudents" | "hardMin" | "hardMax"
type FlagKey = {
    [K in keyof ServiceSettings]: ServiceSettings[K] extends boolean ? K : never
}[keyof ServiceSettings]

const NUMBER_FIELDS: { key: NumberKey; label: string }[] = [
    { key: "minWeeks", label: "Min Weeks" },
    { key: "maxWeeks", label: "Max Weeks" },
    { key: "minConsecutiveWeeks", label: "Min Consecutive Weeks" },
    { key: "minStudents", label: "Min Students" },
    { key: "maxStudents", label: "Max Students" },
    { key: "hardMin", label: "Hard Min" },
    { key: "hardMax", label: "Hard Max" },
]
const FLAGS: { key: FlagKey; label: string }[] = [
    { key: "active", label: "Active" },
    { key: "requestable", label: "Requestable" },
    { key: "intensive", label: "Intensive" },
    { key: "approval", label: "Requires approval" },
    { key: "externship", label: "Externship" },
    { key: "countsForVMTHWeeks", label: "Counts for VMTH weeks" },
    { key: "summerUnderclass", label: "Summer underclass" },
    { key: "summerVisiting", label: "Summer visiting" },
    { key: "eligForECWeekend", label: "Eligible for EC weekend" },
    { key: "rateCrowding", label: "Rate crowding" },
    { key: "saService", label: "Small animal service" },
    { key: "laService", label: "Large animal service" },
]
const EMPTY: ServiceSettings = {
    serviceName: "",
    shortName: "",
    minWeeks: null,
    maxWeeks: null,
    minConsecutiveWeeks: 1,
    minStudents: null,
    maxStudents: null,
    hardMin: null,
    hardMax: null,
    cereCode: null,
    vmacsService: null,
    canvasCourseId: null,
    scheduleEditPermission: null,
    description: null,
    equipment: null,
    intensive: false,
    approval: false,
    externship: false,
    summerUnderclass: false,
    summerVisiting: false,
    eligForECWeekend: false,
    countsForVMTHWeeks: false,
    requestable: false,
    rateCrowding: false,
    active: true,
    saService: false,
    laService: false,
}

const studentRange = (s: ManagedService) =>
    s.minStudents === null && s.maxStudents === null ? "" : `${s.minStudents ?? "?"} to ${s.maxStudents ?? "?"}`

const columns: QTableColumn<ManagedService>[] = [
    { name: "serviceName", label: "Service", field: "serviceName", align: "left", sortable: true },
    { name: "shortName", label: "Short Name", field: "shortName", align: "left", sortable: true },
    { name: "students", label: "Students", field: studentRange, align: "left" },
    {
        name: "requestable",
        label: "Requestable",
        field: "requestable",
        format: (v: boolean) => (v ? "Yes" : ""),
        align: "left",
    },
    {
        name: "chiefs",
        label: "Chiefs",
        field: (s) => s.chiefs.map((c) => c.fullName).join("; "),
        align: "left",
    },
]

const { gradYear } = useYearContext()
const { confirmAction } = useConfirmDialog()

const services = ref<ManagedService[]>([])
const showInactive = ref(false)
const loading = ref(false)
const error = ref<string | null>(null)
const editing = ref(false)
const editingService = ref<ManagedService | null>(null)
const form = ref<ServiceSettings | null>(null)
const applyLimits = ref(false)
const sharedWarning = ref<string | null>(null)
const checkingShared = ref(false)
const chiefEmail = ref("")
const saving = ref(false)
const addButton = useTemplateRef<{ $el: HTMLElement }>("addButton")
const chiefsEditor = useTemplateRef<{ focus: () => void }>("chiefsEditor")

// While the dialog is open it shows the error itself
const pageError = computed(() => (editing.value ? null : error.value))
const dialogBusy = computed(() => saving.value || checkingShared.value)
const canApplyLimits = computed(() => editingService.value !== null && gradYear.value !== null)
const dialogTitle = computed(() => editingService.value?.serviceName ?? "New Service")
const visibleServices = computed(() => services.value.filter((s) => showInactive.value || s.active))

// The same shared-week years the Weeks page shows, since the limits land on those weeks too.
// Saving waits for the check, so the limits are never applied before the warning can show
watch([applyLimits, gradYear], async ([apply, year]) => {
    sharedWarning.value = null
    checkingShared.value = false
    if (!apply || year === null) return
    checkingShared.value = true
    const response = await YearSettingsService.getWeeks(year)
    if (!applyLimits.value || gradYear.value !== year) return
    checkingShared.value = false
    if (!response.success) {
        sharedWarning.value =
            "Other grad years that share these weeks could not be checked; their limits may change too."
        return
    }
    const years = [...new Set(response.result.flatMap((w) => w.sharedWithGradYears))].toSorted((a, b) => a - b)
    if (years.length)
        sharedWarning.value = `Some ${year} weeks are shared with ${years.join(", ")}; their limits change there too.`
})

function fail(errors: string[]) {
    error.value = errors.join(" ") || "The change could not be saved."
}

function replaceService(service: ManagedService) {
    editingService.value = service
    const index = services.value.findIndex((s) => s.serviceId === service.serviceId)
    if (index === -1) services.value.push(service)
    else services.value[index] = service
}

async function load() {
    loading.value = true
    const response = await ManagementService.getServices()
    loading.value = false
    services.value = response.success ? response.result : []
    if (!response.success) fail(response.errors)
}

function startEdit(service: ManagedService | null) {
    editingService.value = service
    if (service) {
        const { serviceId: _id, lastModified: _at, modifiedBy: _by, chiefs: _chiefs, ...settings } = service
        form.value = settings
    } else {
        form.value = { ...EMPTY }
    }
    applyLimits.value = false
    chiefEmail.value = ""
    error.value = null
    editing.value = true
}

async function save() {
    if (!form.value) return
    saving.value = true
    // A cleared number input holds "", which the API rejects
    const numberKeys = [...NUMBER_FIELDS.map((f) => f.key), "canvasCourseId" as const]
    const cleared = Object.fromEntries(
        numberKeys.filter((k) => (form.value?.[k] as unknown) === "").map((k) => [k, null]),
    )
    const response = await ManagementService.saveService(editingService.value?.serviceId ?? null, {
        ...form.value,
        ...cleared,
        applyStudentLimitsToGradYear: applyLimits.value ? gradYear.value : null,
    })
    saving.value = false
    if (!response.success) {
        fail(response.errors)
        return
    }
    error.value = null
    replaceService(response.result)
    editing.value = false
    showStatusNotification(`Saved ${response.result.serviceName}.`)
}

async function remove() {
    const service = editingService.value
    if (!service) return
    const confirmed = await confirmAction({
        title: `Delete ${service.serviceName}?`,
        message: "A service with rotations or student requests is made inactive instead.",
        okLabel: "Delete",
        okColor: "negative",
    })
    if (!confirmed) return
    saving.value = true
    const response = await ManagementService.deleteService(service.serviceId)
    saving.value = false
    if (!response.success) {
        fail(response.errors)
        return
    }
    error.value = null
    editing.value = false
    if (response.result === "Inactivated") {
        replaceService({ ...service, active: false })
        showStatusNotification(`${service.serviceName} is in use, so it was made inactive.`)
    } else {
        services.value = services.value.filter((s) => s.serviceId !== service.serviceId)
        showStatusNotification(`Deleted ${service.serviceName}.`)
    }
}

// The dialog's fields are inert while a chief change saves, which drops focus from the chief buttons
async function refocusChiefs() {
    await nextTick()
    chiefsEditor.value?.focus()
}

async function addChief() {
    if (!editingService.value || !chiefEmail.value) return
    saving.value = true
    const email = chiefEmail.value
    const response = await ManagementService.addChief(editingService.value.serviceId, email)
    saving.value = false
    if (!response.success) {
        fail(response.errors)
        return
    }
    error.value = null
    chiefEmail.value = ""
    replaceService(response.result)
    showStatusNotification(`Added ${email} as a chief.`)
    void refocusChiefs()
}

async function removeChief(chiefId: number) {
    if (!editingService.value) return
    const name = editingService.value.chiefs.find((c) => c.id === chiefId)?.fullName ?? "the chief"
    saving.value = true
    const response = await ManagementService.removeChief(editingService.value.serviceId, chiefId)
    saving.value = false
    if (!response.success) {
        fail(response.errors)
        return
    }
    error.value = null
    replaceService(response.result)
    showStatusNotification(`Removed ${name}.`)
    void refocusChiefs()
}

onMounted(load)
</script>
