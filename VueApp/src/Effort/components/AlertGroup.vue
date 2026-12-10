<template>
    <q-expansion-item
        v-if="alerts.length > 0"
        v-model="expanded"
        :dense="dense"
        :header-class="`text-${color}`"
    >
        <template #header>
            <q-item-section side>
                <q-icon
                    :name="icon"
                    :color="color"
                />
            </q-item-section>
            <q-item-section>{{ title }} ({{ alerts.length }})</q-item-section>
        </template>
        <q-list
            :dense="dense"
            separator
            class="q-ml-lg"
        >
            <q-item
                v-for="alert in alerts"
                :key="`${alert.alertType}-${alert.entityId}`"
                :class="{ 'bg-grey-2': alert.status !== 'Active' }"
            >
                <q-item-section>
                    <q-item-label>
                        {{ alert.entityName }}
                        <StatusBadge
                            v-if="alert.status === 'Ignored'"
                            color="grey-5"
                            class="q-ml-sm"
                        >
                            {{ ignoredLabel(alert.reviewedBy) }}
                        </StatusBadge>
                    </q-item-label>
                    <q-item-label caption>{{ alertDescription(alert) }}</q-item-label>
                </q-item-section>
                <q-item-section
                    v-if="alert.status === 'Active'"
                    side
                >
                    <div class="row q-gutter-xs justify-end">
                        <q-btn
                            flat
                            dense
                            size="sm"
                            :label="actionLabel"
                            color="primary"
                            @click="$emit('edit', alert)"
                        />
                        <q-btn
                            flat
                            dense
                            size="sm"
                            label="Ignore"
                            color="grey-8"
                            @click="$emit('ignore', alert)"
                        />
                    </div>
                </q-item-section>
            </q-item>
        </q-list>
    </q-expansion-item>
</template>

<script setup lang="ts">
import { inflect } from "inflection"
import StatusBadge from "@/components/StatusBadge.vue"
import type { EffortChangeAlertDto } from "../types"

const expanded = defineModel<boolean>({ required: true })

const props = withDefaults(
    defineProps<{
        alerts: EffortChangeAlertDto[]
        title: string
        icon: string
        color: string
        dense?: boolean
        actionLabel?: string
        showRecordCount?: boolean
    }>(),
    {
        dense: true,
        actionLabel: "Edit/Review",
    },
)

defineEmits<{
    edit: [alert: EffortChangeAlertDto]
    ignore: [alert: EffortChangeAlertDto]
}>()

function ignoredLabel(reviewedBy: string | null): string {
    return reviewedBy ? `Ignored by ${reviewedBy}` : "Ignored"
}

function alertDescription(alert: EffortChangeAlertDto): string {
    const { description, recordCount } = alert
    return props.showRecordCount ? `${description} (${recordCount} ${inflect("record", recordCount)})` : description
}
</script>
