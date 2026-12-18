<template>
    <BreadcrumbHeading
        ref="headingRef"
        :label="heading"
        parent-label="Manage reports"
        :parent-to="{ name: 'ReportAdmin' }"
    />
    <div
        v-if="loading"
        role="status"
    >
        <q-spinner-dots
            size="2rem"
            color="primary"
            aria-hidden="true"
        />
        <span class="sr-only">Loading report</span>
    </div>
    <StatusBanner
        v-else-if="notFound"
        type="warning"
    >
        There's no report with that number.
    </StatusBanner>
    <ReportAdminEditForm
        v-else
        v-model="form"
        :definition="definition"
        :sources="sources"
        :sources-failed="sourcesFailed"
        :columns-error="source?.columnsError ?? null"
        :source-columns="sourceColumns"
        :can-add-missing="canAddMissing"
        :targets="targets"
        :is-view="isView"
        :views="views"
        :self-paging="source?.kind === 'Procedure' && source?.pagesInSql === true"
        :errors="errors"
        :conflict="conflict"
        :saving="saving"
        :deleting="deleting"
        :is-dirty="isDirty"
        :request="request"
        :change-source="changeSource"
        :add-missing-columns="addMissingColumns"
        :save="save"
        :set-deleted="setDeleted"
        :reload="reload"
        :apply-version="applyVersion"
    />
    <div
        role="status"
        class="sr-only"
    >
        {{ savedMessage }}
    </div>
</template>

<script setup lang="ts">
import { computed, useTemplateRef, watch } from "vue"
import { useRoute } from "vue-router"
import { useQuasar } from "quasar"
import { useTitle } from "@vueuse/core"
import BreadcrumbHeading from "@/components/BreadcrumbHeading.vue"
import StatusBanner from "@/components/StatusBanner.vue"
import { useConfirmLeave } from "@/composables/use-confirm-leave"
import ReportAdminEditForm from "../components/ReportAdminEditForm.vue"
import { toRequest } from "../admin/report-admin-form"
import { useReportAdminEdit } from "../admin/use-report-admin-edit"

/** Creates a report, or edits, previews, deletes and restores one. */
const route = useRoute()
const $q = useQuasar()

const reportId = computed(() => (route.params.id === undefined ? null : Number(route.params.id)))

const {
    form,
    definition,
    sources,
    source,
    loading,
    notFound,
    sourcesFailed,
    saving,
    deleting,
    errors,
    conflict,
    savedMessage,
    isDirty,
    isView,
    views,
    targets,
    sourceColumns,
    canAddMissing,
    changeSource,
    addMissingColumns,
    save,
    setDeleted,
    applyVersion,
    reload,
} = useReportAdminEdit(reportId)

useConfirmLeave(isDirty)

// Creating a report replaces this page's content with the new report's own (its form remounts
// with a fresh key once the id in the route changes), which would otherwise drop focus to the
// body; moving it to the heading instead keeps a screen reader user oriented on the new page.
const headingRef = useTemplateRef("headingRef")
watch(loading, (isLoading, was) => {
    if (was && !isLoading && savedMessage.value === "Report created.") {
        headingRef.value?.focus()
    }
})

// The sr-only live region above covers screen readers; a sighted admin needs a visible toast too.
watch(savedMessage, (message) => {
    if (message !== "") {
        $q.notify({ type: "positive", message })
    }
})

const heading = computed(() => (definition.value === null ? "New report" : definition.value.report.title))
const request = computed(() => toRequest(form.value))

useTitle(computed(() => `${heading.value} | VIPER`))
</script>
