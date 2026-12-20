<template>
    <div class="q-pa-md">
        <h1>Year Settings</h1>

        <StatusBanner
            v-if="error"
            type="error"
        >
            {{ error }}
        </StatusBanner>

        <q-select
            :model-value="selectedYear"
            :options="years.map((y) => y.gradYear)"
            label="Grad Year"
            dense
            options-dense
            outlined
            :disable="busy"
            class="year-select q-mb-md"
            @update:model-value="setGradYear"
        />

        <q-form
            v-if="form"
            class="q-gutter-md form-width relative-position"
            @submit="save"
        >
            <q-inner-loading :showing="busy" />
            <!-- The overlay stops the mouse; inert stops the keyboard -->
            <div
                class="row q-col-gutter-md"
                :inert="busy"
            >
                <q-input
                    v-for="field in DATE_FIELDS"
                    :key="field.key"
                    v-model="form[field.key]"
                    type="datetime-local"
                    :label="`${field.label} *`"
                    stack-label
                    dense
                    outlined
                    class="col-12 col-sm-6"
                    :rules="[(v: string) => !!v || 'Required']"
                />
                <q-input
                    v-model.number="form.numWeeks"
                    type="number"
                    label="Number of Weeks *"
                    dense
                    outlined
                    class="col-12 col-sm-4"
                    :rules="[(v: number) => (v >= 1 && v <= 99) || 'Enter 1 to 99']"
                />
                <q-input
                    v-model="form.saStreamCrn"
                    label="Fall VET433A CRN"
                    maxlength="5"
                    dense
                    outlined
                    class="col-12 col-sm-4"
                />
                <q-input
                    v-model="form.laStreamCrn"
                    label="Fall VET434A CRN"
                    maxlength="5"
                    dense
                    outlined
                    class="col-12 col-sm-4"
                />
            </div>
            <div
                class="column"
                :inert="busy"
            >
                <q-checkbox
                    v-model="form.defaultGradYear"
                    label="Default grad year (clears it on other years)"
                />
                <q-checkbox
                    v-model="form.defaultSelectionYear"
                    label="Default student selection year (clears it on other years)"
                />
                <q-checkbox
                    v-model="form.publishSchedule"
                    label="Publish schedule"
                />
            </div>
            <q-btn
                type="submit"
                color="primary"
                label="Save"
                :loading="saving"
                :disable="busy"
            >
                <template #loading>
                    <q-spinner
                        size="1em"
                        class="q-mr-sm"
                    />
                    Save
                </template>
            </q-btn>
        </q-form>

        <p class="q-mt-md">
            Didactic options for a year are still edited in
            <a :href="`${viperOneUrl}clinicalScheduler/`">Clinical Scheduler 1.0</a>.
        </p>

        <q-card
            flat
            bordered
            class="q-mt-lg form-width"
        >
            <q-card-section>
                <h2>Create grad year {{ nextYear }}</h2>
                <p>
                    Copies {{ latestYear }}'s settings a year later, creates a week for every 7 days from the start date
                    to the end date (reusing weeks {{ latestYear }} already has), copies its didactics, and adds weekly
                    preferences for every active rotation. Start on an existing week to share it with {{ latestYear }}.
                </p>
                <q-form
                    class="row q-col-gutter-md items-start"
                    @submit="rollover"
                >
                    <q-input
                        v-model="rolloverStart"
                        type="date"
                        label="First week starts *"
                        stack-label
                        dense
                        outlined
                        class="col-12 col-sm-4"
                        :rules="[(v: string) => !!v || 'Required']"
                    />
                    <q-input
                        v-model="rolloverEnd"
                        type="date"
                        label="Last week starts *"
                        stack-label
                        dense
                        outlined
                        class="col-12 col-sm-4"
                        :rules="[
                            (v: string) => !!v || 'Required',
                            (v: string) => v >= rolloverStart || 'Before the start',
                        ]"
                    />
                    <div class="col-12 col-sm-4">
                        <q-btn
                            type="submit"
                            color="positive"
                            :label="`Create ${nextYear}`"
                            :loading="rollingOver"
                            :disable="!latestYear || busy"
                        >
                            <template #loading>
                                <q-spinner
                                    size="1em"
                                    class="q-mr-sm"
                                />
                                Create {{ nextYear }}
                            </template>
                        </q-btn>
                    </div>
                </q-form>
            </q-card-section>
        </q-card>
    </div>
</template>

<script setup lang="ts">
import { computed, inject, onMounted, ref, watch } from "vue"
import { inflect } from "inflection"
import StatusBanner from "@/components/StatusBanner.vue"
import { showStatusNotification } from "@/composables/status-notification"
import { useConfirmDialog } from "@/composables/use-confirm-dialog"
import { useKeepFocus } from "../composables/use-keep-focus"
import { useYearContext } from "../composables/use-year-context"
import { YearSettingsService } from "../services/year-settings-service"
import type { YearSettings, YearSettingsUpdate } from "../types/management-types"

type DateKey = "openDate" | "closeDate" | "extRequestOpen" | "extRequestDeadline" | "extRequestReopen"
const DATE_FIELDS: { key: DateKey; label: string }[] = [
    { key: "openDate", label: "Student selection opens" },
    { key: "closeDate", label: "Student selection closes" },
    { key: "extRequestOpen", label: "Externship requests open" },
    { key: "extRequestDeadline", label: "Externship request deadline" },
    { key: "extRequestReopen", label: "Externship requests reopen" },
]
// Length of "YYYY-MM-DDTHH:mm", the value a datetime-local input takes
const DATETIME_LOCAL_LENGTH = 16

const viperOneUrl = inject<string>("viperOneUrl", "/")
const { gradYear, setGradYear, error: yearError } = useYearContext()
const { confirmAction } = useConfirmDialog()

const years = ref<YearSettings[]>([])
const form = ref<YearSettingsUpdate | null>(null)
const error = ref<string | null>(null)
const saving = ref(false)
const rollingOver = ref(false)
// Both reload the years, which would replace edits made meanwhile
const busy = computed(() => saving.value || rollingOver.value)
useKeepFocus(busy)
const rolloverStart = ref("")
const rolloverEnd = ref("")

const latestYear = computed(() => years.value[0]?.gradYear ?? null)
const nextYear = computed(() => (latestYear.value ?? 0) + 1)
// Waits for the default year, so its arrival cannot replace a draft; the latest year stands in if it fails to load
const selectedYear = computed(() => gradYear.value ?? (yearError.value ? latestYear.value : null))

function toForm(year: YearSettings): YearSettingsUpdate {
    const { gradYear: _key, ...settings } = year
    for (const { key } of DATE_FIELDS) {
        const date = settings[key]
        if (date) settings[key] = date.slice(0, DATETIME_LOCAL_LENGTH)
    }
    return settings
}

// The inputs drop seconds, so a date left alone keeps its saved value
function toUpdate(draft: YearSettingsUpdate, saved: YearSettings): YearSettingsUpdate {
    const update = { ...draft }
    for (const { key } of DATE_FIELDS) {
        const date = saved[key]
        if (date && draft[key] === date.slice(0, DATETIME_LOCAL_LENGTH)) update[key] = date
    }
    return update
}

watch(
    [selectedYear, years],
    () => {
        const year = years.value.find((y) => y.gradYear === selectedYear.value)
        form.value = year ? toForm(year) : null
    },
    { immediate: true },
)

async function loadYears() {
    const response = await YearSettingsService.getYears()
    // A failed reload keeps the last years so the page does not empty after a save
    if (response.success) years.value = response.result
    error.value = response.success ? null : (response.errors[0] ?? "The grad years could not be loaded.")
    return response.success
}

// A failed reload keeps this list, so it must already hold the save, with the defaults it moved
function keepSaved(saved: YearSettings) {
    years.value = years.value.map((y) =>
        y.gradYear === saved.gradYear
            ? saved
            : {
                  ...y,
                  defaultGradYear: y.defaultGradYear && !saved.defaultGradYear,
                  defaultSelectionYear: y.defaultSelectionYear && !saved.defaultSelectionYear,
              },
    )
}

async function save() {
    const saved = years.value.find((y) => y.gradYear === selectedYear.value)
    if (!form.value || !saved || busy.value) return
    saving.value = true
    const year = saved.gradYear
    const response = await YearSettingsService.updateYear(year, toUpdate(form.value, saved))
    if (!response.success) {
        saving.value = false
        error.value = response.errors.join(" ") || "The year could not be saved."
        return
    }
    keepSaved(response.result)
    error.value = null
    showStatusNotification(`Saved ${year}.`)
    // Stays saving until the reload, so it cannot replace edits made meanwhile
    await loadYears()
    saving.value = false
}

async function rollover() {
    // Enter in a date field submits even while the button is disabled
    if (busy.value) return
    const confirmed = await confirmAction({
        title: `Create grad year ${nextYear.value}?`,
        message:
            "This adds weeks, didactics and weekly preferences that cannot be removed here. Unsaved changes to the settings above are lost.",
        okLabel: `Create ${nextYear.value}`,
        okColor: "positive",
    })
    if (!confirmed) return
    rollingOver.value = true
    const response = await YearSettingsService.rollover(nextYear.value, rolloverStart.value, rolloverEnd.value)
    if (!response.success) {
        rollingOver.value = false
        error.value = response.errors.join(" ") || "The year could not be created."
        return
    }
    const r = response.result
    error.value = null
    showStatusNotification(
        `Created ${r.gradYear}: ${r.weeksCreated} new ${inflect("week", r.weeksCreated)}, ${r.weeksReused} shared, ` +
            `${r.didacticsCopied} ${inflect("didactic", r.didacticsCopied)}, ` +
            `${r.weeklyPrefsCreated} weekly ${inflect("preference", r.weeklyPrefsCreated)}.`,
    )
    // Selecting a year missing from the list would empty the form; the server refuses a second rollover
    if (await loadYears()) await setGradYear(r.gradYear)
    rollingOver.value = false
}

onMounted(loadYears)
</script>

<style scoped>
.form-width {
    max-width: 48rem;
}

.year-select {
    max-width: 12rem;
}
</style>
