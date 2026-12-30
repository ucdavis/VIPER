<template>
    <div class="q-pa-md">
        <h1>Services</h1>

        <MessageBanner
            type="error"
            :messages="pageError"
        />

        <div class="controls q-mb-md">
            <q-btn
                ref="addButton"
                color="positive"
                icon="add"
                label="Add service"
                :disable="loading || openingId !== null"
                @click="startEdit(null)"
            />
            <q-input
                v-model="search"
                label="Search"
                type="search"
                debounce="200"
                dense
                outlined
                clearable
            />
            <q-toggle
                v-model="showInactive"
                label="Show inactive"
            />
        </div>

        <ManagementTable
            :rows="visibleServices"
            :columns="columns"
            row-key="serviceId"
            :loading="loading"
        >
            <template #cell-serviceName="{ row }">
                <EditNameButton
                    :name="row.serviceName"
                    :loading="openingId === row.serviceId"
                    @click="openService(row.serviceId)"
                />
                <StatusBadge
                    v-if="!row.active"
                    color="grey"
                    label="Inactive"
                    class="q-ml-sm"
                />
            </template>
            <template #cell-weeks="{ value }">
                <span class="stacked">{{ value }}</span>
            </template>
            <template #cell-students="{ value }">
                <span class="stacked">{{ value }}</span>
            </template>
            <template #cell-canvas="{ row }">
                <a
                    v-if="row.canvasCourseId"
                    :href="`https://canvas.ucdavis.edu/courses/${row.canvasCourseId}`"
                    target="_blank"
                    rel="noopener"
                    :aria-label="`Canvas course ${row.canvasCourseId} for ${row.serviceName}`"
                >
                    {{ row.canvasCourseId }}
                </a>
            </template>
        </ManagementTable>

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
            <div
                v-if="lastModified"
                class="text-caption"
            >
                {{ lastModified }}
            </div>
            <ServiceFields
                v-model="form"
                v-model:apply-limits="applyLimits"
                :services="services"
                :service-id="editingService?.serviceId ?? null"
                :grad-year="gradYear"
                :shared-warning="sharedWarning"
                :edit-permissions="editPermissions"
            />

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
import { useDateFunctions } from "@/composables/DateFunctions"
import { showStatusNotification } from "@/composables/status-notification"
import { useConfirmDialog } from "@/composables/use-confirm-dialog"
import ServiceChiefsEditor from "../components/ServiceChiefsEditor.vue"
import ServiceFields from "../components/ServiceFields.vue"
import EditNameButton from "../components/EditNameButton.vue"
import ManagementDialog from "../components/ManagementDialog.vue"
import ManagementTable from "../components/ManagementTable.vue"
import MessageBanner from "../components/MessageBanner.vue"
import { useYearContext } from "../composables/use-year-context"
import { ManagementService } from "../services/management-service"
import { YearSettingsService } from "../services/year-settings-service"
import type { ManagedService, ServiceSettings, ServiceSummary } from "../types/management-types"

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

/** ColdFusion's "2 / 4" pairs; blank when neither side is set */
const pair = (a: number | null, b: number | null) => (a === null && b === null ? "" : `${a ?? "-"} / ${b ?? "-"}`)
const lines = (...values: unknown[]) => values.filter((v) => v !== "" && v !== null && v !== undefined).join("\n")
const names = (...flags: [boolean, string][]) =>
    flags
        .filter(([on]) => on)
        .map(([, name]) => name)
        .join(", ")

const flagColumn = (name: keyof ServiceSummary & string, label: string): QTableColumn<ServiceSummary> => ({
    name,
    label,
    field: name,
    align: "center",
})

// ColdFusion's columns, in its order
const columns: QTableColumn<ServiceSummary>[] = [
    { name: "serviceName", label: "Service", field: "serviceName", align: "left", sortable: true },
    {
        name: "weeks",
        label: "Weeks min / max, min consecutive",
        field: (s) => lines(pair(s.minWeeks, s.maxWeeks), s.minConsecutiveWeeks),
        align: "center",
    },
    {
        name: "students",
        label: "Students min / max, hard min / max",
        field: (s) => lines(pair(s.minStudents, s.maxStudents), pair(s.hardMin, s.hardMax)),
        align: "center",
    },
    flagColumn("intensive", "Intensive"),
    flagColumn("approval", "Approval"),
    {
        name: "summer",
        label: "Summer",
        field: (s) => names([s.summerUnderclass, "Underclass"], [s.summerVisiting, "Visiting"]),
        align: "left",
    },
    flagColumn("eligForECWeekend", "EC weekend"),
    flagColumn("requestable", "Requestable"),
    flagColumn("rateCrowding", "Rate crowding"),
    { name: "type", label: "Type", field: (s) => names([s.saService, "SA"], [s.laService, "LA"]), align: "left" },
    { name: "canvas", label: "Canvas", field: "canvasCourseId", align: "left" },
]

const { gradYear } = useYearContext()
const { formatDate } = useDateFunctions()
const { confirmAction } = useConfirmDialog()

const services = ref<ServiceSummary[]>([])
const showInactive = ref(false)
const search = ref<string | null>("")
const editPermissions = ref<string[]>([])
const loading = ref(false)
const inactiveLoaded = ref(false)
const error = ref<string | null>(null)
const openingId = ref<number | null>(null)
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
const dialogTitle = computed(() => editingService.value?.serviceName ?? "New service")
const visibleServices = computed(() => {
    const term = (search.value ?? "").trim().toLowerCase()
    return services.value.filter(
        (s) =>
            (showInactive.value || s.active) &&
            [s.serviceName, s.shortName, ...s.chiefs.map((c) => c.fullName)].some((v) =>
                v?.toLowerCase().includes(term),
            ),
    )
})
const lastModified = computed(() => {
    const service = editingService.value
    if (!service?.lastModified) return ""
    const by = service.modifiedByName ? ` by ${service.modifiedByName}` : ""
    return `Last modified ${formatDate(service.lastModified)}${by}`
})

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

function fail(errors: string[], fallback = "The change could not be saved.") {
    error.value = errors.join(" ") || fallback
}

function replaceService(service: ManagedService) {
    editingService.value = service
    const index = services.value.findIndex((s) => s.serviceId === service.serviceId)
    if (index === -1) services.value.push(service)
    else services.value[index] = service
}

// Most services are inactive, so those load only when asked for
async function load(active: boolean) {
    loading.value = true
    const response = await ManagementService.getServices(active)
    loading.value = false
    if (!response.success) {
        fail(response.errors)
        return
    }
    if (!active) inactiveLoaded.value = true
    // A retry worked; with no services yet, the error is about the active ones and stays
    if (services.value.length > 0) error.value = null
    // A service changed on this page meanwhile keeps its newer values
    const known = new Set(services.value.map((s) => s.serviceId))
    services.value = [...services.value, ...response.result.filter((s) => !known.has(s.serviceId))].toSorted((a, b) =>
        a.serviceName.localeCompare(b.serviceName),
    )
}
watch(showInactive, (show) => {
    if (show && !inactiveLoaded.value) void load(false)
})

// The list leaves out the long texts, so the editor waits for the whole service
async function openService(serviceId: number) {
    if (openingId.value !== null) return
    error.value = null
    openingId.value = serviceId
    const response = await ManagementService.getService(serviceId)
    openingId.value = null
    if (response.success) startEdit(response.result)
    else fail(response.errors, "The service could not be opened.")
}

function startEdit(service: ManagedService | null) {
    editingService.value = service
    if (service) {
        const {
            serviceId: _id,
            lastModified: _at,
            modifiedBy: _by,
            modifiedByName: _name,
            chiefs: _chiefs,
            ...settings
        } = service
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
    // An email typed but not yet added would be lost on close
    if (editingService.value && chiefEmail.value && !(await addChief())) return
    saving.value = true
    // A cleared number input holds "", which the API rejects
    const cleared = Object.fromEntries(
        Object.entries(form.value).map(([key, value]) => [key, value === "" ? null : value]),
    ) as unknown as ServiceSettings
    const response = await ManagementService.saveService(editingService.value?.serviceId ?? null, {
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
    if (!editingService.value || !chiefEmail.value) return false
    saving.value = true
    const email = chiefEmail.value
    const response = await ManagementService.addChief(editingService.value.serviceId, email)
    saving.value = false
    if (!response.success) {
        fail(response.errors)
        return false
    }
    error.value = null
    chiefEmail.value = ""
    replaceService(response.result)
    showStatusNotification(`Added ${email} as a chief.`)
    void refocusChiefs()
    return true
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

async function loadEditPermissions() {
    const response = await ManagementService.getEditPermissions()
    // Without the list the permission warning is skipped
    if (response.success) editPermissions.value = response.result
}

onMounted(() => Promise.all([load(true), loadEditPermissions()]))
</script>

<style scoped>
.controls {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 1rem;
}

.stacked {
    white-space: pre-line;
}
</style>
