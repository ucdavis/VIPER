<template>
    <q-btn
        flat
        dense
        no-caps
        padding="none"
        color="primary"
        :aria-label="`Edit ${name}`"
    >
        <!-- One flex row, so a long name wraps beside the pencil and not under it -->
        <span class="row no-wrap items-baseline text-left">
            <q-icon
                name="edit"
                size="1em"
                class="q-mr-xs"
            />
            <span>{{ name }}</span>
        </span>
    </q-btn>
</template>

<script setup lang="ts">
/** A table row's name with a pencil, so it is clear that clicking it opens the editor */
defineProps<{ name: string }>()
</script>
