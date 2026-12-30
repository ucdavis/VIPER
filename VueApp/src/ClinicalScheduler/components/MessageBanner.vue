<template>
    <StatusBanner
        v-if="lines.length > 0"
        ref="banner"
        :type="type"
    >
        <div
            v-for="(line, index) in lines"
            :key="index"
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
import { computed, useTemplateRef, watch } from "vue"
import StatusBanner from "@/components/StatusBanner.vue"

/** A status banner with one line per message, or nothing when there are none */
const props = defineProps<{
    type: "success" | "error" | "warning" | "info"
    messages: string | string[] | null
}>()

const lines = computed(() => [props.messages ?? []].flat().filter(Boolean))

// A save button can be far below the banner that explains why it failed
const banner = useTemplateRef<{ $el: HTMLElement }>("banner")
watch(
    () => props.messages,
    () => {
        if (props.type === "error") banner.value?.$el.scrollIntoView({ block: "nearest" })
    },
    { flush: "post" },
)
</script>
