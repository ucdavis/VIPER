<template>
    <!-- Reports come from every area, so this SPA has no section menu of its own; the slot is
         overridden with nothing (ViperLayout's own LeftNav would otherwise still render an empty
         drawer and nav landmark), the same way EffortLayout.vue overrides it with its own menu. -->
    <component
        :is="$route.meta.layout || 'div'"
        :navarea="false"
    >
        <template #left-nav></template>
    </component>
    <GenericError />
</template>

<script setup lang="ts">
import GenericError from "@/components/GenericError.vue"
</script>
