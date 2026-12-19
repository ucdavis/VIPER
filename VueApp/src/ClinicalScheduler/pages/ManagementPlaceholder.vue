<template>
    <div class="q-pa-md">
        <h1>{{ title }}</h1>
        <p>
            Grad year: <strong>{{ gradYear ?? (error ? "not available" : "loading...") }}</strong>
            <template v-if="selectionYear"> &middot; Selection year: <strong>{{ selectionYear }}</strong> </template>
        </p>
        <StatusBanner type="info">
            This page is not in VIPER 2 yet. Use
            <a :href="`${viperOneUrl}clinicalScheduler/`">Clinical Scheduler 1.0</a>
            for now.
        </StatusBanner>
    </div>
</template>

<script setup lang="ts">
import { computed, inject } from "vue"
import { useRoute } from "vue-router"
import StatusBanner from "@/components/StatusBanner.vue"
import { useYearContext } from "../composables/use-year-context"

// Stand-in for management pages that later tickets build; the route supplies the title
const route = useRoute()
const viperOneUrl = inject<string>("viperOneUrl", "/")
const { gradYear, selectionYear, error } = useYearContext()
const title = computed(() => String(route.meta.title ?? "Clinical Scheduler"))
</script>
