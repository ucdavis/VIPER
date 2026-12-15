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

    it("shows the error when the log fails to load", async () => {
        vi.mocked(AuditLogService.getLog).mockResolvedValue({ result: [], success: false, errors: ["Boom"] })
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: AuditLogTab, props: { definition: AUDIT_LOGS[0]! }, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("Boom"))
    })
})
