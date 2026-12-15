<template>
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
import { computed } from "vue"
import RichTextEditor from "@/components/RichTextEditor.vue"
import { required } from "../utils/form-rules"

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
const errorId = computed(() => (props.error ? "template-body-error" : null))
</script>

<style scoped>
.template-body :deep(textarea) {
    min-height: 16rem;
    font-family: monospace;
}
</style>
