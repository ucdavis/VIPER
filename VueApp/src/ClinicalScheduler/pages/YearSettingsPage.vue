<template>
    <div class="q-pa-md">
        <h1>Year &amp; Didactic Settings</h1>

        <StatusBanner
            v-if="error"
            type="error"
        >
            {{ error }}
        </StatusBanner>

        <div class="row items-center q-gutter-sm q-mb-md">
            <q-select
                :model-value="selectedYear"
                :options="years.map((y) => y.gradYear)"
                label="Grad Year"
                dense
                options-dense
                outlined
                :disable="busy"
                class="year-select"
                @update:model-value="setGradYear"
            />
            <q-btn
                v-if="latestYear && !creating"
                ref="createButton"
                flat
                dense
                no-caps
                padding="xs sm"
                color="primary"
                icon="add"
                :label="`Create grad year ${nextYear}`"
                @click="openCreate"
            />
        </div>

        <q-card
            v-if="creating"
            flat
            bordered
            class="q-mb-lg text-width"
        >
            <q-card-section>
                <h2>Create grad year {{ nextYear }}</h2>
                <p>
                    Copies {{ latestYear }}'s settings and didactics, then adds weeks and weekly preferences for
                    {{ nextYear }}. To share weeks with {{ latestYear }}, start on one of its weeks.
                </p>
                <!-- Checked on submit: leaving a field to press Cancel would mark it required -->
                <q-form
                    class="compact-form"
                    @submit="rollover"
                >
                    <div class="field-grid q-mb-md">
                        <q-input
                            ref="startInput"
                            v-model="rolloverStart"
                            lazy-rules="ondemand"
                            type="date"
                            label="First week starts *"
                            stack-label
                            dense
                            outlined
                            :rules="[required]"
                        />
                        <q-input
                            v-model="rolloverEnd"
                            lazy-rules="ondemand"
                            type="date"
                            label="Last week starts *"
                            stack-label
                            dense
                            outlined
                            :rules="[required, (v: string) => v >= rolloverStart || 'Before the start']"
                        />
                    </div>
                    <div class="row q-gutter-sm">
                        <q-btn
                            type="submit"
                            color="positive"
                            :label="`Create ${nextYear}`"
                            :loading="rollingOver"
                            :disable="busy"
                        >
                            <template #loading>
                                <q-spinner
                                    size="1em"
                                    class="q-mr-sm"
                                />
                                Create {{ nextYear }}
                            </template>
                        </q-btn>
                        <q-btn
                            flat
                            label="Cancel"
                            :disable="busy"
                            @click="closeCreate"
                        />
                    </div>
                </q-form>
            </q-card-section>
        </q-card>

        <q-form
            v-if="form"
            class="compact-form relative-position"
            @submit="save"
        >
            <q-inner-loading :showing="busy" />
            <!-- The overlay stops the mouse; inert stops the keyboard -->
            <div :inert="busy">
                <fieldset
                    v-for="group in DATE_GROUPS"
                    :key="group.legend"
                >
                    <legend>{{ group.legend }}</legend>
                    <div class="field-grid">
                        <q-input
                            v-for="field in group.fields"
                            :key="field.key"
                            v-model="form[field.key]"
                            type="datetime-local"
                            :label="field.hint ? field.label : `${field.label} *`"
                            :hint="field.hint"
                            stack-label
                            dense
                            outlined
                            :rules="field.hint ? [] : [required]"
                        />
                    </div>
                </fieldset>
                <fieldset>
                    <legend>Fall CRNs and weeks</legend>
                    <StatusBanner
                        v-if="check"
                        :type="check.type"
                        class="text-width"
                    >
                        <div
                            v-for="line in check.lines"
                            :key="line"
                        >
                            {{ line }}
                        </div>
                        <template
                            v-if="mismatches.length"
                            #action
                        >
                            <q-btn
                                flat
                                dense
                                no-caps
                                padding="xs sm"
                                :label="`Use expected ${inflect('value', mismatches.length)}`"
                                @click="applyExpected"
                            />
                        </template>
                    </StatusBanner>
                    <div class="field-grid">
                        <q-input
                            v-model="form.saStreamCrn"
                            :disable="!editingChecked"
                            label="Fall VET433A CRN"
                            maxlength="5"
                            dense
                            outlined
                        />
                        <q-input
                            v-model="form.laStreamCrn"
                            :disable="!editingChecked"
                            label="Fall VET434A CRN"
                            maxlength="5"
                            dense
                            outlined
                        />
                        <q-input
                            v-model.number="form.numWeeks"
                            :disable="!editingChecked"
                            type="number"
                            label="Number of Weeks *"
                            dense
                            outlined
                            class="new-row"
                            :rules="[(v: number) => (v >= 1 && v <= 99) || 'Enter 1 to 99']"
                        />
                        <q-checkbox
                            ref="editCheckbox"
                            v-model="editingChecked"
                            dense
                            label="Edit CRNs and number of weeks"
                            class="beside-input"
                        />
                    </div>
                </fieldset>
                <fieldset>
                    <legend>Defaults and publishing</legend>
                    <div class="column items-start">
                        <q-checkbox
                            v-model="form.defaultGradYear"
                            dense
                            :label="`Default grad year${defaultNote('defaultGradYear')}`"
                            class="q-mb-sm"
                        />
                        <q-checkbox
                            v-model="form.defaultSelectionYear"
                            dense
                            :label="`Default student selection year${defaultNote('defaultSelectionYear')}`"
                            class="q-mb-sm"
                        />
                        <q-checkbox
                            v-model="form.publishSchedule"
                            dense
                            label="Publish schedule"
                        />
                    </div>
                </fieldset>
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

        <DidacticsSection
            v-if="form && selectedYear"
            :key="selectedYear"
            :grad-year="selectedYear"
            class="q-mt-xl"
        />
    </div>
</template>

<script setup lang="ts">
import { computed, nextTick, onMounted, ref, useTemplateRef, watch } from "vue"
import { inflect } from "inflection"
import "@/styles/compact-form.css"
import StatusBanner from "@/components/StatusBanner.vue"
import { showStatusNotification } from "@/composables/status-notification"
import { useConfirmDialog } from "@/composables/use-confirm-dialog"
import { useUnsavedChanges } from "@/composables/use-unsaved-changes"
import DidacticsSection from "../components/DidacticsSection.vue"
import { useConfirmDiscard } from "../composables/use-confirm-discard"
import { useKeepFocus } from "../composables/use-keep-focus"
import { useYearContext } from "../composables/use-year-context"
import { YearSettingsService } from "../services/year-settings-service"
import { required } from "../utils/form-rules"
import type { ExpectedYearSettings, YearSettings, YearSettingsUpdate } from "../types/management-types"

type DateKey = "openDate" | "closeDate" | "extRequestOpen" | "extRequestDeadline" | "extRequestReopen"
// A date with a hint is optional
const DATE_GROUPS: { legend: string; fields: { key: DateKey; label: string; hint?: string }[] }[] = [
    {
        legend: "Student selection",
        fields: [
            { key: "openDate", label: "Opens" },
            { key: "closeDate", label: "Closes" },
        ],
    },
    {
        legend: "Externship requests",
        fields: [
            { key: "extRequestOpen", label: "Open" },
            { key: "extRequestDeadline", label: "Deadline" },
            { key: "extRequestReopen", label: "Reopen", hint: "Leave blank to keep requests closed" },
        ],
    },
]
const DATE_KEYS = DATE_GROUPS.flatMap((group) => group.fields.map((field) => field.key))
// Length of "YYYY-MM-DDTHH:mm", the value a datetime-local input takes
const DATETIME_LOCAL_LENGTH = 16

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
const creating = ref(false)
const createButton = useTemplateRef<{ $el: HTMLElement }>("createButton")

const latestYear = computed(() => years.value[0]?.gradYear ?? null)

// Blank on the default year itself, where the ticked box already says it
function defaultNote(key: "defaultGradYear" | "defaultSelectionYear") {
    const year = years.value.find((y) => y[key])?.gradYear
    if (year === selectedYear.value) return ""
    return year ? ` (currently ${year})` : " (none set)"
}
const nextYear = computed(() => (latestYear.value ?? 0) + 1)
// Waits for the default year, so its arrival cannot replace a draft; the latest year stands in if it fails to load
const selectedYear = computed(() => gradYear.value ?? (yearError.value ? latestYear.value : null))

function toForm(year: YearSettings): YearSettingsUpdate {
    const { gradYear: _key, ...settings } = year
    for (const key of DATE_KEYS) {
        const date = settings[key]
        if (date) settings[key] = date.slice(0, DATETIME_LOCAL_LENGTH)
    }
    return settings
}

// The inputs drop seconds, so a date left alone keeps its saved value
function toUpdate(draft: YearSettingsUpdate, saved: YearSettings): YearSettingsUpdate {
    const update = { ...draft }
    for (const key of DATE_KEYS) {
        const date = saved[key]
        if (date && draft[key] === date.slice(0, DATETIME_LOCAL_LENGTH)) update[key] = date
    }
    // A cleared input gives "", which the API rejects as a date
    update.extRequestReopen ||= null
    return update
}

const { isDirty, setInitialState } = useUnsavedChanges(computed(() => form.value ?? {}))

const expected = ref<ExpectedYearSettings | null>(null)
const checkFailed = ref(false)
const editingChecked = ref(false)
const editCheckbox = useTemplateRef<{ $el: HTMLElement }>("editCheckbox")

const CHECKED_FIELDS: { key: keyof ExpectedYearSettings; label: string; source: string }[] = [
    { key: "saStreamCrn", label: "Fall VET433A CRN", source: "Banner" },
    { key: "laStreamCrn", label: "Fall VET434A CRN", source: "Banner" },
    { key: "numWeeks", label: "Number of Weeks", source: "the Weeks page" },
]
const mismatches = computed(() =>
    CHECKED_FIELDS.filter(({ key }) => {
        const value = expected.value?.[key] ?? null
        return value !== null && String(form.value?.[key] ?? "").trim() !== String(value)
    }),
)
const check = computed((): { type: "success" | "warning" | "info"; lines: string[] } | null => {
    if (checkFailed.value) return { type: "warning", lines: ["The CRNs and weeks could not be checked."] }
    const found = expected.value
    if (!found) return null
    const missing = CHECKED_FIELDS.filter(({ key }) => found[key] === null).map(
        ({ label, source }) => `${label}: nothing in ${source} to compare with.`,
    )
    if (mismatches.value.length) {
        const wrong = mismatches.value.map(({ key, label, source }) => `${label}: ${source} has ${found[key]}.`)
        return { type: "warning", lines: [...wrong, ...missing] }
    }
    if (missing.length) return { type: "info", lines: missing }
    return { type: "success", lines: ["The CRNs match Banner, and the number of weeks matches the Weeks page."] }
})

async function loadExpected(year: number | null) {
    expected.value = null
    checkFailed.value = false
    if (year === null) return
    const response = await YearSettingsService.getExpected(year)
    // Another year has started its own check
    if (selectedYear.value !== year) return
    expected.value = response.success ? response.result : null
    checkFailed.value = !response.success
}
watch(selectedYear, loadExpected, { immediate: true })

function applyExpected() {
    for (const { key } of mismatches.value) Object.assign(form.value!, { [key]: expected.value![key] })
    // The button goes away once nothing mismatches
    editCheckbox.value?.$el.focus()
}

function resetForm() {
    editingChecked.value = false
    const year = years.value.find((y) => y.gradYear === selectedYear.value)
    form.value = year ? toForm(year) : null
    setInitialState()
}
watch([selectedYear, years], resetForm, { immediate: true })

const startInput = useTemplateRef<{ focus: () => void }>("startInput")
async function openCreate() {
    creating.value = true
    await nextTick()
    startInput.value?.focus()
}

function clearCreate() {
    creating.value = false
    rolloverStart.value = ""
    rolloverEnd.value = ""
}

// The Create button takes the closed form's place, so it takes the focus too
async function closeCreate() {
    clearCreate()
    await nextTick()
    createButton.value?.$el.focus()
}

useConfirmDiscard(
    computed(() => !busy.value && (isDirty.value || !!rolloverStart.value || !!rolloverEnd.value)),
    () => {
        resetForm()
        clearCreate()
    },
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
            "This adds weeks, didactics and weekly preferences that cannot be removed here." +
            (isDirty.value ? " Unsaved changes to the settings below are lost." : ""),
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
    await closeCreate()
}

onMounted(loadYears)
</script>

<style scoped>
.text-width {
    max-width: 48rem;
}

/* The same width as a field-grid column, so the year lines up with the fields below it */
.year-select {
    width: 15rem;
}

.field-grid {
    display: grid;
    grid-template-columns: repeat(auto-fill, 15rem);
    gap: 0.5rem;
    align-items: start;
}

.new-row {
    grid-column-start: 1;
}

/* The height of a dense input, so the checkbox centers on the box and not on its error line */
.beside-input {
    min-height: 2.5rem;
}

fieldset {
    margin: 0 0 1.5rem;
    padding: 0;
    border: 0;
    min-width: 0;
}

legend {
    margin-bottom: 0.5rem;
    padding: 0;
    font-weight: 700;
}
</style>
