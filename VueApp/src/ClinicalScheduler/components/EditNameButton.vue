<template>
    <q-btn
        flat
        dense
        no-caps
        no-wrap
        color="primary"
        :aria-label="`Edit ${name}`"
    >
        <q-icon
            name="edit"
            size="1em"
            class="q-mr-xs"
        />
        {{ name }}
    </q-btn>
</template>

<script setup lang="ts">
/** A table row's name with a pencil, so it is clear that clicking it opens the editor */
defineProps<{ name: string }>()
</script>
