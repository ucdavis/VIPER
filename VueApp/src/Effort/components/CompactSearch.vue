<template>
    <q-input
        :model-value="model"
        placeholder="Search..."
        :aria-label="label"
        dense
        outlined
        clearable
        class="compact-search"
        @update:model-value="model = String($event ?? '')"
    >
        <template #prepend>
            <q-icon
                name="search"
                size="xs"
            />
        </template>
    </q-input>
</template>

<script setup lang="ts">
// Clearing a q-input emits null; normalize so tables always get a string filter
const model = defineModel<string>({ default: "" })
// Placeholder-only inputs get their name from the wrapping label, which includes the clear button
defineProps<{ label: string }>()
</script>

<style scoped>
.compact-search {
    width: 10rem;
}

.compact-search :deep(.q-field__control) {
    height: 1.75rem;
    min-height: 1.75rem;
}

.compact-search :deep(.q-field__native) {
    font-size: 0.75rem;
    padding: 0;
}

.compact-search :deep(.q-field__prepend) {
    height: 1.75rem;
    padding-left: 0;
    padding-right: 0.25rem;
}

.compact-search :deep(.q-field__append) {
    height: 1.75rem;
    padding: 0 0.25rem;
}
</style>
