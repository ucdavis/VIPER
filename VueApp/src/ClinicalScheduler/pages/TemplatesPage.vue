<template>
    <div class="q-pa-md">
        <h1>Email Templates</h1>

        <StatusBanner
            v-if="allErrors"
            type="error"
        >
            {{ allErrors }}
        </StatusBanner>
        <StatusBanner
            v-for="conflict in roleConflicts"
            :key="conflict.use"
            type="warning"
        >
            {{ conflict.labels.join(", ") }} are each set for {{ conflict.use }}. Save the one to keep to clear it on
            the others.
        </StatusBanner>

        <div class="row q-col-gutter-lg">
            <div class="col-12 col-md-8 relative-position">
                <!-- Blocks selection and edits while a request runs, so its reload cannot discard them.
                     The overlay stops the mouse; inert stops the keyboard -->
                <q-inner-loading :showing="saving" />
                <q-select
                    ref="templateSelect"
                    :model-value="selectedId"
                    :inert="saving"
                    :options="templateOptions"
                    emit-value
                    map-options
                    label="Template"
                    dense
                    options-dense
                    outlined
                    class="q-mb-md"
                    @update:model-value="select"
                />

                <q-form
                    v-if="form"
                    :inert="saving"
                    class="q-gutter-sm"
                    @submit="save"
                >
                    <q-input
                        v-model="form.label"
                        label="Label *"
                        maxlength="50"
                        dense
                        outlined
                        :rules="[required]"
                    />
                    <div class="row q-col-gutter-sm">
                        <q-input
                            v-model="form.fromName"
                            label="From Name *"
                            maxlength="250"
                            dense
                            outlined
                            class="col-12 col-sm-6"
                            :rules="[required]"
                        />
                        <q-input
                            v-model="form.fromEmail"
                            type="email"
                            label="From Email *"
                            maxlength="250"
                            dense
                            outlined
                            class="col-12 col-sm-6"
                            :rules="[required]"
                        />
                    </div>
                    <TemplateBodyField
                        v-model="form.text"
                        :html="form.html"
                        :error="bodyError"
                    />
                    <div class="column">
                        <q-checkbox
                            :model-value="form.html"
                            label="Body is HTML"
                            @update:model-value="setHtml"
                        />
                        <q-checkbox
                            v-model="form.isDefault"
                            label="Use for scheduled evaluation request emails (clears it on other templates)"
                        />
                        <q-checkbox
                            v-model="form.externshipLetter"
                            label="Use for scheduled externship welcome letters (clears it on other templates)"
                        />
                    </div>
                    <p
                        v-if="selected"
                        class="text-grey"
                    >
                        Last changed {{ selected.modified.slice(0, 10) }} by {{ selected.modifiedBy }}
                    </p>
                    <div class="row q-gutter-sm">
                        <q-btn
                            type="submit"
                            color="primary"
                            label="Save"
                            :loading="saving"
                        >
                            <template #loading>
                                <q-spinner
                                    size="1em"
                                    class="q-mr-sm"
                                />
                                Save
                            </template>
                        </q-btn>
                        <q-btn
                            v-if="selected"
                            flat
                            color="negative"
                            label="Delete"
                            :disable="inUse"
                            :aria-describedby="inUse ? 'template-in-use' : undefined"
                            @click="remove"
                        />
                        <span
                            v-if="inUse"
                            id="template-in-use"
                            class="text-grey self-center"
                        >
                            Templates used for scheduled emails cannot be deleted.
                        </span>
                    </div>
                </q-form>

                <template v-if="form && !form.html && form.text">
                    <h2>Preview</h2>
                    <q-card
                        flat
                        bordered
                    >
                        <q-card-section class="template-preview">{{ form.text }}</q-card-section>
                    </q-card>
                </template>
            </div>

            <div class="col-12 col-md-4">
                <q-card
                    flat
                    bordered
                >
                    <q-card-section>
                        <h2>Merge fields</h2>
                        <p>These are replaced when the email is sent:</p>
                        <dl>
                            <template
                                v-for="field in MERGE_FIELDS"
                                :key="field.token"
                            >
                                <dt><code>{{ field.token }}</code></dt>
                                <dd>{{ field.meaning }}</dd>
                            </template>
                        </dl>
                    </q-card-section>
                </q-card>
            </div>
        </div>
    </div>
</template>

<script setup lang="ts">
import { computed, nextTick, onMounted, ref, useTemplateRef, watch } from "vue"
import { useRoute, useRouter } from "vue-router"
import StatusBanner from "@/components/StatusBanner.vue"
import TemplateBodyField from "../components/TemplateBodyField.vue"
import { showStatusNotification } from "@/composables/status-notification"
import { useConfirmDialog } from "@/composables/use-confirm-dialog"
import { useUnsavedChanges } from "@/composables/use-unsaved-changes"
import { useConfirmDiscard } from "../composables/use-confirm-discard"
import { useKeepFocus } from "../composables/use-keep-focus"
import { ManagementService } from "../services/management-service"
import { required } from "../utils/form-rules"
import { htmlText, plainTextToHtml } from "../utils/template-body"
import type { EmailTemplate, EmailTemplateSettings } from "../types/management-types"

// The tokens ColdFusion's external.cfc getEmailArguments replaces
const MERGE_FIELDS = [
    { token: "%student%", meaning: "Student name" },
    { token: "%name%", meaning: "Evaluator name" },
    { token: "%rotation%", meaning: "Rotation" },
    { token: "%daterange%", meaning: "Rotation dates" },
    { token: "%date%", meaning: "Today's date" },
    { token: "%url%", meaning: "Link to the evaluation form" },
    { token: "%practiceName%", meaning: "Practice name" },
    { token: "%practiceEditUrl%", meaning: "Link for the practice to update its details" },
]
const NEW_TEMPLATE = 0
const EMPTY: EmailTemplateSettings = {
    label: "",
    text: "",
    fromEmail: "",
    fromName: "",
    isDefault: false,
    externshipLetter: false,
    html: false,
}

const route = useRoute()
const router = useRouter()
const { confirmAction } = useConfirmDialog()

const templates = ref<EmailTemplate[]>([])
const form = ref<EmailTemplateSettings | null>(null)
const error = ref<string | null>(null)
// Kept apart from error, so a list load cannot clear a save failure
const loadError = ref<string | null>(null)
// Two saves at the same moment can each mark a different template; rare, so warned, not prevented
const roleConflicts = computed(() =>
    (
        [
            ["isDefault", "scheduled evaluation request emails"],
            ["externshipLetter", "scheduled externship welcome letters"],
        ] as const
    )
        .map(([role, use]) => ({ use, labels: templates.value.filter((t) => t[role]).map((t) => t.label) }))
        .filter((conflict) => conflict.labels.length > 1),
)
const allErrors = computed(() => [loadError.value, error.value].filter(Boolean).join(" ") || null)
const saving = ref(false)
// The form is inert while a request runs, which drops focus from its buttons
useKeepFocus(saving)
const { isDirty, setInitialState } = useUnsavedChanges(computed(() => form.value ?? {}))
useConfirmDiscard(
    computed(() => isDirty.value && !saving.value),
    () => resetForm(),
)
// Set by a save stopped for an empty HTML body; the editor has no field rule to show it
const checkedBody = ref(false)
const templateSelect = useTemplateRef<{ focus: () => void }>("templateSelect")

const selectedId = computed(() => {
    const value = Number(route.query.template)
    return Number.isInteger(value) && value > 0 ? value : NEW_TEMPLATE
})
const selected = computed(() => templates.value.find((t) => t.templateId === selectedId.value) ?? null)
const inUse = computed(() => !!selected.value && (selected.value.isDefault || selected.value.externshipLetter))
const bodyError = computed(() =>
    checkedBody.value && form.value?.html && !htmlText(form.value.text).trim() ? "Enter a body." : null,
)

const templateOptions = computed(() => [
    { label: "Create new template", value: NEW_TEMPLATE },
    ...templates.value.map((t) => ({
        label: [t.label, t.isDefault ? "(evaluations)" : "", t.externshipLetter ? "(welcome letters)" : ""]
            .filter(Boolean)
            .join(" "),
        value: t.templateId,
    })),
])

// Set when an HTML body is switched to plain text, so switching back keeps its markup as HTML
let plainTextIsHtmlSource = false

const NOT_FOUND = "This template could not be found. Choose another template."

function resetForm() {
    plainTextIsHtmlSource = false
    checkedBody.value = false
    if (selectedId.value !== NEW_TEMPLATE && !selected.value) {
        // A blank form here would save as a new template
        form.value = null
        setInitialState()
        error.value = NOT_FOUND
        return
    }
    // A list that arrived late can hold the template reported missing
    if (error.value === NOT_FOUND) error.value = null
    if (selected.value) {
        const { templateId: _id, modified: _at, modifiedBy: _by, ...settings } = selected.value
        form.value = settings
    } else {
        form.value = { ...EMPTY }
    }
    setInitialState()
}

async function select(templateId: number) {
    const query = { ...route.query, template: templateId === NEW_TEMPLATE ? undefined : String(templateId) }
    await router.replace({ query })
}

// Counts changes of template, so a request that finishes later leaves a newer choice and its edits alone
let selection = 0

// Any change of template, including back and forward, starts from that template's saved settings
watch(selectedId, () => {
    selection++
    error.value = null
    resetForm()
})

let latestLoadId = 0
async function load(since = selection) {
    const loadId = ++latestLoadId
    const response = await ManagementService.getTemplates()
    // A newer load has a fresher list
    if (loadId !== latestLoadId) return
    if (!response.success) {
        // Keeps the list, so the open template is still an edit and not a new one
        loadError.value = response.errors.join(" ") || "The templates could not be loaded."
        return
    }
    templates.value = response.result
    loadError.value = null
    // A template deleted elsewhere loses its form, so a save cannot recreate it
    const gone = selectedId.value !== NEW_TEMPLATE && !selected.value
    if (since === selection || !form.value || gone) resetForm()
    else syncOpenRoles()
}

// The server moves each role to the saved template, so a failed reload must not keep the old holder
function keepSaved(saved: EmailTemplate) {
    const others = templates.value
        .filter((t) => t.templateId !== saved.templateId)
        .map((t) => ({
            ...t,
            isDefault: t.isDefault && !saved.isDefault,
            externshipLetter: t.externshipLetter && !saved.externshipLetter,
        }))
    templates.value = [...others, saved]
}

// A form opened during a save copied the roles before they moved
function syncOpenRoles() {
    if (!form.value || !selected.value) return
    form.value.isDefault = selected.value.isDefault
    form.value.externshipLetter = selected.value.externshipLetter
    setInitialState()
}

// The saved template reopened by Back and Forward during the save holds the values from before it
function syncOpenForm(saved: EmailTemplate) {
    if (selectedId.value === saved.templateId) resetForm()
    else syncOpenRoles()
}

// Plain text keeps its line breaks in the editor; HTML going back to plain text is left as source, losing nothing
function setHtml(html: boolean) {
    if (!form.value) return
    if (html && !plainTextIsHtmlSource) form.value.text = plainTextToHtml(form.value.text)
    plainTextIsHtmlSource = !html
    form.value.html = html
}

async function save() {
    if (!form.value) return
    // The editor has no field rule, so an empty HTML body is caught here
    checkedBody.value = true
    if (bodyError.value) return
    saving.value = true
    const since = selection
    const response = await ManagementService.saveTemplate(selected.value?.templateId ?? null, form.value)
    if (!response.success) {
        saving.value = false
        error.value = response.errors.join(" ") || "The template could not be saved."
        return
    }
    const saved = response.result
    // A list request started before the save would drop the saved template
    latestLoadId++
    keepSaved(saved)
    error.value = null
    if (since === selection) setInitialState()
    else syncOpenForm(saved)
    showStatusNotification(`Saved ${saved.label}.`)
    if (since === selection) await select(saved.templateId)
    await load(since)
    saving.value = false
}

async function remove() {
    const template = selected.value
    if (!template) return
    const since = selection
    const confirmed = await confirmAction({
        title: `Delete ${template.label}?`,
        message: "This cannot be undone.",
        okLabel: "Delete",
        okColor: "negative",
    })
    if (!confirmed) return
    saving.value = true
    const response = await ManagementService.deleteTemplate(template.templateId)
    if (!response.success) {
        saving.value = false
        error.value = response.errors.join(" ") || "The template could not be deleted."
        return
    }
    templates.value = templates.value.filter((t) => t.templateId !== template.templateId)
    error.value = null
    showStatusNotification(`Deleted ${template.label}.`)
    // Back and Forward can reopen the deleted template during the request, and its form would save as a new one
    if (since === selection || selectedId.value === template.templateId) await select(NEW_TEMPLATE)
    await load(since)
    saving.value = false
    // The deleted template's buttons are gone, so focus moves to the template list
    await nextTick()
    if (document.activeElement === document.body) templateSelect.value?.focus()
}

onMounted(() => load())
</script>

<style scoped>
.template-preview {
    white-space: pre-wrap;
}
</style>
