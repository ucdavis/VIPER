<template>
    <div class="q-pa-md">
        <h1>Weekly Preferences</h1>

        <StatusBanner
            v-if="error"
            type="error"
        >
            {{ error }}
        </StatusBanner>
        <StatusBanner
            v-if="lateSaveError"
            type="error"
        >
            {{ lateSaveError }}
        </StatusBanner>
        <StatusBanner
            v-if="rotationsError"
            type="error"
        >
            {{ rotationsError }}
        </StatusBanner>
        <YearErrorBanner :error="yearError" />

        <!-- Locked while weeks save: a year sharing those weeks could load their old values and save them back -->
        <div class="row q-gutter-md q-mb-md">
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
        </div>

        <div
            v-if="prefs"
            class="relative-position"
        >
            <!-- Blocks edits while a change is saving, so its response cannot overwrite them -->
            <q-inner-loading :showing="saving && !loading" />
            <div class="row items-center q-gutter-md q-mb-md">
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
                    label="Set Grade Mode"
                    :disable="!rotationGradeMode || rotationGradeMode === prefs.gradeMode"
                    aria-describedby="grade-mode-hint"
                    @click="setRotationGradeMode"
                />
                <span
                    id="grade-mode-hint"
                    class="text-grey"
                >
                    Choose another grade mode to change it. Blocks with their own grade mode keep it.
                </span>
            </div>

            <q-table
                ref="prefsTable"
                :rows="rows"
                :columns="columns"
                row-key="rotationWeeklyPrefId"
                :pagination="{ rowsPerPage: 0 }"
                hide-pagination
                dense
                flat
                bordered
                role="region"
                aria-label="Weekly preferences by week"
                :inert="pendingSaves > 0"
            >
                <template #body-cell-minStudents="props">
                    <q-td :props="props">
                        <q-input
                            v-model.number="props.row.minStudents"
                            type="number"
                            dense
                            outlined
                            class="number-input"
                            :error="invalidWeekIds.has(props.row.weekId)"
                            no-error-icon
                            :aria-label="`Week ${props.row.weekNum} minimum students`"
                        />
                    </q-td>
                </template>
                <template #body-cell-maxStudents="props">
                    <q-td :props="props">
                        <q-input
                            v-model.number="props.row.maxStudents"
                            type="number"
                            dense
                            outlined
                            class="number-input"
                            :error="invalidWeekIds.has(props.row.weekId)"
                            no-error-icon
                            :aria-label="`Week ${props.row.weekNum} maximum students`"
                        />
                    </q-td>
                </template>
                <template #body-cell-closed="props">
                    <q-td :props="props">
                        <q-checkbox
                            v-model="props.row.closed"
                            dense
                            :aria-label="`Week ${props.row.weekNum} closed`"
                        />
                    </q-td>
                </template>
                <template #body-cell-virtual="props">
                    <q-td :props="props">
                        <q-checkbox
                            v-model="props.row.virtual"
                            dense
                            :aria-label="`Week ${props.row.weekNum} virtual`"
                        />
                    </q-td>
                </template>
                <template #body-cell-gradeMode="props">
                    <q-td :props="props">
                        <q-select
                            v-if="props.row.startWeek"
                            :model-value="props.row.gradeModeLevel === 'week' ? props.row.gradeMode : null"
                            :options="BLOCK_OPTIONS"
                            emit-value
                            map-options
                            dense
                            options-dense
                            outlined
                            :aria-label="`Grade mode for the block starting week ${props.row.weekNum}`"
                            @update:model-value="(mode: GradeMode | null) => setBlockGradeMode(props.row.weekId, mode)"
                        />
                        <span
                            v-else
                            class="text-grey"
                        >
                            {{ gradeModeName(props.row.gradeMode) }}
                        </span>
                    </q-td>
                </template>
            </q-table>

            <q-btn
                color="primary"
                label="Save Weekly Preferences"
                class="q-mt-md"
                :loading="saving"
                :disable="pendingSaves > 0"
                @click="savePrefs"
            >
                <template #loading>
                    <q-spinner
                        size="1em"
                        class="q-mr-sm"
                    />
                    Save Weekly Preferences
                </template>
            </q-btn>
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
import type { QTableColumn } from "quasar"
import StatusBanner from "@/components/StatusBanner.vue"
import YearErrorBanner from "../components/YearErrorBanner.vue"
import { showStatusNotification } from "@/composables/status-notification"
import { useConfirmDiscard } from "../composables/use-confirm-discard"
import { useKeepFocus } from "../composables/use-keep-focus"
import { useYearContext } from "../composables/use-year-context"
import { GRADE_MODE_OPTIONS, gradeModeName } from "../constants/rotation-constants"
import { ManagementService } from "../services/management-service"
import type { GradeMode, ManagedRotation, RotationWeeklyPrefs, WeeklyPref } from "../types/management-types"

const BLOCK_OPTIONS: { label: string; value: GradeMode | null }[] = [
    { label: "Use rotation setting", value: null },
    ...GRADE_MODE_OPTIONS,
]
// Length of "YYYY-MM-DD"
const DATE_LENGTH = 10

const columns: QTableColumn<WeeklyPref>[] = [
    { name: "weekNum", label: "Week", field: "weekNum", align: "left" },
    { name: "dateStart", label: "Starts", field: (w) => w.dateStart.slice(0, DATE_LENGTH), align: "left" },
    { name: "minStudents", label: "Min", field: "minStudents", align: "left" },
    { name: "maxStudents", label: "Max", field: "maxStudents", align: "left" },
    { name: "closed", label: "Closed", field: "closed", align: "center" },
    { name: "virtual", label: "Virtual", field: "virtual", align: "center" },
    { name: "gradeMode", label: "Block Grade Mode", field: "gradeMode", align: "left" },
]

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
const prefsTable = useTemplateRef<{ $el: HTMLElement }>("prefsTable")
useKeepFocus(() => pendingSaves.value > 0)

const isInvalid = (w: WeeklyPref) =>
    !Number.isInteger(w.minStudents) || !Number.isInteger(w.maxStudents) || w.minStudents > w.maxStudents
const invalidWeekIds = computed(
    () => new Set(checkedSave.value ? rows.value.filter(isInvalid).map((w) => w.weekId) : []),
)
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
    if (message) lateSaveError.value = null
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
    const invalid = rows.value.filter(isInvalid).map((w) => w.weekNum)
    if (invalid.length) {
        checkedSave.value = true
        error.value = `Fix the minimum and maximum students for ${inflect("week", invalid.length)} ${invalid.join(", ")}: each needs a whole number, with the minimum no larger than the maximum.`
        // The message is at the top of a long table, far from this button
        await nextTick()
        prefsTable.value?.$el.querySelector<HTMLElement>("[aria-invalid='true']")?.focus()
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
.rotation-select {
    min-width: 20rem;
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
</style>
