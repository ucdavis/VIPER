import { flushPromises } from "@vue/test-utils"
import { AuditLogService } from "../services/audit-log-service"
import { PageDataService } from "../services/page-data-service"
import AuditLogTab from "../components/AuditLogTab.vue"
import { AUDIT_LOGS } from "../constants/audit-logs"
import { createTestWrapper, setupTest } from "./test-utils"

vi.mock("../services/audit-log-service")
vi.mock("../services/page-data-service")

const externshipLog = AUDIT_LOGS.find((log) => log.key === "external-requests")!

describe("audit log tabs", () => {
    beforeEach(() => {
        vi.mocked(PageDataService.getPageData).mockResolvedValue({
            currentGradYear: 2026,
            currentSelectionYear: 2027,
            availableGradYears: [2026, 2027],
        })
        vi.mocked(AuditLogService.getLog).mockResolvedValue({ result: [], success: true, errors: [] })
        vi.mocked(AuditLogService.getLogOptions).mockResolvedValue({ result: {}, success: true, errors: [] })
    })

    it("splits the externship action filter into area and action parameters", () => {
        expect(externshipLog.toParams?.({ areaAction: "Externship|Create", gradYear: 2027 })).toStrictEqual({
            gradYear: 2027,
            area: "Externship",
            action: "Create",
        })
        expect(externshipLog.toParams?.({ areaAction: null })).toStrictEqual({ area: null, action: null })
    })

    it("loads the externship log for the student selection year by default", async () => {
        const { router } = setupTest()

        createTestWrapper({ component: AuditLogTab, props: { definition: externshipLog }, router })

        await vi.waitFor(() =>
            expect(AuditLogService.getLog).toHaveBeenLastCalledWith(
                "external-requests",
                expect.objectContaining({ gradYear: 2027 }),
            ),
        )
        expect(AuditLogService.getLogOptions).toHaveBeenCalledWith("external-requests", { gradYear: 2027 })
    })

    it("starts the externship log two months back, and shows all of it once Date From is cleared", async () => {
        vi.useFakeTimers({ toFake: ["Date"], now: new Date(2027, 0, 15) })
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: AuditLogTab, props: { definition: externshipLog }, router })
        vi.useRealTimers()
        const lastFrom = () => vi.mocked(AuditLogService.getLog).mock.lastCall?.[1]?.from
        await vi.waitFor(() => expect(lastFrom()).toBe("2026-11-15"))

        const from = wrapper.findAllComponents({ name: "QInput" }).find((i) => i.props("label") === "Date From")!
        from.vm.$emit("update:modelValue", null)

        await vi.waitFor(() => expect(lastFrom()).toBeNull())
    })

    it("drops the previous year's students when the year changes", async () => {
        vi.mocked(AuditLogService.getLogOptions).mockResolvedValue({
            result: { students: [{ mothraId: "A", displayName: "Old Student" }] },
            success: true,
            errors: [],
        })
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: AuditLogTab, props: { definition: externshipLog }, router })
        const select = (label: string) =>
            wrapper.findAllComponents({ name: "QSelect" }).find((s) => s.props("label") === label)!
        await vi.waitFor(() =>
            expect([...(select("Student").props("options") as unknown[])]).toStrictEqual([
                { label: "Old Student", value: "A" },
            ]),
        )

        vi.mocked(AuditLogService.getLogOptions).mockResolvedValue({ result: {}, success: false, errors: ["Boom"] })
        select("Grad Year").vm.$emit("update:modelValue", 2026)

        await vi.waitFor(() => expect(wrapper.text()).toContain("Boom"))
        expect(select("Student").props("options")).toHaveLength(0)
    })

    it("drops the chosen student when going from all years to one year", async () => {
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: AuditLogTab, props: { definition: externshipLog }, router })
        const select = (label: string) =>
            wrapper.findAllComponents({ name: "QSelect" }).find((s) => s.props("label") === label)!
        await vi.waitFor(() => expect(select("Grad Year").props("modelValue")).toBe(2027))
        select("Grad Year").vm.$emit("update:modelValue", null)
        await vi.waitFor(() => expect(AuditLogService.getLogOptions).toHaveBeenLastCalledWith("external-requests", {}))
        select("Student").vm.$emit("update:modelValue", "A")
        await vi.waitFor(() => expect(select("Student").props("modelValue")).toBe("A"))

        select("Grad Year").vm.$emit("update:modelValue", 2026)

        await vi.waitFor(() => expect(select("Student").props("modelValue")).toBeNull())
    })

    it("drops a student chosen before the default year arrives", async () => {
        type PageData = Awaited<ReturnType<typeof PageDataService.getPageData>>
        let finishPageData: (data: PageData) => void
        const pending = new Promise<PageData>((resolve) => {
            finishPageData = resolve
        })
        vi.mocked(PageDataService.getPageData).mockReturnValue(pending)
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: AuditLogTab, props: { definition: externshipLog }, router })
        const select = (label: string) =>
            wrapper.findAllComponents({ name: "QSelect" }).find((s) => s.props("label") === label)!
        select("Student").vm.$emit("update:modelValue", "A")
        await vi.waitFor(() => expect(select("Student").props("modelValue")).toBe("A"))

        finishPageData!({ currentGradYear: 2026, currentSelectionYear: 2027, availableGradYears: [2026, 2027] })

        await vi.waitFor(() => expect(select("Grad Year").props("modelValue")).toBe(2027))
        expect(select("Student").props("modelValue")).toBeNull()
    })

    it("announces how many entries the filters found", async () => {
        vi.mocked(AuditLogService.getLog).mockResolvedValue({ result: [{ id: 1 }], success: true, errors: [] })
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: AuditLogTab, props: { definition: externshipLog }, router })

        await vi.waitFor(() => expect(wrapper.find("[aria-live='polite']").text()).toBe("1 entry shown"))
    })

    it("says so when the grad years fail to load", async () => {
        vi.mocked(PageDataService.getPageData).mockRejectedValue(new Error("down"))
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: AuditLogTab, props: { definition: externshipLog }, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("The grad years could not be loaded"))
    })

    it("drops rows for the old filters that arrive just after a filter change", async () => {
        type LogResponse = Awaited<ReturnType<typeof AuditLogService.getLog>>
        // Holds every request, as the year default can start more than one load
        const finishes: ((response: LogResponse) => void)[] = []
        vi.mocked(AuditLogService.getLog).mockImplementation(
            () =>
                new Promise<LogResponse>((resolve) => {
                    finishes.push(resolve)
                }),
        )
        const { router } = setupTest()
        const definition = AUDIT_LOGS.find((log) => log.key === "admin")!
        const wrapper = createTestWrapper({ component: AuditLogTab, props: { definition }, router })
        const table = () => wrapper.findComponent({ name: "QTable" })
        await vi.waitFor(() => expect(AuditLogService.getLog).toHaveBeenCalled())

        const from = wrapper.findAllComponents({ name: "QInput" }).find((i) => i.props("label") === "Date From")!
        from.vm.$emit("update:modelValue", "2026-01-01")
        const stale = [...finishes]
        await flushPromises()
        for (const finish of stale) finish({ result: [{ id: 1 }], success: true, errors: [] })
        await flushPromises()

        expect(table().props("rows")).toHaveLength(0)
        expect(table().props("loading")).toBeTruthy()
        await vi.waitFor(() => {
            for (const finish of finishes.slice(stale.length)) finish({ result: [], success: true, errors: [] })
            expect(table().props("loading")).toBeFalsy()
        })
    })

    it("filters the management log by rotation", async () => {
        vi.mocked(AuditLogService.getLogOptions).mockResolvedValue({
            result: { rotations: [{ rotationId: 7, name: "Surgery A" }] },
            success: true,
            errors: [],
        })
        const { router } = setupTest()
        const definition = AUDIT_LOGS.find((log) => log.key === "admin")!
        const wrapper = createTestWrapper({ component: AuditLogTab, props: { definition }, router })
        const rotation = () =>
            wrapper.findAllComponents({ name: "QSelect" }).find((s) => s.props("label") === "Rotation")!
        await vi.waitFor(() => expect(rotation().props("options")).toHaveLength(1))

        rotation().vm.$emit("update:modelValue", 7)

        await vi.waitFor(() =>
            expect(AuditLogService.getLog).toHaveBeenLastCalledWith(
                "admin",
                expect.objectContaining({ rotationId: 7 }),
            ),
        )
    })

    it("keeps paging on the management table", async () => {
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: AuditLogTab, props: { definition: AUDIT_LOGS[0]! }, router })
        await flushPromises()

        expect(wrapper.findComponent({ name: "QTable" }).props("pagination")).toStrictEqual(
            expect.objectContaining({ rowsPerPage: 25 }),
        )
    })

    it("says so when the newest 2500 entries are all that is shown", async () => {
        vi.mocked(AuditLogService.getLog).mockResolvedValue({
            result: Array.from({ length: 2500 }, (_, id) => ({ id })),
            success: true,
            errors: [],
        })
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: AuditLogTab, props: { definition: externshipLog }, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("Narrow the filters to see older ones."))
    })

    it("flags a date range that ends before it starts", async () => {
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: AuditLogTab, props: { definition: externshipLog }, router })
        const date = (label: string) =>
            wrapper.findAllComponents({ name: "QInput" }).find((i) => i.props("label") === label)!

        date("Date From").vm.$emit("update:modelValue", "2026-02-01")
        date("Date To").vm.$emit("update:modelValue", "2026-01-01")
        await flushPromises()

        expect(date("Date To").props("errorMessage")).toBe("Date To is before Date From.")
    })

    it("searches the loaded rows by any column", async () => {
        vi.mocked(AuditLogService.getLog).mockResolvedValue({
            result: [
                { id: 1, area: "didactic", message: "Added didactic Surgery" },
                { id: 2, area: "gradeMode", message: "Set to Letter Only" },
            ],
            success: true,
            errors: [],
        })
        const { router } = setupTest()
        const definition = AUDIT_LOGS.find((log) => log.key === "admin")!
        const wrapper = createTestWrapper({ component: AuditLogTab, props: { definition }, router })
        await vi.waitFor(() => expect(wrapper.find("[aria-live='polite']").text()).toBe("2 entries shown"))

        const search = wrapper.findAllComponents({ name: "QInput" }).find((i) => i.props("label") === "Search")!
        search.vm.$emit("update:modelValue", "surgery")
        await flushPromises()

        expect(wrapper.find("[aria-live='polite']").text()).toBe("1 entry shown")

        // The column shows "Grade mode" for the stored "gradeMode"
        search.vm.$emit("update:modelValue", "grade mode")
        await flushPromises()

        expect(wrapper.find("[aria-live='polite']").text()).toBe("1 entry shown")
    })

    it("shows the error when the log fails to load", async () => {
        vi.mocked(AuditLogService.getLog).mockResolvedValue({ result: [], success: false, errors: ["Boom"] })
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: AuditLogTab, props: { definition: AUDIT_LOGS[0]! }, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("Boom"))
    })
})
