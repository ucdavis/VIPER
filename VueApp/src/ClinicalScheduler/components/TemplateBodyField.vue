<template>
    <div class="row justify-end">
        <q-btn-dropdown
            flat
            dense
            no-caps
            color="primary"
            label="Copy merge field"
        >
            <q-list dense>
                <q-item
                    v-for="field in MERGE_FIELDS"
                    :key="field.token"
                    v-close-popup
                    clickable
                    @click="copyField(field.token)"
                >
                    <q-item-section>
                        <q-item-label>{{ field.meaning }}</q-item-label>
                        <q-item-label caption><code>{{ field.token }}</code></q-item-label>
                    </q-item-section>
                </q-item>
            </q-list>
        </q-btn-dropdown>
    </div>
    <StatusBanner
        v-if="copyError"
        type="error"
    >
        {{ copyError }}
    </StatusBanner>
    <template v-if="html">
        <div
            id="template-body-label"
            class="text-caption"
        >
            Body *
        </div>
        <RichTextEditor
            v-model="text"
            label-id="template-body-label"
            :error-id="errorId"
            :toolbar="TOOLBAR"
            min-height="16rem"
        />
        <p
            v-if="error"
            id="template-body-error"
            class="text-negative text-caption"
            role="alert"
        >
            {{ error }}
        </p>
    </template>
    <q-input
        v-else
        v-model="text"
        type="textarea"
        label="Body *"
        outlined
        autogrow
        class="template-body"
        :rules="[required]"
    />
</template>

<script setup lang="ts">
import { computed, ref } from "vue"
import RichTextEditor from "@/components/RichTextEditor.vue"
import StatusBanner from "@/components/StatusBanner.vue"
import { showStatusNotification } from "@/composables/status-notification"
import { required } from "../utils/form-rules"
import { MERGE_FIELDS } from "../utils/template-body"

const props = defineProps<{
    html: boolean
    /** Shown under the HTML editor, which has no field rule of its own */
    error: string | null
}>()
const text = defineModel<string>({ required: true })

const TOOLBAR = [
    ["bold", "italic", "underline"],
    ["unordered", "ordered", "outdent", "indent"],
    ["link"],
    ["undo", "redo"],
    ["viewsource"],
]
const copyError = ref<string | null>(null)
async function copyField(token: string) {
    copyError.value = null
    try {
        await navigator.clipboard.writeText(token)
        showStatusNotification(`Copied ${token}.`)
    } catch {
        copyError.value = `The browser did not allow copying. Type ${token} instead.`
    }
}

const errorId = computed(() => (props.error ? "template-body-error" : null))
</script>

<style scoped>
.template-body :deep(textarea) {
    min-height: 16rem;
    font-family: monospace;
}
</style>
