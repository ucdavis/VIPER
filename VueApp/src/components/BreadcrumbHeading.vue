<template>
    <h1
        ref="heading"
        class="q-ma-none q-mb-md"
        tabindex="-1"
    >
        <router-link :to="parentTo">{{ parentLabel }}</router-link>
        <span aria-hidden="true"> / </span>
        {{ label }}
    </h1>
</template>

<script setup lang="ts">
import { useTemplateRef } from "vue"
import type { RouteLocationRaw } from "vue-router"

// Breadcrumb-style page heading for subpages: the parent crumb links back, the
// current page is plain text. Link styling comes from base.css (h1 a rules).
defineProps<{
    label: string
    parentLabel: string
    parentTo: RouteLocationRaw
}>()

// tabindex="-1" lets a page move focus here programmatically (e.g. after an action replaces
// the page's content, so focus would otherwise fall back to the body) without adding it to the
// normal tab order.
const heading = useTemplateRef("heading")
defineExpose({ focus: () => heading.value?.focus() })
</script>
