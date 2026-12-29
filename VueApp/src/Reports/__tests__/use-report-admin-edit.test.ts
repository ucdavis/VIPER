import { flushPromises } from "@vue/test-utils"
import { nextTick, ref, watch } from "vue"
import { useReportAdminEdit } from "../admin/use-report-admin-edit"
import { reportAdminService } from "../admin/report-admin-service"
import type { ReportAdminDefinition } from "../admin/report-admin-types"
import { rosterReport, rosterView, saved } from "./report-admin-fixtures"
import { deferred } from "./deferred"

const { mockReplace } = vi.hoisted(() => ({ mockReplace: vi.fn<(...args: unknown[]) => Promise<void>>() }))
vi.mock("vue-router", () => ({ useRouter: () => ({ replace: mockReplace }) }))
vi.mock("quasar", () => ({ useQuasar: () => ({ dialog: vi.fn<() => void>() }) }))
vi.mock("../admin/report-admin-service", () => ({
    reportAdminService: {
        getSources: vi.fn<(...args: unknown[]) => unknown>(),
        getSource: vi.fn<(...args: unknown[]) => unknown>(),
        get: vi.fn<(...args: unknown[]) => unknown>(),
        save: vi.fn<(...args: unknown[]) => unknown>(),
        remove: vi.fn<(...args: unknown[]) => unknown>(),
        restore: vi.fn<(...args: unknown[]) => unknown>(),
    },
}))

const service = vi.mocked(reportAdminService)
const sources = [
    { name: "FacultyRoster", kind: "View" as const, description: null },
    { name: "usp_Leave", kind: "Procedure" as const, description: null },
]

function reset(): void {
    mockReplace.mockResolvedValue()
    service.getSources.mockResolvedValue(sources)
    service.getSource.mockResolvedValue(rosterView)
    service.get.mockResolvedValue(saved)
    service.save.mockResolvedValue({ definition: saved, errors: [], conflict: false })
}

async function edit(id: number | null = 4) {
    reset()
    const state = useReportAdminEdit(id)
    await flushPromises()
    return state
}

describe("report edit state - loading", () => {
    it("loads the report, the sources and its source's shape", async () => {
        expect.hasAssertions()

        const state = await edit()

        expect([state.loading.value, state.form.value.title, state.definition.value?.id]).toStrictEqual([
            false,
            "Faculty roster",
            4,
        ])
        expect([state.views.value, state.targets.value, state.sourceColumns.value]).toStrictEqual([
            ["FacultyRoster"],
            ["Name", "Hired"],
            ["Name", "Hired"],
        ])
        expect([state.isView.value, state.canAddMissing.value, state.isDirty.value]).toStrictEqual([true, true, false])
    })

    it("starts a new report empty", async () => {
        expect.hasAssertions()

        const state = await edit(null)

        expect([state.form.value.title, state.definition.value, state.source.value]).toStrictEqual(["", null, null])
        expect(state.sourceColumns.value).toStrictEqual([])
        expect(service.get).not.toHaveBeenCalled()
    })

    it("marks a report that doesn't exist", async () => {
        expect.hasAssertions()
        reset()
        service.get.mockResolvedValue(null)

        const state = useReportAdminEdit(9)
        await flushPromises()

        expect(state.notFound.value).toBeTruthy()
    })

    it("says when the sources couldn't be loaded", async () => {
        expect.hasAssertions()
        reset()
        service.getSources.mockResolvedValue(null)

        const state = useReportAdminEdit(4)
        await flushPromises()

        expect([state.sourcesFailed.value, state.sources.value]).toStrictEqual([true, []])
    })

    it("ignores a load that finishes after a newer one started", async () => {
        expect.hasAssertions()
        reset()
        const slow = deferred<ReportAdminDefinition | null>()
        service.get.mockReturnValueOnce(slow.promise)
        const id = ref<number | null>(4)

        const state = useReportAdminEdit(id)
        id.value = 5
        await flushPromises()
        slow.resolve({ ...saved, report: { ...rosterReport, title: "Stale" } })
        await flushPromises()

        expect(state.form.value.title).toBe("Faculty roster")
    })

    it("ignores a source description that arrives after a newer load", async () => {
        expect.hasAssertions()
        reset()
        const slow = deferred<typeof rosterView | null>()
        service.getSource.mockReturnValueOnce(slow.promise)
        const id = ref<number | null>(4)

        const state = useReportAdminEdit(id)
        await flushPromises()
        id.value = null
        await flushPromises()
        slow.resolve(rosterView)
        await flushPromises()

        expect([state.form.value.title, state.source.value]).toStrictEqual(["", null])
    })

    it("ignores a save reply that arrives after a newer load started", async () => {
        expect.hasAssertions()
        reset()
        const slow = deferred<{ definition: ReportAdminDefinition; errors: []; conflict: false }>()
        service.save.mockReturnValueOnce(slow.promise)
        const id = ref<number | null>(4)
        const state = useReportAdminEdit(id)
        await flushPromises()

        const saving = state.save()
        id.value = 5
        await flushPromises()
        slow.resolve({
            definition: { ...saved, report: { ...rosterReport, title: "Stale save" } },
            errors: [],
            conflict: false,
        })
        await saving
        await flushPromises()

        expect(state.form.value.title).toBe("Faculty roster")
    })
})

describe("report edit state - editing", () => {
    it("fills an empty report with the chosen source's columns", async () => {
        expect.hasAssertions()
        const state = await edit(null)

        await state.changeSource("FacultyRoster")

        expect(state.form.value.columns.map((column) => column.sourceColumn)).toStrictEqual(["Name", "Hired"])
        expect(state.isDirty.value).toBeTruthy()
    })

    it("keeps a report's columns when its source changes", async () => {
        expect.hasAssertions()
        const state = await edit()

        await state.changeSource("FacultyRoster")

        expect(state.form.value.columns).toHaveLength(1)
    })

    it("clears the source's shape when no source is picked", async () => {
        expect.hasAssertions()
        const state = await edit()

        await state.changeSource("")

        expect(state.source.value).toBeNull()
    })

    it("adds the source's other columns", async () => {
        expect.hasAssertions()
        const state = await edit()

        state.addMissingColumns()

        expect(state.form.value.columns.map((column) => column.sourceColumn)).toStrictEqual(["Name", "Hired"])
    })

    it("adds nothing without a source", async () => {
        expect.hasAssertions()
        const state = await edit(null)

        state.addMissingColumns()

        expect(state.form.value.columns).toStrictEqual([])
    })

    it("puts an earlier version in the form, keeping the version being edited", async () => {
        expect.hasAssertions()
        const state = await edit()

        await state.applyVersion({ ...rosterReport, title: "Old title", lastModifiedOn: "2026-01-01T00:00:00" })

        expect([state.form.value.title, state.form.value.lastModifiedOn]).toStrictEqual([
            "Old title",
            rosterReport.lastModifiedOn,
        ])
    })
})

describe("report edit state - saving", () => {
    it("saves over the report and marks the form clean", async () => {
        expect.hasAssertions()
        const state = await edit()
        state.form.value = { ...state.form.value, title: "Renamed" }

        await state.save()

        expect(service.save).toHaveBeenCalledWith(4, expect.objectContaining({ title: "Renamed" }))
        expect([state.isDirty.value, state.saving.value]).toStrictEqual([false, false])
        expect(mockReplace).not.toHaveBeenCalled()
    })

    it("moves a new report to its own address once saved", async () => {
        expect.hasAssertions()
        const state = await edit(null)

        await state.save()

        expect(service.save).toHaveBeenCalledWith(null, expect.anything())
        expect(mockReplace).toHaveBeenCalledWith({ name: "ReportAdminEdit", params: { id: "4" } })
    })

    it("announces a save, for the created report and an edited one alike", async () => {
        expect.hasAssertions()
        const state = await edit()
        await state.save()
        expect(state.savedMessage.value).toBe("Report saved.")

        const created = await edit(null)
        await created.save()
        expect(created.savedMessage.value).toBe("Report created.")
    })

    it("re-announces a repeated message, so a watcher showing it always notices", async () => {
        expect.hasAssertions()
        const state = await edit()
        const seen: string[] = []
        watch(state.savedMessage, (message) => seen.push(message))

        await state.save()
        await nextTick()
        await state.save()
        await nextTick()

        // Both saves show "Report saved.": seeing it as two separate watcher calls, not one
        // coalesced into a no-op because the value looks unchanged, proves a second save in a
        // row still gets its own announcement (ReportAdminEdit.vue's toast watches this ref).
        expect(seen.filter((message) => message === "Report saved.")).toHaveLength(2)
    })

    it("keeps edits made while the save was in flight, but takes the new concurrency stamp", async () => {
        expect.hasAssertions()
        const state = await edit()
        const pending = deferred<{ definition: ReportAdminDefinition; errors: []; conflict: false }>()
        service.save.mockReturnValueOnce(pending.promise)

        const saving = state.save()
        state.form.value = { ...state.form.value, title: "Edited during save" }
        pending.resolve({
            definition: { ...saved, report: { ...rosterReport, lastModifiedOn: "2026-11-16T10:00:00" } },
            errors: [],
            conflict: false,
        })
        await saving

        expect([state.form.value.title, state.form.value.lastModifiedOn]).toStrictEqual([
            "Edited during save",
            "2026-11-16T10:00:00",
        ])
    })

    it("keeps an edit made in place on the same form object during the save", async () => {
        expect.hasAssertions()
        const state = await edit()
        const pending = deferred<{ definition: ReportAdminDefinition; errors: []; conflict: false }>()
        service.save.mockReturnValueOnce(pending.promise)

        const saving = state.save()
        // A child component's v-model="form.columns" sets that property on the existing form
        // object rather than replacing form.value outright; an identity check against the
        // submitted object would miss an edit made this way.
        state.form.value.title = "Edited in place during save"
        pending.resolve({
            definition: { ...saved, report: { ...rosterReport, lastModifiedOn: "2026-11-16T10:00:00" } },
            errors: [],
            conflict: false,
        })
        await saving

        expect([state.form.value.title, state.form.value.lastModifiedOn]).toStrictEqual([
            "Edited in place during save",
            "2026-11-16T10:00:00",
        ])
    })

    it("ignores a delete sent while a save is still in flight, instead of letting it race the save", async () => {
        expect.hasAssertions()
        const state = await edit()
        const slow = deferred<{ definition: ReportAdminDefinition; errors: []; conflict: false }>()
        service.save.mockReturnValueOnce(slow.promise)

        const saving = state.save()
        await state.setDeleted(true)
        slow.resolve({
            definition: { ...saved, report: { ...rosterReport, title: "Saved while delete was blocked" } },
            errors: [],
            conflict: false,
        })
        await saving

        expect(service.remove).not.toHaveBeenCalled()
        expect(state.definition.value?.deletedOn).toBeFalsy()
        expect(state.form.value.title).toBe("Saved while delete was blocked")
    })

    it("ignores a second save sent while the first is still in flight", async () => {
        expect.hasAssertions()
        const state = await edit()
        const slow = deferred<{ definition: ReportAdminDefinition; errors: []; conflict: false }>()
        service.save.mockReturnValueOnce(slow.promise)

        const first = state.save()
        await state.save()
        slow.resolve({
            definition: { ...saved, report: { ...rosterReport, title: "Only the first save ran" } },
            errors: [],
            conflict: false,
        })
        await first

        expect(service.save).toHaveBeenCalledOnce()
        expect(state.saving.value).toBeFalsy()
        expect(state.form.value.title).toBe("Only the first save ran")
    })

    it("releases saving when the save throws, so a later save isn't blocked forever", async () => {
        expect.hasAssertions()
        const state = await edit()
        service.save.mockRejectedValueOnce(new Error("network error"))

        await expect(state.save()).rejects.toThrow("network error")
        expect(state.saving.value).toBeFalsy()

        service.save.mockResolvedValueOnce({
            definition: { ...saved, report: { ...rosterReport, title: "Saved after the earlier throw" } },
            errors: [],
            conflict: false,
        })
        await state.save()

        expect(state.form.value.title).toBe("Saved after the earlier throw")
    })

    it("shows the server's messages and whether someone else saved first", async () => {
        expect.hasAssertions()
        const state = await edit()
        service.save.mockResolvedValue({ definition: null, errors: ["Someone else saved it."], conflict: true })

        await state.save()

        expect([state.errors.value, state.conflict.value]).toStrictEqual([["Someone else saved it."], true])
    })

    it("reloads the saved report", async () => {
        expect.hasAssertions()
        const state = await edit()
        state.form.value = { ...state.form.value, title: "Mine" }

        await state.reload()

        expect([state.form.value.title, service.get.mock.calls.length]).toStrictEqual(["Faculty roster", 2])
    })

    it("reloads a never-saved report as empty again", async () => {
        expect.hasAssertions()
        const state = await edit(null)
        state.form.value = { ...state.form.value, title: "Mine" }

        await state.reload()

        expect(state.form.value.title).toBe("")
        expect(service.get).not.toHaveBeenCalled()
    })
})

describe("report edit state - deleting", () => {
    const deleted = {
        ...saved,
        deletedOn: "2026-11-16T10:00:00",
        report: { ...rosterReport, lastModifiedOn: "2026-11-16T10:00:00" },
    }

    it("deletes and takes the new version's time, staying clean", async () => {
        expect.hasAssertions()
        const state = await edit()
        service.remove.mockResolvedValue(deleted)

        await state.setDeleted(true)

        expect([state.definition.value?.deletedOn, state.form.value.lastModifiedOn]).toStrictEqual([
            deleted.deletedOn,
            deleted.deletedOn,
        ])
        expect(state.isDirty.value).toBeFalsy()
    })

    it("refreshes the source when a clean delete or restore changes it", async () => {
        expect.hasAssertions()
        const state = await edit()
        const changedSource = { ...rosterView, name: "usp_Leave", kind: "Procedure" as const }
        service.getSource.mockResolvedValueOnce(changedSource)
        service.remove.mockResolvedValue({ ...deleted, report: { ...deleted.report, source: "usp_Leave" } })

        await state.setDeleted(true)

        expect(service.getSource).toHaveBeenLastCalledWith("usp_Leave")
        expect(state.source.value).toStrictEqual(changedSource)
    })

    it("keeps unsaved edits when restoring, and the form's own version with them", async () => {
        expect.hasAssertions()
        const state = await edit()
        const originalVersion = state.form.value.lastModifiedOn
        service.restore.mockResolvedValue({
            ...saved,
            modifiedOn: "2026-11-16T11:00:00",
            report: { ...rosterReport, lastModifiedOn: "2026-11-16T11:00:00" },
        })
        state.form.value = { ...state.form.value, title: "Mine" }

        await state.setDeleted(false)

        // The version stays the one the form was last loaded with, not restore's newer one, so a
        // save of "Mine" is caught as a conflict instead of silently overwriting what changed since.
        expect([state.form.value.title, state.form.value.lastModifiedOn, state.isDirty.value]).toStrictEqual([
            "Mine",
            originalVersion,
            true,
        ])
        // Edits pending means the source isn't refreshed either, only the next load would.
        expect(service.getSource).toHaveBeenCalledOnce()
    })

    it("does nothing when the request fails or the report isn't saved yet", async () => {
        expect.hasAssertions()
        const state = await edit()
        service.remove.mockResolvedValue(null)
        await state.setDeleted(true)
        const fresh = await edit(null)
        await fresh.setDeleted(true)

        expect([state.definition.value?.deletedOn, service.remove.mock.calls.length]).toStrictEqual([null, 1])
    })

    it("does nothing when a restore fails", async () => {
        expect.hasAssertions()
        const state = await edit()
        service.restore.mockResolvedValue(null)

        await state.setDeleted(false)

        expect(state.definition.value).toStrictEqual(saved)
    })

    it("ignores a delete or restore sent while one is already in flight", async () => {
        expect.hasAssertions()
        const state = await edit()
        const pending = deferred<ReportAdminDefinition | null>()
        service.remove.mockReturnValueOnce(pending.promise)

        const first = state.setDeleted(true)
        expect(state.deleting.value).toBeTruthy()
        // Sent while the first delete is still in flight: a second delete, and a restore, could
        // otherwise reach the server in any order and undo whichever one lost the race, which
        // discarding a stale reply here can't take back.
        await state.setDeleted(true)
        await state.setDeleted(false)
        pending.resolve(deleted)
        await first

        expect([
            state.deleting.value,
            service.remove.mock.calls.length,
            service.restore.mock.calls.length,
        ]).toStrictEqual([false, 1, 0])
    })

    it("ignores a save sent while a delete is still in flight", async () => {
        expect.hasAssertions()
        const state = await edit()
        const pending = deferred<ReportAdminDefinition | null>()
        service.remove.mockReturnValueOnce(pending.promise)

        const deleting = state.setDeleted(true)
        await state.save()
        pending.resolve(deleted)
        await deleting

        expect(service.save).not.toHaveBeenCalled()
        expect(state.definition.value?.deletedOn).toBe(deleted.deletedOn)
    })
})
