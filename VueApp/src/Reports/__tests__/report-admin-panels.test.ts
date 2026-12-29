import { flushPromises, mount } from "@vue/test-utils"
import { Quasar } from "quasar"
import ReportAdminPermissions from "../components/ReportAdminPermissions.vue"
import ReportAdminPreview from "../components/ReportAdminPreview.vue"
import ReportAdminHistory from "../components/ReportAdminHistory.vue"
import ReportAdminStatus from "../components/ReportAdminStatus.vue"
import ReportBuilderTable from "@/shared/report-builder/ReportBuilderTable.vue"
import ReportChoiceField from "@/shared/report-builder/ReportChoiceField.vue"
import { reportAdminService } from "../admin/report-admin-service"
import { rosterReport, saved } from "./report-admin-fixtures"
import { deferred } from "./deferred"
import type { ReportHistoryVersion, ReportParameterEdit } from "../admin/report-admin-types"

vi.mock("../admin/report-admin-service", () => ({
    reportAdminService: {
        searchPermissions: vi.fn<(...args: unknown[]) => unknown>(),
        preview: vi.fn<(...args: unknown[]) => unknown>(),
        getHistory: vi.fn<(...args: unknown[]) => unknown>(),
        getVersion: vi.fn<(...args: unknown[]) => unknown>(),
    },
}))
const { mockConfirm } = vi.hoisted(() => ({ mockConfirm: vi.fn<(...args: unknown[]) => Promise<boolean>>() }))
vi.mock("@/composables/use-confirm-dialog", () => ({ useConfirmDialog: () => ({ confirmAction: mockConfirm }) }))

const service = vi.mocked(reportAdminService)
const global = {
    plugins: [[Quasar, {}]] as [typeof Quasar, object][],
    stubs: { RouterLink: { template: "<a><slot /></a>" } },
}

function button(wrapper: ReturnType<typeof mount>, text: string) {
    return wrapper.findAll("button").find((candidate) => candidate.text().includes(text))
}

describe("report permissions section", () => {
    it("searches RAPS as the admin types", async () => {
        expect.hasAssertions()
        service.searchPermissions.mockResolvedValue([{ permission: "SVMSecure.Effort", description: "Effort" }])
        const wrapper = mount(ReportAdminPermissions, { props: { modelValue: [] }, global })
        const select = wrapper.findComponent({ name: "QSelect" })

        select.vm.$emit("filter", "eff", (update: () => void) => update(), vi.fn<() => void>())
        await flushPromises()

        expect(service.searchPermissions).toHaveBeenCalledWith("eff")
        expect(select.props("options")).toStrictEqual([{ permission: "SVMSecure.Effort", description: "Effort" }])

        select.vm.$emit("update:modelValue", ["SVMSecure.Effort"])

        expect(wrapper.emitted("update:modelValue")).toStrictEqual([[["SVMSecure.Effort"]]])
    })

    it("warns about chosen permissions RAPS no longer has", () => {
        expect.hasAssertions()

        const one = mount(ReportAdminPermissions, {
            props: { modelValue: ["SVMSecure.Gone"], missing: ["SVMSecure.Gone"] },
            global,
        })
        const two = mount(ReportAdminPermissions, { props: { modelValue: ["A", "B"], missing: ["A", "B"] }, global })
        const removed = mount(ReportAdminPermissions, {
            props: { modelValue: [], missing: ["SVMSecure.Gone"] },
            global,
        })

        expect(one.text()).toContain("RAPS no longer has SVMSecure.Gone, so nobody holds it. Remove it before")
        expect(two.text()).toContain("A, B, so nobody holds them. Remove them")
        expect(removed.text()).not.toContain("no longer has")
    })

    // QSelect virtualizes its option list, which jsdom's layout never populates, so a mount of the
    // real component never renders the #option/#no-option slots. Stub QSelect to render them
    // directly instead.
    const QSelectStub = {
        name: "QSelect",
        props: ["options"],
        template: `
            <div>
                <template v-if="options.length === 0"><slot name="no-option" /></template>
                <template v-for="opt in options" :key="opt.permission">
                    <slot name="option" :opt="opt" :item-props="{}" />
                </template>
            </div>
        `,
    }
    const stubbedGlobal = { ...global, stubs: { ...global.stubs, QSelect: QSelectStub } }

    it("shows each matching permission, with its description when it has one", async () => {
        expect.hasAssertions()
        service.searchPermissions.mockResolvedValue([
            { permission: "SVMSecure.Effort", description: "Effort access" },
            { permission: "SVMSecure.CTS", description: null },
        ])
        const wrapper = mount(ReportAdminPermissions, { props: { modelValue: [] }, global: stubbedGlobal })

        wrapper
            .findComponent({ name: "QSelect" })
            .vm.$emit("filter", "s", (update: () => void) => update(), vi.fn<() => void>())
        await flushPromises()

        expect(wrapper.text()).toContain("SVMSecure.Effort")
        expect(wrapper.text()).toContain("Effort access")
        expect(wrapper.text()).toContain("SVMSecure.CTS")
    })

    it("says when nothing matches", () => {
        expect.hasAssertions()

        const wrapper = mount(ReportAdminPermissions, { props: { modelValue: [] }, global: stubbedGlobal })

        expect(wrapper.text()).toContain("No matching RAPS permissions")
    })
})

describe("report preview section", () => {
    const page = { columns: [], rows: [{ Name: "Ada" }], page: 1, perPage: 50, totalRows: 75, truncated: false }

    it("previews the unsaved report from the first page", async () => {
        expect.hasAssertions()
        service.preview.mockResolvedValue({ result: page, errors: [] })
        const wrapper = mount(ReportAdminPreview, { props: { report: rosterReport }, global })

        await button(wrapper, "Preview")?.trigger("click")
        await flushPromises()

        expect(service.preview).toHaveBeenCalledWith(rosterReport, expect.objectContaining({ page: 1, perPage: null }))
        expect(wrapper.findComponent(ReportBuilderTable).props("pagination")).toMatchObject({ page: 1, rowsNumber: 75 })
    })

    it("pages and sorts the preview", async () => {
        expect.hasAssertions()
        service.preview.mockResolvedValueOnce({ result: { ...page, totalRows: null }, errors: [] })
        const wrapper = mount(ReportAdminPreview, { props: { report: rosterReport }, global })
        await button(wrapper, "Preview")?.trigger("click")
        await flushPromises()

        service.preview.mockResolvedValue({ result: { ...page, page: 2, totalRows: null }, errors: [] })
        wrapper
            .findComponent(ReportBuilderTable)
            .vm.$emit("request", { page: 2, rowsPerPage: 50, sortBy: "Name", descending: true })
        await flushPromises()

        expect(service.preview).toHaveBeenLastCalledWith(
            rosterReport,
            expect.objectContaining({ page: 2, sortBy: "Name", sortDescending: true }),
        )
        // The server's own reported page (2), one row short of a full 50-row page, so the total
        // is the 50 rows before it plus this page's 1 - no sentinel added for a partial page.
        expect(wrapper.findComponent(ReportBuilderTable).props("pagination")).toMatchObject({ page: 2, rowsNumber: 51 })
    })

    it("lists why the preview couldn't run", async () => {
        expect.hasAssertions()
        service.preview.mockResolvedValue({ result: null, errors: ["Show at least one column."] })
        const wrapper = mount(ReportAdminPreview, { props: { report: rosterReport }, global })

        await button(wrapper, "Preview")?.trigger("click")
        await flushPromises()

        expect(wrapper.text()).toContain("Show at least one column.")
        expect(wrapper.findComponent(ReportBuilderTable).exists()).toBeFalsy()
    })

    it("keeps only the last preview request's reply", async () => {
        expect.hasAssertions()
        service.preview.mockResolvedValueOnce({ result: page, errors: [] })
        const wrapper = mount(ReportAdminPreview, { props: { report: rosterReport }, global })
        await button(wrapper, "Preview")?.trigger("click")
        await flushPromises()

        const first = deferred<{ result: null; errors: string[] }>()
        const second = deferred<{ result: typeof page; errors: [] }>()
        service.preview.mockReturnValueOnce(first.promise).mockReturnValueOnce(second.promise)
        const table = wrapper.findComponent(ReportBuilderTable)
        table.vm.$emit("request", { page: 2, rowsPerPage: 50, sortBy: null, descending: false })
        table.vm.$emit("request", { page: 3, rowsPerPage: 50, sortBy: null, descending: false })

        second.resolve({ result: { ...page, page: 3 }, errors: [] })
        await flushPromises()
        first.resolve({ result: null, errors: ["stale"] })
        await flushPromises()

        expect(wrapper.text()).not.toContain("stale")
        expect(wrapper.findComponent(ReportBuilderTable).props("pagination")).toMatchObject({ page: 3 })
    })

    it("drops a sort on a column the admin removed, instead of repeating the same failure", async () => {
        expect.hasAssertions()
        service.preview.mockResolvedValue({ result: page, errors: [] })
        const wrapper = mount(ReportAdminPreview, {
            props: { report: { ...rosterReport, columns: [] } },
            global,
        })
        await button(wrapper, "Preview")?.trigger("click")
        await flushPromises()
        wrapper
            .findComponent(ReportBuilderTable)
            .vm.$emit("request", { page: 1, rowsPerPage: 50, sortBy: "Name", descending: true })
        await flushPromises()
        await button(wrapper, "Preview")?.trigger("click")
        await flushPromises()

        expect(service.preview).toHaveBeenLastCalledWith(
            expect.anything(),
            expect.objectContaining({ sortBy: null, sortDescending: false }),
        )
    })

    it("hides the rows-per-page choice, since the preview's page size is fixed", async () => {
        expect.hasAssertions()
        service.preview.mockResolvedValue({ result: page, errors: [] })
        const wrapper = mount(ReportAdminPreview, { props: { report: rosterReport }, global })
        await button(wrapper, "Preview")?.trigger("click")
        await flushPromises()

        expect(wrapper.findComponent(ReportBuilderTable).props("fixedPageSize")).toBeTruthy()
    })

    it("adds the full-page sentinel when the total is unknown, but not for a partial page", async () => {
        expect.hasAssertions()
        const fullPage = {
            columns: [],
            rows: Array.from({ length: 50 }, (_, i) => ({ Name: `Row ${i}` })),
            page: 1,
            perPage: 50,
            totalRows: null,
            truncated: false,
        }
        service.preview.mockResolvedValue({ result: fullPage, errors: [] })
        const wrapper = mount(ReportAdminPreview, { props: { report: rosterReport }, global })
        await button(wrapper, "Preview")?.trigger("click")
        await flushPromises()

        // A full 50-row page with no known total still offers a next page (the shared sentinel
        // from use-report-builder.ts), unlike the preview's own ad hoc formula, which reported
        // exactly 50 and disabled Next.
        expect(wrapper.findComponent(ReportBuilderTable).props("pagination")).toMatchObject({ rowsNumber: 51 })

        service.preview.mockResolvedValue({
            result: { ...fullPage, page: 2, rows: [{ Name: "Row 50" }], totalRows: null },
            errors: [],
        })
        wrapper
            .findComponent(ReportBuilderTable)
            .vm.$emit("request", { page: 2, rowsPerPage: 50, sortBy: null, descending: false })
        await flushPromises()

        // Page 2 came back with just 1 row (fewer than a full page), so there's no later page.
        expect(wrapper.findComponent(ReportBuilderTable).props("pagination")).toMatchObject({ rowsNumber: 51 })
    })

    it("disables sorting and clears a stale sort for a procedure that pages itself in SQL", async () => {
        expect.hasAssertions()
        service.preview.mockResolvedValue({ result: page, errors: [] })
        const wrapper = mount(ReportAdminPreview, {
            props: { report: rosterReport, selfPaging: true },
            global,
        })
        await button(wrapper, "Preview")?.trigger("click")
        await flushPromises()

        expect(wrapper.findComponent(ReportBuilderTable).props("canSort")).toBeFalsy()

        // A sort set despite that (the table is stubbed for the emit, so it isn't stopped by
        // canSort being false) must still not be sent, or ReportRunService.Sort() would reject it
        // and remove the table, same as the real viewer does for this kind of source.
        wrapper
            .findComponent(ReportBuilderTable)
            .vm.$emit("request", { page: 1, rowsPerPage: 50, sortBy: "Name", descending: true })
        await flushPromises()

        expect(service.preview).toHaveBeenLastCalledWith(
            expect.anything(),
            expect.objectContaining({ sortBy: null, sortDescending: false }),
        )
    })
})

describe("report preview parameter form", () => {
    const page = { columns: [], rows: [{ Name: "Ada" }], page: 1, perPage: 50, totalRows: 75, truncated: false }
    const awardYear: ReportParameterEdit = {
        name: "AwardYear",
        label: "Award year",
        type: "Number",
        operator: "Equals",
        required: true,
        defaultValue: null,
        choicesSource: null,
        choicesList: null,
        binding: "UserInput",
    }

    it("lets the admin fill in a required parameter so the preview can run", async () => {
        expect.hasAssertions()
        service.preview.mockResolvedValue({ result: page, errors: [] })
        const wrapper = mount(ReportAdminPreview, {
            props: { report: { ...rosterReport, parameters: [awardYear] } },
            global,
        })

        await wrapper.find("input").setValue("2026")
        await button(wrapper, "Preview")?.trigger("click")
        await flushPromises()

        expect(service.preview).toHaveBeenCalledWith(
            expect.anything(),
            expect.objectContaining({ parameters: { AwardYear: ["2026"] } }),
        )
    })

    it("seeds the parameter form with each parameter's configured default", async () => {
        expect.hasAssertions()
        service.preview.mockResolvedValue({ result: page, errors: [] })
        const wrapper = mount(ReportAdminPreview, {
            props: { report: { ...rosterReport, parameters: [{ ...awardYear, defaultValue: "2025" }] } },
            global,
        })

        expect((wrapper.find("input").element as HTMLInputElement).value).toBe("2025")

        await button(wrapper, "Preview")?.trigger("click")
        await flushPromises()

        expect(service.preview).toHaveBeenCalledWith(
            expect.anything(),
            expect.objectContaining({ parameters: { AwardYear: ["2025"] } }),
        )
    })

    it("previews a choice parameter whose choices need a database it can't reach, as free text", () => {
        expect.hasAssertions()
        const wrapper = mount(ReportAdminPreview, {
            props: {
                report: {
                    ...rosterReport,
                    parameters: [{ ...awardYear, type: "Choice", choicesSource: "DeptList", choicesList: null }],
                },
            },
            global,
        })

        expect(wrapper.findComponent(ReportChoiceField).exists()).toBeFalsy()
        expect(wrapper.find("input").exists()).toBeTruthy()
    })

    it("splits a free-text MultiChoice field's typed value by comma when previewing", async () => {
        expect.hasAssertions()
        service.preview.mockResolvedValue({ result: page, errors: [] })
        const multi: ReportParameterEdit = {
            ...awardYear,
            name: "Dept",
            type: "MultiChoice",
            required: false,
            choicesSource: "DeptList",
            choicesList: null,
        }
        const wrapper = mount(ReportAdminPreview, {
            props: { report: { ...rosterReport, parameters: [multi] } },
            global,
        })

        // No known choices to drive a multi-select from, so it's still one text field, but it
        // must keep standing for more than one value.
        expect(wrapper.findComponent(ReportChoiceField).exists()).toBeFalsy()
        await wrapper.find("input").setValue("VME, PMI")
        await button(wrapper, "Preview")?.trigger("click")
        await flushPromises()

        expect(service.preview).toHaveBeenCalledWith(
            expect.anything(),
            expect.objectContaining({ parameters: { Dept: ["VME", "PMI"] } }),
        )
    })

    it("reseeds a parameter's value when its type changes, since the old value may be the wrong shape", async () => {
        expect.hasAssertions()
        const textParam: ReportParameterEdit = { ...awardYear, name: "Dept", type: "Text", defaultValue: null }
        const wrapper = mount(ReportAdminPreview, {
            props: { report: { ...rosterReport, parameters: [textParam] } },
            global,
        })
        await wrapper.find("input").setValue("Smith")

        await wrapper.setProps({
            report: {
                ...rosterReport,
                parameters: [
                    {
                        ...textParam,
                        type: "MultiChoice",
                        choicesList: [
                            { value: "A", label: "A" },
                            { value: "B", label: "B" },
                        ],
                    },
                ],
            },
        })

        // "Smith", a scalar string, would be the wrong shape for a MultiChoice field's array.
        expect(wrapper.findComponent(ReportChoiceField).props("modelValue")).toStrictEqual([])
    })

    it("shows no parameter field for one the report fills in itself", () => {
        expect.hasAssertions()
        const wrapper = mount(ReportAdminPreview, {
            props: {
                report: { ...rosterReport, parameters: [{ ...awardYear, binding: "CurrentUserLoginId" }] },
            },
            global,
        })

        expect(wrapper.find("input").exists()).toBeFalsy()
    })

    it("keeps a value the admin already typed when another parameter is added", async () => {
        expect.hasAssertions()
        service.preview.mockResolvedValue({ result: page, errors: [] })
        const wrapper = mount(ReportAdminPreview, {
            props: { report: { ...rosterReport, parameters: [awardYear] } },
            global,
        })
        await wrapper.find("input").setValue("2026")

        await wrapper.setProps({
            report: {
                ...rosterReport,
                parameters: [awardYear, { ...awardYear, name: "MinAmount", defaultValue: "100" }],
            },
        })
        await button(wrapper, "Preview")?.trigger("click")
        await flushPromises()

        expect(service.preview).toHaveBeenCalledWith(
            expect.anything(),
            expect.objectContaining({ parameters: { AwardYear: ["2026"], MinAmount: ["100"] } }),
        )
    })
})

describe("report history section", () => {
    it("lists the versions and loads one into the form", async () => {
        expect.hasAssertions()
        service.getHistory.mockResolvedValue([
            { id: 9, action: "Updated", changedOn: "2026-11-16T09:30:00", changedBy: "jdoe" },
            { id: 8, action: null, changedOn: null, changedBy: null },
        ])
        service.getVersion.mockResolvedValue({
            version: { id: 9, action: "Updated", changedOn: null, changedBy: null },
            report: rosterReport,
        })
        const wrapper = mount(ReportAdminHistory, { props: { reportId: 4 }, global })

        await button(wrapper, "Show earlier versions")?.trigger("click")
        await flushPromises()
        await button(wrapper, "Load into form")?.trigger("click")
        await flushPromises()

        expect(wrapper.text()).toContain("11/16/2026 9:30 AM by jdoe")
        expect(wrapper.text()).toContain("Saved")
        expect(wrapper.emitted("load")).toStrictEqual([[rosterReport]])
    })

    it("says when the history or a version can't be read", async () => {
        expect.hasAssertions()
        service.getHistory.mockResolvedValueOnce(null)
        const failed = mount(ReportAdminHistory, { props: { reportId: 4 }, global })
        await button(failed, "Show earlier versions")?.trigger("click")
        await flushPromises()
        service.getHistory.mockResolvedValueOnce([{ id: 9, action: "Created", changedOn: null, changedBy: null }])
        service.getVersion.mockResolvedValue({
            version: { id: 9, action: "Created", changedOn: null, changedBy: null },
            report: null,
        })
        const unreadable = mount(ReportAdminHistory, { props: { reportId: 4 }, global })
        await button(unreadable, "Show earlier versions")?.trigger("click")
        await flushPromises()
        await button(unreadable, "Load into form")?.trigger("click")
        await flushPromises()

        expect(failed.text()).toContain("The history couldn't be loaded.")
        expect(unreadable.text()).toContain("That version can't be read.")
        expect(unreadable.emitted("load")).toBeUndefined()
    })

    it("ignores an older selection's response arriving after a newer one", async () => {
        expect.hasAssertions()
        service.getHistory.mockResolvedValue([
            { id: 9, action: "Updated", changedOn: null, changedBy: null },
            { id: 8, action: "Created", changedOn: null, changedBy: null },
        ])
        const slow = deferred<ReportHistoryVersion | null>()
        service.getVersion.mockReturnValueOnce(slow.promise)
        const wrapper = mount(ReportAdminHistory, { props: { reportId: 4 }, global })
        await button(wrapper, "Show earlier versions")?.trigger("click")
        await flushPromises()
        const loadButtons = wrapper.findAll("button").filter((candidate) => candidate.text().includes("Load into form"))

        await loadButtons[0]?.trigger("click")
        service.getVersion.mockResolvedValue({
            version: { id: 8, action: "Created", changedOn: null, changedBy: null },
            report: { ...rosterReport, title: "Eight" },
        })
        await loadButtons[1]?.trigger("click")
        await flushPromises()
        slow.resolve({
            version: { id: 9, action: "Updated", changedOn: null, changedBy: null },
            report: { ...rosterReport, title: "Nine" },
        })
        await flushPromises()

        expect(wrapper.emitted("load")).toStrictEqual([[{ ...rosterReport, title: "Eight" }]])
    })
})

describe("report status bar", () => {
    it("shows who changed it last and deletes after confirming", async () => {
        expect.hasAssertions()
        mockConfirm.mockResolvedValueOnce(false).mockResolvedValueOnce(true)
        const wrapper = mount(ReportAdminStatus, { props: { definition: saved, pending: false }, global })

        await button(wrapper, "Delete")?.trigger("click")
        await flushPromises()
        await button(wrapper, "Delete")?.trigger("click")
        await flushPromises()

        expect(wrapper.text()).toContain("Last changed 11/16/2026 9:30 AM by jdoe")
        expect(wrapper.emitted("delete")).toHaveLength(1)
    })

    it("explains and restores a deleted report", async () => {
        expect.hasAssertions()
        const wrapper = mount(ReportAdminStatus, {
            props: {
                definition: { ...saved, deletedOn: "2026-11-16T10:00:00", deletedBy: "admin", modifiedBy: null },
                pending: false,
            },
            global,
        })

        await button(wrapper, "Restore")?.trigger("click")

        expect(wrapper.text()).toContain("This report was deleted by admin")
        expect(wrapper.text()).toContain("Last changed 11/16/2026 9:30 AM")
        expect(wrapper.emitted("restore")).toHaveLength(1)
    })

    it("shows nothing for a report that isn't saved yet", () => {
        expect.hasAssertions()

        expect(mount(ReportAdminStatus, { props: { definition: null, pending: false }, global }).text()).toBe("")
    })

    it("disables delete and restore while one is already in flight", () => {
        expect.hasAssertions()
        const wrapper = mount(ReportAdminStatus, { props: { definition: saved, pending: true }, global })

        const deleteButton = wrapper
            .findAllComponents({ name: "QBtn" })
            .find((candidate) => candidate.props("label") === "Delete")
        expect(deleteButton?.props("disable")).toBeTruthy()
    })
})
