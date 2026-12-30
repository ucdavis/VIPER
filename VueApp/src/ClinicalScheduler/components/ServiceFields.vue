<template>
    <q-input
        v-model="form.serviceName"
        label="Service *"
        maxlength="50"
        dense
        outlined
        :rules="[required]"
    />
    <q-input
        v-model="form.shortName"
        label="Short name *"
        maxlength="50"
        dense
        outlined
        :rules="[required]"
    />
    <StatusBanner
        v-if="warnings.names"
        type="warning"
    >
        {{ warnings.names }}
    </StatusBanner>
    <q-input
        v-model="form.description"
        type="textarea"
        autogrow
        label="Description"
        dense
        outlined
    />
    <q-input
        v-model="form.equipment"
        type="textarea"
        autogrow
        label="Equipment"
        dense
        outlined
    />

    <h2 class="q-mt-md">Week counts</h2>
    <div class="fields three">
        <q-input
            v-model.number="form.minWeeks"
            type="number"
            label="Minimum weeks"
            dense
            outlined
            :rules="[whole(99)]"
        />
        <q-input
            v-model.number="form.maxWeeks"
            type="number"
            label="Maximum weeks"
            dense
            outlined
            :rules="[whole(99), notBelow(form.minWeeks, 'minimum weeks')]"
        />
        <q-input
            v-model.number="form.minConsecutiveWeeks"
            type="number"
            label="Min consecutive *"
            dense
            outlined
            :rules="[required, whole(9)]"
        />
    </div>
    <StatusBanner
        v-if="warnings.weeks"
        type="warning"
    >
        {{ warnings.weeks }}
    </StatusBanner>

    <h2 class="q-mt-md">Student counts</h2>
    <div class="fields">
        <q-input
            v-model.number="form.minStudents"
            type="number"
            label="Minimum students"
            dense
            outlined
            :rules="[whole(99)]"
        />
        <q-input
            v-model.number="form.maxStudents"
            type="number"
            label="Maximum students"
            dense
            outlined
            :rules="[whole(99), notBelow(form.minStudents, 'minimum students')]"
        />
    </div>
    <template v-if="serviceId !== null && gradYear !== null">
        <q-checkbox
            v-model="applyLimits"
            :label="`Also set min and max students on every ${gradYear} week`"
        />
        <StatusBanner
            v-if="sharedWarning"
            type="warning"
        >
            {{ sharedWarning }}
        </StatusBanner>
    </template>
    <div class="fields">
        <q-input
            v-model.number="form.hardMin"
            type="number"
            label="Hard minimum"
            dense
            outlined
            :rules="[whole(99)]"
        />
        <q-input
            v-model.number="form.hardMax"
            type="number"
            label="Hard maximum"
            dense
            outlined
            :rules="[whole(99), notBelow(form.hardMin, 'hard minimum')]"
        />
    </div>
    <StatusBanner
        v-if="warnings.students"
        type="warning"
    >
        {{ warnings.students }}
    </StatusBanner>

    <h2 class="q-mt-md">Flags</h2>
    <div class="fields">
        <q-checkbox
            v-for="flag in FLAGS"
            :key="flag.key"
            v-model="form[flag.key]"
            :label="flag.label"
        />
    </div>

    <h2 class="q-mt-md">Other</h2>
    <q-input
        v-model="form.cereCode"
        label="CERE site name"
        maxlength="25"
        dense
        outlined
    />
    <q-input
        v-model.number="form.canvasCourseId"
        type="number"
        label="Canvas course ID"
        dense
        outlined
        :rules="[whole(2147483647, 1)]"
    />
    <StatusBanner
        v-if="warnings.canvas"
        type="warning"
    >
        {{ warnings.canvas }}
    </StatusBanner>
    <q-input
        v-model="form.vmacsService"
        label="VMACS unit"
        maxlength="50"
        dense
        outlined
    />
    <q-input
        v-model="form.scheduleEditPermission"
        label="Schedule edit permission"
        maxlength="100"
        dense
        outlined
    />
    <StatusBanner
        v-if="warnings.permission"
        type="warning"
    >
        {{ warnings.permission }}
    </StatusBanner>
</template>

<script setup lang="ts">
import { computed } from "vue"
import StatusBanner from "@/components/StatusBanner.vue"
import { required } from "../utils/form-rules"
import type { ManagedService, ServiceSettings } from "../types/management-types"

type FlagKey = {
    [K in keyof ServiceSettings]: ServiceSettings[K] extends boolean ? K : never
}[keyof ServiceSettings]

const FLAGS: { key: FlagKey; label: string }[] = [
    { key: "intensive", label: "Intensive" },
    { key: "approval", label: "Approval required" },
    { key: "summerUnderclass", label: "Summer underclass" },
    { key: "summerVisiting", label: "Summer visiting" },
    { key: "eligForECWeekend", label: "Eligible for EC weekend" },
    { key: "externship", label: "Externship" },
    { key: "countsForVMTHWeeks", label: "Counts for VMTH weeks" },
    { key: "requestable", label: "Requestable" },
    { key: "rateCrowding", label: "Calculate crowding score" },
    { key: "active", label: "Active" },
    { key: "saService", label: "Small animal" },
    { key: "laService", label: "Large animal" },
]

const props = defineProps<{
    /** Every service, to spot a name or Canvas course used twice */
    services: ManagedService[]
    /** Null while adding a service */
    serviceId: number | null
    gradYear: number | null
    sharedWarning: string | null
    /** RAPS permission names; empty when they could not be read */
    editPermissions: string[]
}>()
const form = defineModel<ServiceSettings>({ required: true })
const applyLimits = defineModel<boolean>("applyLimits", { required: true })

// A cleared number input holds ""
const num = (v: unknown) => (typeof v === "number" ? v : null)
const blank = (v: unknown) => v === null || v === ""
const whole =
    (max: number, min = 0) =>
    (v: unknown) =>
        blank(v) ||
        (Number.isInteger(v) && (v as number) >= min && (v as number) <= max) ||
        `Whole number, ${min} to ${max}`
const notBelow = (min: unknown, name: string) => (v: unknown) =>
    blank(v) || blank(min) || (v as number) >= (min as number) || `Below the ${name}`

const same = (a: string | null, b: string | null) => !!a?.trim() && a.trim().toLowerCase() === b?.trim().toLowerCase()
const above = (a: unknown, b: unknown) => num(a) !== null && num(b) !== null && num(a)! > num(b)!

// Unusual but possible values, so they warn and do not block
const warnings = computed(() => {
    const f = form.value
    // Past years leave many inactive services with repeated names, so only active ones are compared
    const others = f.active ? props.services.filter((s) => s.active && s.serviceId !== props.serviceId) : []
    const sameName = others.find((s) => same(s.serviceName, f.serviceName))
    const sameShort = others.find((s) => same(s.shortName, f.shortName))
    const sameCourse = others.find((s) => num(f.canvasCourseId) !== null && s.canvasCourseId === f.canvasCourseId)
    return {
        names: [
            sameName && `Another active service is named ${sameName.serviceName}.`,
            sameShort && `${sameShort.serviceName} already uses the short name ${sameShort.shortName}.`,
        ]
            .filter(Boolean)
            .join(" "),
        weeks: above(f.minConsecutiveWeeks, f.maxWeeks) ? "Min consecutive weeks is above maximum weeks." : "",
        students: [
            above(f.hardMin, f.minStudents) && "Hard minimum is above minimum students.",
            above(f.maxStudents, f.hardMax) && "Hard maximum is below maximum students.",
        ]
            .filter(Boolean)
            .join(" "),
        canvas: sameCourse ? `${sameCourse.serviceName} already uses this Canvas course.` : "",
        permission: permissionWarning(f.scheduleEditPermission?.trim()),
    }
})

function permissionWarning(permission: string | undefined) {
    if (!permission || !props.editPermissions.length || props.editPermissions.some((p) => same(p, permission)))
        return ""
    return `RAPS has no permission named ${permission}, so it grants no one access.`
}
</script>

<style scoped>
.fields {
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(14rem, 1fr));
    column-gap: 0.5rem;
    align-items: start;
}

.fields.three {
    grid-template-columns: repeat(auto-fit, minmax(9rem, 1fr));
}
</style>
