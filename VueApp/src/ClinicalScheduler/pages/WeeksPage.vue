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
            v-if="listWarnings.length"
            type="warning"
        >
            <div
                v-for="warning in listWarnings"
                :key="warning"
            >
                {{ warning }}
            </div>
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

        <ManagementTable
            :rows="weeks"
            :columns="columns"
            row-key="weekId"
            :loading="loading"
            :no-data-label="error || yearError ? 'The weeks could not be loaded.' : 'This grad year has no weeks.'"
        >
            <template #cell-weekNum="{ row }">
                <EditNameButton
                    :name="`Week ${row.weekNum}`"
                    @click="startEdit(row)"
                />
            </template>
        </ManagementTable>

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
                label="Start *"
                stack-label
                dense
                outlined
                :rules="[(v: string) => !!v || 'Required']"
            />
            <q-input
                v-model="form.dateEnd"
                type="date"
                label="End *"
                stack-label
                dense
                outlined
                :rules="[(v: string) => !!v || 'Required', (v: string) => v >= form!.dateStart || 'Before the start']"
            />
            <q-input
                v-model.number="form.termCode"
                type="number"
                label="Term code *"
                dense
                outlined
                :rules="[(v: number) => /^\d{6}$/u.test(String(v)) || 'Six digits']"
            />
            <!-- VIPER 1 builds its week blocks from the start weeks and fails if week 1 is not one -->
            <q-checkbox
                v-model="form.startWeek"
                :label="startWeekLocked ? 'Start week (week 1 always is)' : 'Start week'"
                :disable="startWeekLocked"
            />
            <q-checkbox
                v-model="form.extendedRotation"
                label="Extended rotation"
            />
            <StatusBanner
                v-if="formWarnings.length"
                type="warning"
            >
                <div
                    v-for="warning in formWarnings"
                    :key="warning"
                >
                    {{ warning }}
                </div>
            </StatusBanner>
        </ManagementDialog>
    </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue"
import type { QTableColumn } from "quasar"
import StatusBanner from "@/components/StatusBanner.vue"
import YearErrorBanner from "../components/YearErrorBanner.vue"
import { showStatusNotification } from "@/composables/status-notification"
import { useDateFunctions } from "@/composables/DateFunctions"
import EditNameButton from "../components/EditNameButton.vue"
import ManagementDialog from "../components/ManagementDialog.vue"
import ManagementTable from "../components/ManagementTable.vue"
import { useYearContext } from "../composables/use-year-context"
import { YearSettingsService } from "../services/year-settings-service"
import { weekFormWarnings, weekListWarnings } from "../utils/week-checks"
import type { ManagedWeek, WeekUpdate } from "../types/management-types"

// Length of "YYYY-MM-DD", the value a date input takes
const DATE_LENGTH = 10
const { formatDate } = useDateFunctions()

// VIPER 1's columns, in its order
const columns: QTableColumn<ManagedWeek>[] = [
    { name: "weekNum", label: "Week", field: "weekNum", align: "left" },
    { name: "dateStart", label: "Start", field: "dateStart", format: formatDate, align: "left" },
    { name: "dateEnd", label: "End", field: "dateEnd", format: formatDate, align: "left" },
    { name: "extendedRotation", label: "Extended rotation", field: "extendedRotation", align: "left" },
    { name: "termCode", label: "Term code", field: "termCode", align: "left" },
    { name: "startWeek", label: "Start week", field: "startWeek", align: "left" },
    { name: "forcedVacation", label: "Forced vacation", field: "forcedVacation", align: "left" },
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

const listWarnings = computed(() => weekListWarnings(weeks.value))
// The other weeks are only comparable while the page still shows the edited week's year
const formWarnings = computed(() =>
    form.value && editingWeek.value && editingYear.value === gradYear.value
        ? weekFormWarnings(form.value, editingWeek.value, weeks.value)
        : [],
)
const startWeekLocked = computed(() => editingWeek.value?.weekNum === 1 && editingWeek.value.startWeek)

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
