<template>
    <div class="q-pa-md">
        <h1>Weekly Preferences</h1>

        <MessageBanner
            type="error"
            :messages="error"
        />
        <MessageBanner
            type="error"
            :messages="lateSaveError"
        />
        <MessageBanner
            type="error"
            :messages="rotationsError"
        />
        <YearErrorBanner :error="yearError" />

        <DefineSaveButton>
            <q-btn
                color="primary"
                label="Save"
                :loading="saving"
                :disable="pendingSaves > 0"
                @click="savePrefs"
            >
                <template #loading>
                    <q-spinner
                        size="1em"
                        class="q-mr-sm"
                    />
                    Save
                </template>
            </q-btn>
        </DefineSaveButton>

        <!-- Locked while weeks save: a year sharing those weeks could load their old values and save them back -->
        <div class="row items-center controls q-mb-md">
            <q-select
                :model-value="rotId"
                :disable="pendingSaves > 0"
                :options="filteredRotations"
                emit-value
                map-options
                use-input
                input-debounce="0"
                label="Rotation"
                dense
                options-dense
                outlined
                class="rotation-select"
                @filter="filterRotations"
                @update:model-value="setRotation"
            />
            <q-select
                :model-value="gradYear"
                :disable="pendingSaves > 0"
                :options="availableGradYears"
                label="Grad Year"
                dense
                options-dense
                outlined
                class="year-select"
                @update:model-value="setGradYear"
            />
            <!-- Also above the table: a year has up to 59 weeks -->
            <ReuseSaveButton v-if="prefs" />
        </div>

        <div
            v-if="prefs"
            class="relative-position"
        >
            <!-- Blocks edits while a change is saving, so its response cannot overwrite them -->
            <q-inner-loading :showing="saving && !loading" />
            <div class="row items-center controls q-mb-md">
                <q-select
                    ref="gradeSelect"
                    v-model="rotationGradeMode"
                    :disable="pendingSaves > 0"
                    :options="GRADE_MODE_OPTIONS"
                    emit-value
                    map-options
                    label="Rotation grade mode"
                    dense
                    options-dense
                    outlined
                    class="grade-select"
                />
                <q-btn
                    color="primary"
                    outline
                    no-caps
                    label="Set grade mode"
                    :disable="!rotationGradeMode || rotationGradeMode === prefs.gradeMode"
                    aria-describedby="grade-mode-hint"
                    @click="setRotationGradeMode"
                />
                <span
                    id="grade-mode-hint"
                    class="text-grey-8"
                >
                    Blocks with their own grade mode keep it.
                </span>
            </div>

            <MessageBanner
                type="warning"
                :messages="warnings"
                class="q-mb-md"
            />

            <div ref="prefsTable">
                <ManagementTable
                    :rows="rows"
                    :columns="columns"
                    row-key="rotationWeeklyPrefId"
                    role="region"
                    aria-label="Weekly preferences by week"
                    :inert="pendingSaves > 0"
                >
                    <template #cell-weekNum="{ row }">
                        <template v-if="$q.screen.lt.md">Week </template>{{ row.weekNum }}
                    </template>
                    <template #cell-students="{ row }">
                        <div class="row no-wrap items-center">
                            <q-input
                                v-model.number="row.minStudents"
                                type="number"
                                dense
                                outlined
                                hide-bottom-space
                                class="number-input"
                                :error="invalidWeekIds.has(row.weekId)"
                                no-error-icon
                                :aria-label="`Week ${row.weekNum} minimum students`"
                                :aria-describedby="studentsErrorId(row)"
                            />
                            <span
                                class="q-mx-xs"
                                aria-hidden="true"
                                >/</span
                            >
                            <q-input
                                v-model.number="row.maxStudents"
                                type="number"
                                dense
                                outlined
                                hide-bottom-space
                                class="number-input"
                                :error="invalidWeekIds.has(row.weekId)"
                                no-error-icon
                                :aria-label="`Week ${row.weekNum} maximum students`"
                                :aria-describedby="studentsErrorId(row)"
                            />
                        </div>
                        <div
                            v-if="invalidWeekIds.has(row.weekId)"
                            :id="studentsErrorId(row)"
                            class="text-negative text-caption"
                        >
                            0 to 99, min no larger than max
                        </div>
                    </template>
                    <template #cell-closed="{ row }">
                        <q-checkbox
                            v-model="row.closed"
                            dense
                            :aria-label="`Week ${row.weekNum} closed`"
                        />
                    </template>
                    <template #cell-virtual="{ row }">
                        <q-checkbox
                            v-model="row.virtual"
                            dense
                            :aria-label="`Week ${row.weekNum} virtual`"
                        />
                    </template>
                    <template #cell-gradeMode="{ row }">
                        <q-select
                            v-if="row.startWeek"
                            :model-value="row.gradeModeLevel === 'week' ? row.gradeMode : null"
                            :options="BLOCK_OPTIONS"
                            emit-value
                            map-options
                            dense
                            options-dense
                            outlined
                            class="block-select"
                            :aria-label="`Grade mode for the block starting week ${row.weekNum}`"
                            @update:model-value="(mode: GradeMode | null) => setBlockGradeMode(row.weekId, mode)"
                        />
                        <span
                            v-else
                            class="text-grey-8"
                        >
                            {{ gradeModeName(row.gradeMode) }}
                        </span>
                    </template>
                </ManagementTable>
            </div>

            <ReuseSaveButton class="q-mt-md" />
        </div>
        <p
            v-else-if="emptyMessage"
            role="status"
        >
            {{ emptyMessage }}
        </p>
    </div>
</template>

<script setup lang="ts">
import { computed, nextTick, onMounted, ref, useTemplateRef, watch } from "vue"
import { inflect } from "inflection"
import { useRoute, useRouter } from "vue-router"
import { createReusableTemplate } from "@vueuse/core"
import type { QTableColumn } from "quasar"
import { useDateFunctions } from "@/composables/DateFunctions"
import ManagementTable from "../components/ManagementTable.vue"
import MessageBanner from "../components/MessageBanner.vue"
import YearErrorBanner from "../components/YearErrorBanner.vue"
import { showStatusNotification } from "@/composables/status-notification"
import { useConfirmDiscard } from "../composables/use-confirm-discard"
import { useKeepFocus } from "../composables/use-keep-focus"
import { useYearContext } from "../composables/use-year-context"
import { GRADE_MODE_OPTIONS, gradeModeName } from "../constants/rotation-constants"
import { ManagementService } from "../services/management-service"
import { isInvalidWeek, weeklyPrefWarnings } from "../utils/weekly-pref-checks"
import type { GradeMode, ManagedRotation, RotationWeeklyPrefs, WeeklyPref } from "../types/management-types"

const BLOCK_OPTIONS: { label: string; value: GradeMode | null }[] = [
    { label: "Use rotation setting", value: null },
    ...GRADE_MODE_OPTIONS,
]
// A blank field leaves its line off the card, so the columns drawn by a slot use the week number
const columns: QTableColumn<WeeklyPref>[] = [
    { name: "weekNum", label: "Week", field: "weekNum", align: "left" },
    { name: "dateStart", label: "Start", field: (w) => formatDate(w.dateStart), align: "left" },
    { name: "dateEnd", label: "End", field: (w) => formatDate(w.dateEnd), align: "left" },
    { name: "students", label: "Students (min / max)", field: "weekNum", align: "left" },
    { name: "closed", label: "Closed", field: "weekNum", align: "center" },
    { name: "virtual", label: "Virtual", field: "weekNum", align: "center" },
    { name: "gradeMode", label: "Grade mode", field: "weekNum", align: "left" },
]

const [DefineSaveButton, ReuseSaveButton] = createReusableTemplate()
const { formatDate } = useDateFunctions()
const route = useRoute()
const router = useRouter()
const { gradYear, availableGradYears, setGradYear, error: yearError } = useYearContext()

const rotations = ref<ManagedRotation[]>([])
const filteredRotations = ref<{ label: string; value: number }[]>([])
const prefs = ref<RotationWeeklyPrefs | null>(null)
const rows = ref<WeeklyPref[]>([])
const rotationGradeMode = ref<GradeMode | null>(null)
const loading = ref(false)
const saving = ref(false)
// Saves still running, which a load cannot clear as it does saving. The overlay stops the mouse; inert stops the keyboard until the last one ends
const pendingSaves = ref(0)
const error = ref<string | null>(null)
// Kept apart from error, which the newer request clears
const lateSaveError = ref<string | null>(null)
const rotationsError = ref<string | null>(null)
// Set by a save the checks stopped, so the weeks to fix stay marked until they are fixed
const checkedSave = ref(false)
const gradeSelect = useTemplateRef<{ focus: () => void }>("gradeSelect")
const prefsTable = useTemplateRef<HTMLElement>("prefsTable")
useKeepFocus(() => pendingSaves.value > 0)

const invalidWeekIds = computed(
    () => new Set(checkedSave.value ? rows.value.filter(isInvalidWeek).map((w) => w.weekId) : []),
)
const studentsErrorId = (week: WeeklyPref) =>
    invalidWeekIds.value.has(week.weekId) ? `week-${week.weekId}-students-error` : undefined
const warnings = computed(() => (prefs.value ? weeklyPrefWarnings(rows.value, prefs.value.serviceLimits) : []))
const emptyMessage = computed(() => {
    if (loading.value) return "Loading weekly preferences..."
    if (!rotId.value) return "Choose a rotation to see its weekly preferences."
    if (gradYear.value === null || error.value) return null
    return `This rotation has no weekly preferences for ${gradYear.value}.`
})

const rotId = computed(() => {
    const value = Number(route.query.rotation)
    return Number.isInteger(value) && value > 0 ? value : null
})
const rotationOptions = computed(() =>
    rotations.value
        .filter((r) => r.active || r.rotId === rotId.value)
        .map((r) => ({ label: `${r.name} (${r.abbreviation})`, value: r.rotId })),
)

function filterRotations(text: string, update: (fn: () => void) => void) {
    update(() => {
        const needle = text.toLowerCase()
        filteredRotations.value = rotationOptions.value.filter((o) => o.label.toLowerCase().includes(needle))
    })
}

function setRotation(value: number) {
    void router.replace({ query: { ...route.query, rotation: String(value) } })
}

function show(result: RotationWeeklyPrefs, gradeModesOnly = false) {
    prefs.value = result.weeks.length ? result : null
    // A grade mode change keeps any unsaved min, max, closed and virtual edits
    const edited = new Map(rows.value.map((w) => [w.rotationWeeklyPrefId, w]))
    rows.value = result.weeks.map((w) => {
        const row = gradeModesOnly ? edited.get(w.rotationWeeklyPrefId) : undefined
        return row ? { ...row, gradeMode: w.gradeMode, gradeModeLevel: w.gradeModeLevel } : { ...w }
    })
    rotationGradeMode.value = result.gradeMode
}

// show() leaves the saved weeks in prefs and copies them into the rows
const hasUnsaved = computed(
    () =>
        prefs.value !== null &&
        pendingSaves.value === 0 &&
        (rotationGradeMode.value !== prefs.value.gradeMode ||
            JSON.stringify(rows.value) !== JSON.stringify(prefs.value.weeks)),
)
useConfirmDiscard(hasUnsaved, () => {
    if (prefs.value) show(prefs.value)
})

type PrefsResponse = { success: boolean; result: RotationWeeklyPrefs; errors: string[] }

// A save still reports its result after the user has moved on to another rotation or year
function reportLateSave(
    response: PrefsResponse,
    message: string,
    rotation: number,
    year: number,
    gradeModesOnly: boolean,
) {
    if (!response.success) {
        const name = rotations.value.find((r) => r.rotId === rotation)?.name ?? "the rotation"
        const reason = response.errors.join(" ") || "The change could not be saved."
        lateSaveError.value = `${name}, ${year}: ${reason}`
        return
    }
    showStatusNotification(message)
    // Back on the same rotation and year, whose reload may have read the values from before the save
    if (rotId.value === rotation && gradYear.value === year) void loadPrefs(gradeModesOnly)
}

let latestRequestId = 0

// Runs one request for the selected rotation and year; a response is not shown once a newer request starts.
// Returns false only then. Saves pass a message
async function run(
    request: (rotation: number, year: number) => Promise<PrefsResponse>,
    message?: string,
    gradeModesOnly = false,
) {
    const requestId = ++latestRequestId
    const rotation = rotId.value
    const year = gradYear.value
    if (!rotation || year === null) {
        saving.value = false
        return true
    }
    saving.value = true
    if (message) {
        // Cleared first, so the same error twice scrolls into view twice
        error.value = null
        lateSaveError.value = null
    }
    const response = await request(rotation, year)
    if (requestId !== latestRequestId) {
        if (message) reportLateSave(response, message, rotation, year, gradeModesOnly)
        return false
    }
    saving.value = false
    if (!response.success) {
        error.value = response.errors.join(" ") || "The change could not be saved."
        return true
    }
    error.value = null
    show(response.result, gradeModesOnly)
    if (message) showStatusNotification(message)
    return true
}

async function loadPrefs(gradeModesOnly = false) {
    prefs.value = null
    checkedSave.value = false
    loading.value = true
    // A superseded load leaves the spinner to the newer one
    if (await run((rotation, year) => ManagementService.getWeeklyPrefs(rotation, year), undefined, gradeModesOnly)) {
        loading.value = false
    }
}

async function savePrefs() {
    if (!rotId.value || gradYear.value === null || pendingSaves.value > 0) return
    const invalid = rows.value.filter(isInvalidWeek).map((w) => w.weekNum)
    if (invalid.length) {
        checkedSave.value = true
        error.value = `Fix the minimum and maximum students for ${inflect("week", invalid.length)} ${invalid.join(", ")}: each needs a whole number from 0 to 99, with the minimum no larger than the maximum.`
        // The message is at the top of a long table; the week to fix has its own
        await nextTick()
        prefsTable.value?.querySelector<HTMLElement>("[aria-invalid='true']")?.focus()
        return
    }
    const weeks = rows.value.map(({ rotationWeeklyPrefId, minStudents, maxStudents, closed, virtual }) => ({
        rotationWeeklyPrefId,
        minStudents,
        maxStudents,
        closed,
        virtual,
    }))
    pendingSaves.value++
    await run(
        (rotation, year) => ManagementService.updateWeeklyPrefs(rotation, year, weeks),
        "Saved weekly preferences.",
    )
    pendingSaves.value--
}

async function setRotationGradeMode() {
    const mode = rotationGradeMode.value
    // The overlay does not stop the keyboard, and a second change could save first
    if (!mode || saving.value || pendingSaves.value > 0) return
    pendingSaves.value++
    await run(
        (rotation, year) => ManagementService.setRotationGradeMode(rotation, year, mode),
        "Saved the rotation grade mode.",
        true,
    )
    pendingSaves.value--
    // The button disables itself once the mode is set, which would drop focus
    if (rotationGradeMode.value === prefs.value?.gradeMode) gradeSelect.value?.focus()
}

async function setBlockGradeMode(startWeekId: number, mode: GradeMode | null) {
    if (saving.value || pendingSaves.value > 0) return
    pendingSaves.value++
    await run(
        (rotation, year) => ManagementService.setBlockGradeMode(rotation, year, startWeekId, mode),
        "Saved the block grade mode.",
        true,
    )
    pendingSaves.value--
}

watch([rotId, gradYear], () => loadPrefs(), { immediate: true })

async function loadRotations() {
    const response = await ManagementService.getRotations()
    rotations.value = response.success ? response.result : []
    filteredRotations.value = rotationOptions.value
    rotationsError.value = response.success ? null : response.errors.join(" ")
}

onMounted(loadRotations)
</script>

<style scoped>
.controls {
    gap: 1rem;
}

.rotation-select {
    width: 20rem;
    max-width: 100%;
}

.year-select {
    width: 10rem;
}

.grade-select {
    min-width: 14rem;
}

.number-input {
    width: 4rem;
}

.block-select {
    min-width: 13rem;
}

@media (width <= 599.98px) {
    .block-select {
        min-width: 0;
    }
}
</style>
