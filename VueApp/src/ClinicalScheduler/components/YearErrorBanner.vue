<template>
    <StatusBanner
        v-if="error"
        type="error"
    >
        The grad years could not be loaded. Reload the page to try again.
    </StatusBanner>
</template>

<script setup lang="ts">
import StatusBanner from "@/components/StatusBanner.vue"

defineProps<{ error: unknown }>()
</script>
