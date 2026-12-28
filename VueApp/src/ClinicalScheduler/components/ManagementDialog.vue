<template>
    <RecordFormDialog
        :model-value="modelValue"
        :title-id="titleId"
        :title="title"
        :is-edit="isEdit"
        :saving="saving"
        :form-error="error ?? ''"
        :submit-label="submitLabel"
        :confirm-close="canClose"
        @update:model-value="emit('update:modelValue', $event)"
        @submit="emit('submit')"
        @hide="restoreFocus"
    >
        <!-- Covers the card while a request runs, so its response cannot discard edits -->
        <q-inner-loading :showing="saving" />
        <!-- The overlay stops the mouse; inert stops the keyboard -->
        <div
            class="dialog-fields q-gutter-y-sm"
            :inert="saving"
        >
            <slot />
        </div>
        <template #actions>
            <slot name="actions" />
        </template>
    </RecordFormDialog>
</template>

<script setup lang="ts">
import { computed, useId, watch } from "vue"
import RecordFormDialog from "@/components/RecordFormDialog.vue"
import { useUnsavedChanges } from "@/composables/use-unsaved-changes"
import { useConfirmDiscard } from "../composables/use-confirm-discard"
import { useKeepFocus } from "../composables/use-keep-focus"

const props = withDefaults(
    defineProps<{
        modelValue: boolean
        title: string
        /** Everything the dialog edits, so closing can warn about unsaved changes */
        form: object
        isEdit: boolean
        saving: boolean
        error: string | null
        submitLabel?: string
        /** Takes focus on close when the button that opened the dialog is gone, as after a delete */
        returnFocus?: { $el: HTMLElement } | null
    }>(),
    { submitLabel: "Save", returnFocus: null },
)
const emit = defineEmits<{ "update:modelValue": [open: boolean]; submit: [] }>()

const titleId = useId()
const { isDirty, setInitialState, confirmClose } = useUnsavedChanges(computed(() => props.form))
useKeepFocus(() => props.saving)
useConfirmDiscard(
    computed(() => props.modelValue && isDirty.value && !props.saving),
    () => emit("update:modelValue", false),
)

watch(
    () => props.modelValue,
    (open) => {
        if (open) setInitialState()
    },
    { immediate: true },
)

// Quasar refocuses the opening button before emitting hide, so focus is on the body only when it was removed
function restoreFocus() {
    if (document.activeElement === document.body) props.returnFocus?.$el.focus()
}

async function canClose() {
    return !props.saving && (await confirmClose())
}
</script>

<style scoped>
.dialog-fields {
    width: 33rem;
    max-width: 100%;
}
</style>
