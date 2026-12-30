<template>
    <q-btn
        flat
        color="negative"
        label="Delete"
        :disable="blocked || saving"
        :aria-describedby="blocked ? reasonId : undefined"
        @click="emit('delete')"
    />
    <span
        v-if="blocked"
        :id="reasonId"
        class="text-grey self-center"
    >
        {{ reason }}
    </span>
</template>

<script setup lang="ts">
import { useId } from "vue"

defineProps<{
    /** Whether something still uses the item */
    blocked: boolean
    /** Shown while blocked */
    reason: string
    saving: boolean
}>()
const emit = defineEmits<{ delete: [] }>()

const reasonId = useId()
</script>
