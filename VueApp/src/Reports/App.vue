<template>
    <!-- Reports come from every area, so this SPA has no section menu of its own; ViperLayout's
         own LeftNav and drawer are turned off outright (an empty #left-nav override doesn't do
         it - Vue treats a slot with no actual content the same as none provided, so LeftNav's
         fallback still rendered). -->
    <component
        :is="$route.meta.layout || 'div'"
        :navarea="false"
        :show-left-nav="false"
    />
    <GenericError />
</template>

<script setup lang="ts">
import GenericError from "@/components/GenericError.vue"
</script>
