<template>
    <section aria-labelledby="didactics-heading">
        <div class="row items-center section-header q-mb-sm">
            <h2 id="didactics-heading">Didactics for {{ gradYear }}</h2>
            <q-btn
                ref="addButton"
                dense
                no-caps
                padding="xs sm"
                color="positive"
                icon="add"
                label="Add Didactic"
                :disable="loading"
                @click="startEdit(null)"
            />
        </div>
        <StatusBanner
            v-if="allErrors && !editing"
            type="error"
        >
            {{ allErrors }}
        </StatusBanner>
        <q-table
            :rows="didactics"
            :columns="columns"
            row-key="didacticId"
            :loading="loading"
            :no-data-label="listFailed ? 'The didactics could not be loaded.' : 'This grad year has no didactics.'"
            :pagination="{ rowsPerPage: 0 }"
            hide-pagination
            dense
            flat
            bordered
        >
            <template #body-cell-name="cell">
                <q-td :props="cell">
                    <q-btn
                        flat
                        dense
                        no-caps
                        no-wrap
                        color="primary"
                        :aria-label="`Edit ${cell.row.name}`"
                        @click="startEdit(cell.row)"
                    >
                        <q-icon
                            name="edit"
                            size="1em"
                            class="q-mr-xs"
                        />
                        {{ cell.row.name }}
                    </q-btn>
                </q-td>
            </template>
        </q-table>

        <ManagementDialog
            v-model="editing"
            :title="editingDidactic?.name ?? 'New Didactic'"
            :form="form"
            :is-edit="editingDidactic !== null"
            :saving="saving"
            :error="allErrors"
            :return-focus="addButton"
            @submit="save"
        >
            <div class="compact-form row q-col-gutter-sm">
                <q-input
                    v-model="form.name"
                    label="Name *"
                    maxlength="100"
                    dense
                    outlined
                    class="col-12"
                    :rules="[required]"
                />
                <q-select
                    v-model="form.didacticType"
                    :options="TYPE_OPTIONS"
                    emit-value
                    map-options
                    label="Type *"
                    dense
                    options-dense
                    outlined
                    class="col-12 col-sm-6"
                    :rules="[required]"
                />
                <q-input
                    v-model="form.courseNum"
                    label="Course Number *"
                    maxlength="4"
                    dense
                    outlined
                    class="col-6 col-sm-3"
                    :rules="[required]"
                />
                <q-input
                    v-model.number="form.numWeeks"
                    type="number"
                    label="Weeks *"
                    dense
                    outlined
                    class="col-6 col-sm-3"
                    :rules="[required, (v: number) => (v >= 0 && v <= 99) || 'Enter 0 to 99']"
                />
                <q-select
                    v-model="form.startWeekId"
                    :options="weekOptions"
                    emit-value
                    map-options
                    label="Start Week *"
                    dense
                    options-dense
                    outlined
                    class="col-12 col-sm-6"
                    :rules="[required]"
                />
                <q-select
                    v-model="form.endWeekId"
                    :options="weekOptions"
                    emit-value
                    map-options
                    label="End Week *"
                    dense
                    options-dense
                    outlined
                    class="col-12 col-sm-6"
                    :rules="[required]"
                />
                <q-select
                    v-model="form.requires"
                    :options="emphasisTypes"
                    clearable
                    label="Requires Type"
                    dense
                    options-dense
                    outlined
                    class="col-12 col-sm-6"
                />
                <q-select
                    v-model="form.requiresPrimaryEmphasis"
                    :options="primaryEmphases"
                    option-label="name"
                    option-value="abbreviation"
                    emit-value
                    map-options
                    clearable
                    label="Requires Emphasis"
                    dense
                    options-dense
                    outlined
                    class="col-12 col-sm-6"
                />
                <q-select
                    v-model="form.forcesClinicalEmphasisId"
                    :options="clinicalEmphases"
                    option-label="name"
                    option-value="clinicalEmphasisId"
                    emit-value
                    map-options
                    clearable
                    label="Forces Clinical Emphasis"
                    dense
                    options-dense
                    outlined
                    class="col-12"
                />
            </div>
            <template #actions>
                <q-btn
                    v-if="editingDidactic"
                    flat
                    color="negative"
                    label="Delete"
                    :disable="editingDidactic.studentCount > 0 || saving"
                    :aria-describedby="editingDidactic.studentCount > 0 ? 'didactic-in-use' : undefined"
                    @click="remove"
                />
                <span
                    v-if="editingDidactic?.studentCount"
                    id="didactic-in-use"
                    class="text-grey"
                >
                    Chosen by {{ editingDidactic.studentCount }} {{ inflect("student", editingDidactic.studentCount) }}.
                </span>
                <q-space />
            </template>
        </ManagementDialog>
    </section>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, useTemplateRef } from "vue"
import type { QTableColumn } from "quasar"
import { inflect } from "inflection"
import "@/styles/compact-form.css"
import StatusBanner from "@/components/StatusBanner.vue"
import { showStatusNotification } from "@/composables/status-notification"
import { useConfirmDialog } from "@/composables/use-confirm-dialog"
import ManagementDialog from "./ManagementDialog.vue"
import { DidacticService } from "../services/didactic-service"
import { ManagementService } from "../services/management-service"
import { YearSettingsService } from "../services/year-settings-service"
import { required } from "../utils/form-rules"
import { toWeekOptions } from "../utils/week-options"
import type {
    ClinicalEmphasis,
    Didactic,
    DidacticSettings,
    ManagedWeek,
    PrimaryEmphasis,
} from "../types/management-types"

const TYPE_OPTIONS = [
    { label: "Block", value: "B" },
    { label: "Secondary Emphasis", value: "SE" },
]
const EMPTY: DidacticSettings = {
    name: "",
    courseNum: null,
    didacticType: "B",
    numWeeks: null,
    startWeekId: null,
    endWeekId: null,
    requires: null,
    requiresPrimaryEmphasis: null,
    forcesClinicalEmphasisId: null,
}

/** The page keys this component by grad year, so a new year starts it over */
const props = defineProps<{ gradYear: number }>()
const { confirmAction } = useConfirmDialog()

const didactics = ref<Didactic[]>([])
const weeks = ref<ManagedWeek[]>([])
const primaryEmphases = ref<PrimaryEmphasis[]>([])
const clinicalEmphases = ref<ClinicalEmphasis[]>([])
const loading = ref(true)
const saving = ref(false)
const error = ref<string | null>(null)
// Kept apart from error, which opening the editor clears
const listFailed = ref(false)
// Kept apart, so opening the editor does not hide why its choices are missing
const lookupError = ref<string | null>(null)
const allErrors = computed(() => [lookupError.value, error.value].filter(Boolean).join(" ") || null)
const editing = ref(false)
const editingDidactic = ref<Didactic | null>(null)
const form = ref<DidacticSettings>({ ...EMPTY })
const addButton = useTemplateRef<{ $el: HTMLElement }>("addButton")

const weekOptions = computed(() => toWeekOptions(weeks.value))
const emphasisTypes = computed(() => [...new Set(primaryEmphases.value.map((e) => e.emphasisType).filter(Boolean))])
const typeNames = new Map(TYPE_OPTIONS.map((o) => [o.value, o.label]))
const weekNums = computed(() => new Map(weeks.value.map((w) => [w.weekId, w.weekNum])))
const primaryNames = computed(() => new Map(primaryEmphases.value.map((e) => [e.abbreviation, e.name])))
const clinicalNames = computed(() => new Map(clinicalEmphases.value.map((e) => [e.clinicalEmphasisId, e.name])))
const weekNum = (id: number | null) => weekNums.value.get(id ?? 0) ?? "?"

const columns: QTableColumn<Didactic>[] = [
    { name: "name", label: "Didactic", field: "name", align: "left" },
    {
        name: "type",
        label: "Type",
        field: (d) => typeNames.get(d.didacticType ?? "") ?? d.didacticType,
        align: "left",
    },
    { name: "courseNum", label: "Course", field: "courseNum", align: "left" },
    {
        name: "dates",
        label: "Dates",
        field: (d) => `Weeks ${weekNum(d.startWeekId)} - ${weekNum(d.endWeekId)}`,
        align: "left",
    },
    { name: "numWeeks", label: "Weeks", field: "numWeeks" },
    {
        name: "requires",
        label: "Requires",
        field: (d) =>
            [d.requires, primaryNames.value.get(d.requiresPrimaryEmphasis ?? "") ?? d.requiresPrimaryEmphasis]
                .filter(Boolean)
                .join(", "),
        align: "left",
    },
    {
        name: "forcesClinicalEmphasisId",
        label: "Forces Clinical",
        field: (d) => clinicalNames.value.get(d.forcesClinicalEmphasisId ?? 0) ?? d.forcesClinicalEmphasisId,
        align: "left",
    },
    { name: "studentCount", label: "Students", field: "studentCount" },
]

async function loadAll() {
    const [didacticResponse, weekResponse, primaryResponse, clinicalResponse] = await Promise.all([
        DidacticService.getDidactics(props.gradYear),
        YearSettingsService.getWeeks(props.gradYear),
        DidacticService.getPrimaryEmphases(),
        ManagementService.getEmphases(),
    ])
    listFailed.value = !didacticResponse.success
    didactics.value = didacticResponse.success ? didacticResponse.result : []
    weeks.value = weekResponse.success ? weekResponse.result : []
    primaryEmphases.value = primaryResponse.success ? primaryResponse.result : []
    clinicalEmphases.value = clinicalResponse.success ? clinicalResponse.result : []
    error.value = didacticResponse.errors.join(" ") || null
    lookupError.value = [weekResponse, primaryResponse, clinicalResponse].flatMap((r) => r.errors).join(" ") || null
    loading.value = false
}

function startEdit(didactic: Didactic | null) {
    editingDidactic.value = didactic
    if (didactic) {
        const { didacticId: _id, studentCount: _count, ...settings } = didactic
        form.value = settings
    } else {
        form.value = { ...EMPTY }
    }
    error.value = null
    editing.value = true
}

// The dialog stays busy until the list is reloaded, so it cannot reopen on the old values
async function finish(message: string, changed: Didactic[]) {
    showStatusNotification(message)
    const response = await DidacticService.getDidactics(props.gradYear)
    // The change is already stored, so a failed reload still shows it
    didactics.value = response.success ? response.result : changed
    if (response.success) listFailed.value = false
    error.value = response.errors.join(" ") || null
    saving.value = false
    editing.value = false
}

async function save() {
    saving.value = true
    const id = editingDidactic.value?.didacticId ?? null
    const response = await DidacticService.saveDidactic(props.gradYear, id, form.value)
    if (!response.success) {
        saving.value = false
        error.value = response.errors.join(" ") || "The didactic could not be saved."
        return
    }
    const saved = response.result
    await finish(
        `Saved ${saved.name}.`,
        id === null ? [...didactics.value, saved] : didactics.value.map((d) => (d.didacticId === id ? saved : d)),
    )
}

async function remove() {
    const didactic = editingDidactic.value
    if (!didactic) return
    const confirmed = await confirmAction({
        title: `Delete ${didactic.name}?`,
        message: `It is removed from ${props.gradYear} only. This cannot be undone.`,
        okLabel: "Delete",
        okColor: "negative",
    })
    if (!confirmed) return
    saving.value = true
    const response = await DidacticService.deleteDidactic(props.gradYear, didactic.didacticId)
    if (!response.success) {
        saving.value = false
        error.value = response.errors.join(" ") || "The didactic could not be deleted."
        return
    }
    await finish(
        `Deleted ${didactic.name}.`,
        didactics.value.filter((d) => d.didacticId !== didactic.didacticId),
    )
}

onMounted(loadAll)
</script>

<style scoped>
/* The global heading margins override Quasar's gutter classes */
.section-header {
    gap: 1rem;
}

.section-header h2 {
    margin: 0;
}
</style>
