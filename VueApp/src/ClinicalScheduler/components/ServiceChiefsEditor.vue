<template>
    <div>
        <h2 class="q-mt-md">Service Chiefs</h2>
        <p class="text-caption">Adding or removing a chief saves it right away.</p>
        <q-list
            dense
            bordered
            separator
        >
            <q-item
                v-for="chief in chiefs"
                :key="chief.id"
            >
                <q-item-section>{{ chief.fullName }}</q-item-section>
                <q-item-section side>
                    <q-btn
                        flat
                        dense
                        round
                        icon="delete"
                        color="negative"
                        :aria-label="`Remove ${chief.fullName}`"
                        @click="emit('remove', chief.id)"
                    />
                </q-item-section>
            </q-item>
            <q-item v-if="!chiefs.length">
                <q-item-section>No chiefs</q-item-section>
            </q-item>
        </q-list>
        <div class="row q-gutter-sm q-mt-sm items-start">
            <q-input
                ref="emailInput"
                v-model="email"
                type="email"
                label="Add chief by UC Davis email"
                dense
                outlined
                class="col"
                @keydown.enter.prevent="emit('add')"
            />
            <q-btn
                color="positive"
                label="Add"
                :disable="!email"
                @click="emit('add')"
            />
        </div>
    </div>
</template>

<script setup lang="ts">
import { useTemplateRef } from "vue"
import type { ManagedService } from "../types/management-types"

defineProps<{ chiefs: ManagedService["chiefs"] }>()
const emit = defineEmits<{ add: []; remove: [chiefId: number] }>()
const email = defineModel<string>("email", { required: true })
const emailInput = useTemplateRef<{ focus: () => void }>("emailInput")
defineExpose({ focus: () => emailInput.value?.focus() })
</script>
