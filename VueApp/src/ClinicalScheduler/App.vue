<template>
    <component
        :is="$route.meta.layout || 'div'"
        nav="viper-clinical-scheduler"
        :navarea="true"
        highlighted-top-nav="ClinicalScheduler"
    />
    <GenericError />
</template>

<script setup lang="ts">
import GenericError from "@/components/GenericError.vue"
</script>

<!-- Not scoped: keeps whatever the browser scrolls to, such as a focused link, clear of the fixed header and footer -->
<style>
html {
    scroll-padding: calc(var(--viper-header-height, 86px) + 0.5rem) 0 4rem;
}
</style>
