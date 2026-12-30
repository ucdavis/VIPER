<template>
    <div class="q-pa-md">
        <h1>Core Services</h1>

        <MessageBanner
            type="error"
            :messages="pageError"
        />

        <div class="toolbar q-mb-md">
            <q-select
                :model-value="emphasisId"
                :options="emphases"
                option-label="name"
                option-value="clinicalEmphasisId"
                emit-value
                map-options
                label="Clinical emphasis"
                dense
                options-dense
                outlined
                class="emphasis-select"
                @update:model-value="setEmphasis"
            />
            <q-btn
                v-if="emphasisId"
                ref="addButton"
                color="positive"
                icon="add"
                label="Add core service"
                @click="startEdit(null)"
            />
        </div>

        <ManagementTable
            v-if="emphasisId"
            :rows="cores"
            :columns="columns"
            title-column="coreName"
            row-key="coreId"
            :loading="loading"
            :no-data-label="
                loadError ? 'The core services could not be loaded.' : 'This emphasis has no core services.'
            "
        >
            <template #cell-coreName="{ row }">
                <EditNameButton
                    :name="row.coreName"
                    @click="startEdit(row)"
                />
            </template>
            <template #cell-services="{ row }">
                <div
                    v-for="service in row.services"
                    :key="service.serviceId"
                >
                    {{ service.serviceName }}
                </div>
            </template>
        </ManagementTable>

        <ManagementDialog
            v-if="form"
            v-model="editing"
            :title="dialogTitle"
            :form="form"
            :is-edit="editingCore !== null"
            :saving="saving"
            :error="allErrors"
            :return-focus="addButton"
            @submit="save"
            @hide="error = null"
        >
            <q-input
                v-model="form.coreName"
                label="Name *"
                maxlength="50"
                dense
                outlined
                :rules="[required]"
            />
            <div class="row q-col-gutter-sm">
                <q-input
                    v-for="field in NUMBER_FIELDS"
                    :key="field.key"
                    v-model.number="form[field.key]"
                    type="number"
                    :label="field.label"
                    dense
                    outlined
                    class="col-6 col-sm-3"
                    :rules="FIELD_RULES[field.key]"
                />
            </div>
            <q-select
                v-model="form.serviceIds"
                :options="serviceOptions"
                emit-value
                map-options
                multiple
                label="Services"
                dense
                options-dense
                outlined
            >
                <!-- use-chips names every remove button just "Remove" -->
                <template #selected-item="scope">
                    <q-chip
                        removable
                        dense
                        :tabindex="scope.tabindex"
                        :remove-aria-label="`Remove ${scope.opt.label}`"
                        @remove="scope.removeAtIndex(scope.index)"
                    >
                        <div class="ellipsis">{{ scope.opt.label }}</div>
                    </q-chip>
                </template>
            </q-select>
            <MessageBanner
                type="warning"
                :messages="warnings"
            />
            <template #actions>
                <DeleteButton
                    v-if="editingCore"
                    :blocked="editingCore.inUse"
                    reason="Students have chosen services for this core."
                    :saving="saving"
                    @delete="remove"
                />
                <q-space />
            </template>
        </ManagementDialog>
    </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, useTemplateRef, watch } from "vue"
import { useRoute, useRouter } from "vue-router"
import type { QTableColumn, ValidationRule } from "quasar"
import { showStatusNotification } from "@/composables/status-notification"
import { useConfirmDialog } from "@/composables/use-confirm-dialog"
import EditNameButton from "../components/EditNameButton.vue"
import ManagementDialog from "../components/ManagementDialog.vue"
import ManagementTable from "../components/ManagementTable.vue"
import MessageBanner from "../components/MessageBanner.vue"
import DeleteButton from "../components/DeleteButton.vue"
import { ManagementService } from "../services/management-service"
import { coreServiceWarnings } from "../utils/core-service-checks"
import { required } from "../utils/form-rules"
import type { ClinicalEmphasis, CoreService, CoreServiceSave, ManagedService } from "../types/management-types"

type NumberKey = "numWeeks" | "minWeeks" | "maxWeeks" | "coreOrder"
const NUMBER_FIELDS: { key: NumberKey; label: string }[] = [
    { key: "numWeeks", label: "Weeks *" },
    { key: "minWeeks", label: "Min weeks" },
    { key: "maxWeeks", label: "Max weeks" },
    { key: "coreOrder", label: "Order *" },
]

const EMPTY: Pick<CoreService, "coreName" | "numWeeks" | "minWeeks" | "maxWeeks" | "coreOrder" | "services"> = {
    coreName: "",
    numWeeks: null,
    minWeeks: null,
    maxWeeks: null,
    coreOrder: null,
    services: [],
}

const weeks = (c: CoreService) =>
    c.minWeeks !== null && c.maxWeeks !== null
        ? `${c.minWeeks}-${c.maxWeeks} (default ${c.numWeeks})`
        : `${c.numWeeks ?? ""}`

const columns: QTableColumn<CoreService>[] = [
    { name: "coreOrder", label: "Order", field: "coreOrder", align: "left" },
    { name: "coreName", label: "Core name", field: "coreName", align: "left" },
    { name: "weeks", label: "Weeks", field: weeks, align: "left" },
    {
        name: "services",
        label: "Services",
        field: (c) => c.services.map((s) => s.serviceName).join(", "),
        align: "left",
    },
]

const route = useRoute()
const pagePath = route.path
const router = useRouter()
const { confirmAction } = useConfirmDialog()

const emphases = ref<ClinicalEmphasis[]>([])
const services = ref<ManagedService[]>([])
const cores = ref<CoreService[]>([])
const loading = ref(false)
const error = ref<string | null>(null)
// Kept apart, so a core load that succeeds does not hide it
const optionsError = ref<string | null>(null)
// Kept apart from error, so a list load cannot clear a save failure
const loadError = ref<string | null>(null)
const editing = ref(false)
const editingCore = ref<CoreService | null>(null)
const form = ref<CoreServiceSave | null>(null)
const saving = ref(false)
const addButton = useTemplateRef<{ $el: HTMLElement }>("addButton")

const isBlank = (v: number | null | undefined) => typeof v !== "number"
const bothOrNeither: ValidationRule = () =>
    isBlank(form.value?.minWeeks) === isBlank(form.value?.maxWeeks) || "Set both, or neither"
const minNotAboveMax: ValidationRule = () => {
    const { minWeeks, maxWeeks } = form.value ?? {}
    return typeof minWeeks !== "number" || typeof maxWeeks !== "number" || minWeeks <= maxWeeks || "Min is above max"
}
// The server's limits; a blank passes, as the other rules decide whether it may be blank
const wholeUpTo =
    (limit: number): ValidationRule =>
    (v) =>
        typeof v !== "number" || (Number.isInteger(v) && v >= 0 && v <= limit) || `Whole number, 0 to ${limit}`
const FIELD_RULES: Record<NumberKey, ValidationRule[]> = {
    numWeeks: [required, wholeUpTo(52)],
    minWeeks: [bothOrNeither, wholeUpTo(52), minNotAboveMax],
    maxWeeks: [bothOrNeither, wholeUpTo(52)],
    coreOrder: [required, wholeUpTo(999)],
}

const emphasisId = computed(() => {
    const value = Number(route.query.emphasis)
    return Number.isInteger(value) && value > 0 ? value : null
})
const allErrors = computed(() => [optionsError.value, loadError.value, error.value].filter(Boolean).join(" ") || null)
// While the dialog is open it shows the errors itself
const pageError = computed(() => (editing.value ? null : allErrors.value))
const dialogTitle = computed(() => editingCore.value?.coreName ?? "New core service")
// Active services, plus any inactive ones linked to the core when the editor opened
const serviceOptions = computed(() => {
    const linked = new Set(editingCore.value?.services.map((s) => s.serviceId))
    return services.value
        .filter((s) => s.active || linked.has(s.serviceId))
        .map((s) => ({ label: s.serviceName, value: s.serviceId }))
})

const warnings = computed(() => {
    const others = cores.value.filter((c) => c.coreId !== editingCore.value?.coreId)
    return form.value ? coreServiceWarnings(form.value, others, services.value) : []
})

function setEmphasis(value: number) {
    void router.replace({ query: { ...route.query, emphasis: String(value) } })
}

let latestLoadId = 0
// A reload after a save keeps the rows, so the button that opened the dialog can take focus back
async function loadCores(keepRows = false) {
    const loadId = ++latestLoadId
    if (!keepRows) cores.value = []
    loadError.value = null
    if (!emphasisId.value) {
        loading.value = false
        return
    }
    loading.value = true
    const response = await ManagementService.getCoreServices(emphasisId.value)
    // A newer emphasis has started its own load
    if (loadId !== latestLoadId) return
    loading.value = false
    cores.value = response.success ? response.result : []
    loadError.value = response.success ? null : response.errors.join(" ") || "The core services could not be loaded."
}

async function loadOptions() {
    const [emphasisResponse, serviceResponse] = await Promise.all([
        ManagementService.getEmphases(),
        ManagementService.getServices(),
    ])
    emphases.value = emphasisResponse.success ? emphasisResponse.result : []
    services.value = serviceResponse.success ? serviceResponse.result : []
    const errors = [...emphasisResponse.errors, ...serviceResponse.errors]
    optionsError.value = errors.length ? errors.join(" ") : null
    // Show a list right away, unless the URL names one or the user has already left the page
    const first = emphases.value[0]
    if (first && !emphasisId.value && route.path === pagePath) setEmphasis(first.clinicalEmphasisId)
}

function startEdit(core: CoreService | null) {
    editingCore.value = core
    const settings = core ?? EMPTY
    form.value = {
        coreName: settings.coreName,
        emphasisId: emphasisId.value ?? 0,
        numWeeks: settings.numWeeks,
        minWeeks: settings.minWeeks,
        maxWeeks: settings.maxWeeks,
        coreOrder: settings.coreOrder ?? Math.max(0, ...cores.value.map((c) => c.coreOrder ?? 0)) + 1,
        serviceIds: settings.services.map((s) => s.serviceId),
    }
    error.value = null
    editing.value = true
}

async function save() {
    if (!form.value) return
    saving.value = true
    // A cleared number input gives "", which the API needs as null
    const blankToNull = (v: number | null) => (typeof v === "number" ? v : null)
    const response = await ManagementService.saveCoreService(editingCore.value?.coreId ?? null, {
        ...form.value,
        minWeeks: blankToNull(form.value.minWeeks),
        maxWeeks: blankToNull(form.value.maxWeeks),
    })
    saving.value = false
    if (!response.success) {
        error.value = response.errors.join(" ") || "The core service could not be saved."
        return
    }
    // Edit stays open during the reload, so it must not reopen the old values
    const saved = response.result
    cores.value = cores.value.map((c) => (c.coreId === saved.coreId ? saved : c))
    editing.value = false
    showStatusNotification(`Saved ${saved.coreName}.`)
    await loadCores(true)
}

async function remove() {
    const core = editingCore.value
    if (!core) return
    const confirmed = await confirmAction({
        title: `Delete ${core.coreName}?`,
        message: "Its service links are deleted too.",
        okLabel: "Delete",
        okColor: "negative",
    })
    if (!confirmed) return
    saving.value = true
    const response = await ManagementService.deleteCoreService(core.coreId)
    saving.value = false
    if (!response.success) {
        error.value = response.errors.join(" ") || "The core service could not be deleted."
        return
    }
    cores.value = cores.value.filter((c) => c.coreId !== core.coreId)
    editing.value = false
    showStatusNotification(`Deleted ${core.coreName}.`)
    await loadCores(true)
}

watch(emphasisId, () => loadCores(), { immediate: true })
onMounted(loadOptions)
</script>

<style scoped>
/* A gap, not Quasar's gutters, whose negative margins misalign the row with the heading and table */
.toolbar {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.5rem 1rem;
}

.emphasis-select {
    min-width: 16rem;
}
</style>
