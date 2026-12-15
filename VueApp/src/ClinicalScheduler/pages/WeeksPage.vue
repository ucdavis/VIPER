<template>
    <div class="q-pa-md">
        <h1>Weeks</h1>

        <StatusBanner
            v-if="error"
            type="error"
        >
            {{ error }}
        </StatusBanner>
        <YearErrorBanner :error="yearError" />
        <StatusBanner
            v-if="overlappingWeeks.length"
            type="warning"
        >
            Weeks {{ overlappingWeeks.join(", ") }} overlap. Fix their dates so each day falls in one week.
        </StatusBanner>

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

        <q-table
            :rows="weeks"
            :columns="columns"
            row-key="weekId"
            :loading="loading"
            :pagination="{ rowsPerPage: 0 }"
            :no-data-label="error || yearError ? 'The weeks could not be loaded.' : 'This grad year has no weeks.'"
            hide-pagination
            dense
            flat
            bordered
        >
            <template #body-cell-shared="props">
                <q-td :props="props">
                    <span v-if="props.row.sharedWithGradYears.length">
                        Also {{ props.row.sharedWithGradYears.join(", ") }}
                    </span>
                </q-td>
            </template>
            <template #body-cell-edit="props">
                <q-td :props="props">
                    <q-btn
                        flat
                        dense
                        round
                        icon="edit"
                        color="primary"
                        :aria-label="`Edit week ${props.row.weekNum}`"
                        @click="startEdit(props.row)"
                    />
                </q-td>
            </template>
        </q-table>

        <ManagementDialog
            v-if="form && editingWeek"
            v-model="editing"
            :title="`Week ${editingWeek.weekNum}`"
            :form="form"
            :saving="saving"
            :error="editError"
            is-edit
            @submit="save"
        >
            <StatusBanner
                v-if="editingWeek.sharedWithGradYears.length"
                type="warning"
            >
                This week is shared with {{ editingWeek.sharedWithGradYears.join(", ") }}; changes apply there too.
            </StatusBanner>
            <q-input
                v-model="form.dateStart"
                type="date"
                label="Starts *"
                stack-label
                dense
                outlined
                :rules="[(v: string) => !!v || 'Required']"
            />
            <q-input
                v-model="form.dateEnd"
                type="date"
                label="Ends *"
                stack-label
                dense
                outlined
                :rules="[(v: string) => !!v || 'Required', (v: string) => v >= form!.dateStart || 'Before the start']"
            />
            <q-input
                v-model.number="form.termCode"
                type="number"
                label="Term Code *"
                dense
                outlined
                :rules="[(v: number) => /^\d{6}$/u.test(String(v)) || 'Six digits']"
            />
            <q-checkbox
                v-model="form.startWeek"
                label="Start week"
            />
            <q-checkbox
                v-model="form.extendedRotation"
                label="Extended rotation"
            />
        </ManagementDialog>
    </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue"
import type { QTableColumn } from "quasar"
import StatusBanner from "@/components/StatusBanner.vue"
import YearErrorBanner from "../components/YearErrorBanner.vue"
import { showStatusNotification } from "@/composables/status-notification"
import ManagementDialog from "../components/ManagementDialog.vue"
import { useYearContext } from "../composables/use-year-context"
import { YearSettingsService } from "../services/year-settings-service"
import type { ManagedWeek, WeekUpdate } from "../types/management-types"

// Length of "YYYY-MM-DD", the value a date input takes
const DATE_LENGTH = 10
const yesNo = (v: boolean) => (v ? "Yes" : "")

const columns: QTableColumn<ManagedWeek>[] = [
    { name: "weekNum", label: "Week", field: "weekNum", align: "left" },
    { name: "dateStart", label: "Starts", field: (w) => w.dateStart.slice(0, DATE_LENGTH), align: "left" },
    { name: "dateEnd", label: "Ends", field: (w) => w.dateEnd.slice(0, DATE_LENGTH), align: "left" },
    { name: "termCode", label: "Term", field: "termCode", align: "left" },
    { name: "startWeek", label: "Start Week", field: "startWeek", format: yesNo, align: "left" },
    { name: "extendedRotation", label: "Extended", field: "extendedRotation", format: yesNo, align: "left" },
    { name: "forcedVacation", label: "Forced Vacation", field: "forcedVacation", format: yesNo, align: "left" },
    { name: "shared", label: "Shared", field: "sharedWithGradYears", align: "left" },
    { name: "edit", label: "Actions", field: "weekId" },
]

const { gradYear, availableGradYears, setGradYear, error: yearError } = useYearContext()

const weeks = ref<ManagedWeek[]>([])
const loading = ref(false)
const error = ref<string | null>(null)
const editing = ref(false)
const editingWeek = ref<ManagedWeek | null>(null)
// The year can change while the dialog is open, such as with the Back button
const editingYear = ref<number | null>(null)
const form = ref<WeekUpdate | null>(null)
const saving = ref(false)
const editError = ref<string | null>(null)

// Warned, not blocked: VIPER 1 never checked, and no PROD grad year has overlapping weeks
const overlappingWeeks = computed(() => {
    const found = new Set<number>()
    let latest: ManagedWeek | undefined
    for (const w of weeks.value.toSorted((a, b) => a.dateStart.localeCompare(b.dateStart))) {
        if (latest && w.dateStart <= latest.dateEnd) found.add(latest.weekNum).add(w.weekNum)
        if (!latest || w.dateEnd > latest.dateEnd) latest = w
    }
    return [...found].toSorted((a, b) => a - b)
})

let latestLoadId = 0
async function loadWeeks(year: number) {
    const loadId = ++latestLoadId
    weeks.value = []
    loading.value = true
    const response = await YearSettingsService.getWeeks(year)
    // A later load has started its own request
    if (loadId !== latestLoadId) return
    loading.value = false
    weeks.value = response.success ? response.result : []
    error.value = response.success ? null : (response.errors[0] ?? "The weeks could not be loaded.")
}

watch(
    gradYear,
    (year) => {
        if (year !== null) void loadWeeks(year)
    },
    { immediate: true },
)

function startEdit(week: ManagedWeek) {
    editingWeek.value = week
    editingYear.value = gradYear.value
    form.value = {
        dateStart: week.dateStart.slice(0, DATE_LENGTH),
        dateEnd: week.dateEnd.slice(0, DATE_LENGTH),
        termCode: week.termCode,
        startWeek: week.startWeek,
        extendedRotation: week.extendedRotation,
    }
    editError.value = null
    editing.value = true
}

async function save() {
    const year = editingYear.value
    if (!form.value || !editingWeek.value || year === null) return
    saving.value = true
    const response = await YearSettingsService.updateWeek(year, editingWeek.value.weekId, form.value)
    saving.value = false
    if (!response.success) {
        editError.value = response.errors.join(" ") || "The week could not be saved."
        return
    }
    editing.value = false
    if (gradYear.value === year && !loading.value) {
        weeks.value = weeks.value.map((w) => (w.weekId === response.result.weekId ? response.result : w))
    } else if (gradYear.value !== null) {
        // The year changed, so the saved row is numbered for the old one, or a load may hold the row as it was
        void loadWeeks(gradYear.value)
    }
    showStatusNotification(`Saved week ${response.result.weekNum}.`)
}
</script>

<style scoped>
.year-select {
    max-width: 12rem;
}
</style>
