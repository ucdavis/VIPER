<template>
    <StatusBanner
        v-if="lines.length > 0"
        :type="type"
    >
        <div
            v-for="line in lines"
            :key="line"
        >
            {{ line }}
        </div>
        <template
            v-if="$slots.action"
            #action
        >
            <slot name="action" />
        </template>
    </StatusBanner>
</template>

<script setup lang="ts">
import { computed } from "vue"
import StatusBanner from "@/components/StatusBanner.vue"

/** A status banner with one line per message, or nothing when there are none */
const props = defineProps<{
    type: "success" | "error" | "warning" | "info"
    messages: string | string[] | null
}>()

const lines = computed(() => [props.messages ?? []].flat().filter(Boolean))
</script>
