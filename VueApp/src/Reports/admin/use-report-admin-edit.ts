import { computed, nextTick, ref, toValue, watch } from "vue"
import type { MaybeRefOrGetter } from "vue"
import { useRouter } from "vue-router"
import { useUnsavedChanges } from "@/composables/use-unsaved-changes"
import { emptyForm, missingColumns, parameterTargets, toForm, toRequest } from "./report-admin-form"
import type { ReportAdminForm } from "./report-admin-form"
import { reportAdminService } from "./report-admin-service"
import type {
    ReportAdminDefinition,
    ReportEditRequest,
    ReportSourceDetail,
    ReportSourceSummary,
} from "./report-admin-types"

/**
 * State for the report edit page: loads the report (or starts a new one) with the list of
 * [report] sources, describes the chosen source, and saves, deletes and restores. A new report
 * moves to its own edit address once saved. Only the latest load, save or delete/restore reply
 * may update the page; an earlier one still in flight when a newer one starts is discarded.
 */
// oxlint-disable-next-line max-lines-per-function -- one report's edit state and the actions on it belong together
export function useReportAdminEdit(reportId: MaybeRefOrGetter<number | null>) {
    const router = useRouter()

    const form = ref<ReportAdminForm>(emptyForm())
    const definition = ref<ReportAdminDefinition | null>(null)
    const sources = ref<ReportSourceSummary[]>([])
    const source = ref<ReportSourceDetail | null>(null)
    const loading = ref(true)
    const notFound = ref(false)
    const sourcesFailed = ref(false)
    const saving = ref(false)
    const deleting = ref(false)
    const errors = ref<string[]>([])
    const conflict = ref(false)
    const savedMessage = ref("")
    const { isDirty, setInitialState } = useUnsavedChanges(form)

    let loadId = 0
    let sourceId = 0

    /**
     * Shows a completion message so the watcher the page uses to announce it always re-fires,
     * even when the new text repeats the last one shown (two saves in a row both "Report
     * saved."): Vue's watch only calls back when the watched value actually changed, so clearing
     * it first, and letting a tick pass, guarantees that.
     */
    async function announce(message: string): Promise<void> {
        savedMessage.value = ""
        await nextTick()
        savedMessage.value = message
    }

    const isView = computed(() => source.value?.kind !== "Procedure")
    const views = computed(() => sources.value.filter((item) => item.kind === "View").map((item) => item.name))
    const targets = computed(() => parameterTargets(source.value))
    const sourceColumns = computed(
        () => source.value?.columns.filter((column) => column.isSupported).map((column) => column.name) ?? [],
    )
    const canAddMissing = computed(
        () => source.value !== null && missingColumns(source.value, form.value.columns).length > 0,
    )

    /** Describes the source; false when a newer request has taken over and nothing was changed. */
    async function describeSource(name: string): Promise<boolean> {
        sourceId += 1
        const current = sourceId
        const detail = name === "" ? null : await reportAdminService.getSource(name)
        if (current !== sourceId) {
            return false
        }
        source.value = detail
        return true
    }

    async function load(id: number | null): Promise<void> {
        loadId += 1
        const current = loadId
        loading.value = true
        errors.value = []
        conflict.value = false
        const [list, report] = await Promise.all([
            reportAdminService.getSources(),
            id === null ? Promise.resolve(null) : reportAdminService.get(id),
        ])
        if (current !== loadId) {
            return
        }
        sources.value = list ?? []
        sourcesFailed.value = list === null
        notFound.value = id !== null && report === null
        definition.value = report
        form.value = report ? toForm(report.report) : emptyForm()
        await describeSource(form.value.source)
        if (current !== loadId) {
            return
        }
        setInitialState()
        loading.value = false
    }

    /** Picks a source; a report without columns yet gets all the source's columns. */
    async function changeSource(name: string): Promise<void> {
        form.value = { ...form.value, source: name }
        if ((await describeSource(name)) && source.value !== null && form.value.columns.length === 0) {
            form.value = { ...form.value, columns: missingColumns(source.value, []) }
        }
    }

    function addMissingColumns(): void {
        if (source.value !== null) {
            form.value = {
                ...form.value,
                columns: [...form.value.columns, ...missingColumns(source.value, form.value.columns)],
            }
        }
    }

    async function save(): Promise<void> {
        // A delete or restore moves the report to a new version without regard for the form's
        // fields; starting a save while one is in flight could have the save's reply land first,
        // only for the delete/restore reply to then overwrite it as the newer generation. Guarded
        // against a second save the same way: otherwise the first save finishing would clear
        // `saving` while the second is still in flight, letting a delete or restore start under
        // the same race.
        if (deleting.value || saving.value) {
            return
        }
        // Shares loadId with load() (and setDeleted()) so a save whose reply arrives after a
        // newer load, save or delete has taken over the page is discarded instead of
        // overwriting that newer state with its own.
        loadId += 1
        const generation = loadId
        saving.value = true
        errors.value = []
        conflict.value = false
        const wasNew = definition.value === null
        const submitted = form.value
        // A snapshot, not the object reference: a child field (e.g. a column heading) can be
        // edited by replacing just that property on the same form object, which an identity
        // check against submitted would miss.
        const submittedSnapshot = JSON.stringify(submitted)
        try {
            const outcome = await reportAdminService.save(definition.value?.id ?? null, toRequest(submitted))
            if (generation !== loadId) {
                return
            }
            if (outcome.definition === null) {
                errors.value = outcome.errors
                conflict.value = outcome.conflict
                return
            }
            definition.value = outcome.definition
            if (JSON.stringify(form.value) === submittedSnapshot) {
                // Nothing changed while the save was in flight: take the server's saved copy as is.
                form.value = toForm(outcome.definition.report)
                setInitialState()
            } else {
                // The admin kept editing during the save; keep those edits, but still take the new
                // concurrency stamp, or the very next save would be rejected as a conflict with itself.
                form.value = { ...form.value, lastModifiedOn: outcome.definition.report.lastModifiedOn }
            }
            await announce(wasNew ? "Report created." : "Report saved.")
            if (wasNew) {
                await router.replace({ name: "ReportAdminEdit", params: { id: String(outcome.definition.id) } })
            }
        } finally {
            saving.value = false
        }
    }

    /**
     * Deletes or restores the report. Either one is a save on the server, which moves its
     * version on without checking the form's fields, so the form only takes that new version
     * when it has no unsaved edits to lose; with edits pending, it keeps its own version, so a
     * save of those edits is caught as a conflict instead of silently overwriting what changed.
     *
     * Guarded against overlapping itself, and against a save in flight: either could otherwise
     * reach the server after this one and undo it here, which discarding the older reply can't
     * take back. `deleting` also lets the page disable the delete/restore controls (and, with
     * `saving`, the save control) for the same reason.
     */
    async function setDeleted(deleted: boolean): Promise<void> {
        const current = definition.value
        if (current === null || deleting.value || saving.value) {
            return
        }
        deleting.value = true
        loadId += 1
        const generation = loadId
        try {
            const updated = deleted
                ? await reportAdminService.remove(current.id)
                : await reportAdminService.restore(current.id)
            if (generation !== loadId || updated === null) {
                return
            }
            definition.value = updated
            if (!isDirty.value) {
                form.value = toForm(updated.report)
                // Set before awaiting describeSource, so an edit made during that request is
                // judged against the form just replaced, not the one from before this call.
                setInitialState()
                await describeSource(updated.report.source)
            }
            await announce(deleted ? "Report deleted." : "Report restored.")
        } finally {
            deleting.value = false
        }
    }

    /** Puts an earlier version's fields in the form, to save over the current one. */
    async function applyVersion(report: ReportEditRequest): Promise<void> {
        form.value = toForm({ ...report, lastModifiedOn: form.value.lastModifiedOn })
        await describeSource(form.value.source)
        await announce("Loaded that version into the form. Save to keep it.")
    }

    /** Starts again from the saved report, dropping the edits; used after a conflicting save. */
    async function reload(): Promise<void> {
        await load(definition.value?.id ?? null)
    }

    watch(() => toValue(reportId), load, { immediate: true })

    return {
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
    }
}
