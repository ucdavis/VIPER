import { flushPromises } from "@vue/test-utils"
import { DidacticService } from "../services/didactic-service"
import { ManagementService } from "../services/management-service"
import { PageDataService } from "../services/page-data-service"
import { YearSettingsService } from "../services/year-settings-service"
import YearSettingsPage from "../pages/YearSettingsPage.vue"
import WeeksPage from "../pages/WeeksPage.vue"
import type { ManagedWeek, YearSettings } from "../types/management-types"
import { createTestWrapper, setupTest } from "./test-utils"

vi.mock("../services/year-settings-service")
vi.mock("../services/page-data-service")
vi.mock("../services/didactic-service")
vi.mock("../services/management-service")

const mockConfirmAction = vi.fn<(...args: unknown[]) => Promise<boolean>>()
vi.mock("@/composables/use-confirm-dialog", () => ({
    useConfirmDialog: () => ({ confirmAction: (...args: unknown[]) => mockConfirmAction(...args) }),
}))

const year = (gradYear: number): YearSettings => ({
    gradYear,
    openDate: `${gradYear - 1}-01-10T08:00:00`,
    closeDate: `${gradYear - 1}-02-10T17:00:00`,
    numWeeks: 52,
    saStreamCrn: "",
    laStreamCrn: "",
    extRequestOpen: `${gradYear - 1}-03-01T00:00:00`,
    extRequestDeadline: `${gradYear - 1}-04-01T00:00:00`,
    extRequestReopen: `${gradYear - 1}-05-01T00:00:00`,
    defaultGradYear: false,
    defaultSelectionYear: false,
    publishSchedule: false,
})

const week = (weekNum: number, termCode: number): ManagedWeek => ({
    weekId: 10,
    weekNum,
    dateStart: "2026-04-27T00:00:00",
    dateEnd: "2026-05-03T00:00:00",
    termCode,
    startWeek: true,
    extendedRotation: false,
    forcedVacation: false,
    sharedWithGradYears: [],
})
type WeekResponse = Awaited<ReturnType<typeof YearSettingsService.updateWeek>>
type WeeksResponse = Awaited<ReturnType<typeof YearSettingsService.getWeeks>>

function deferred<T>() {
    let finish!: (value: T) => void
    const pending = new Promise<T>((resolve) => {
        finish = resolve
    })
    return { pending, finish }
}

async function startEdit(wrapper: ReturnType<typeof createTestWrapper>) {
    const edit = wrapper.findAll("button").find((b) => b.attributes("aria-label")?.startsWith("Edit"))
    await edit!.trigger("click")
}

describe("year settings and weeks pages", () => {
    beforeEach(() => {
        vi.mocked(PageDataService.getPageData).mockResolvedValue({
            currentGradYear: 2026,
            currentSelectionYear: 2027,
            availableGradYears: [2026, 2027],
        })
        vi.mocked(YearSettingsService.getYears).mockResolvedValue({
            result: [year(2027), year(2026)],
            success: true,
            errors: [],
        })
        vi.mocked(YearSettingsService.getWeeks).mockResolvedValue({ result: [], success: true, errors: [] })
        vi.mocked(YearSettingsService.getExpected).mockResolvedValue({
            result: { saStreamCrn: "11111", laStreamCrn: "22222", numWeeks: 52 },
            success: true,
            errors: [],
        })
        vi.mocked(DidacticService.getDidactics).mockResolvedValue({ result: [], success: true, errors: [] })
        vi.mocked(DidacticService.getCourses).mockResolvedValue({ result: [], success: true, errors: [] })
        vi.mocked(DidacticService.getPrimaryEmphases).mockResolvedValue({ result: [], success: true, errors: [] })
        vi.mocked(ManagementService.getEmphases).mockResolvedValue({ result: [], success: true, errors: [] })
        mockConfirmAction.mockResolvedValue(true)
    })

    const openButton = (wrapper: ReturnType<typeof createTestWrapper>) =>
        wrapper.findAllComponents({ name: "QBtn" }).find((b) => b.props("label") === "Create grad year 2028")

    async function openCreate(wrapper: ReturnType<typeof createTestWrapper>) {
        await vi.waitFor(() => expect(openButton(wrapper)).toBeDefined())
        await openButton(wrapper)!.trigger("click")
    }

    async function submitRollover() {
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: YearSettingsPage, router })
        await openCreate(wrapper)
        wrapper.findAllComponents({ name: "QForm" })[0]!.vm.$emit("submit")
        await flushPromises()
        return { router, wrapper }
    }

    it("does not create the year when the confirmation is cancelled", async () => {
        mockConfirmAction.mockResolvedValue(false)

        await submitRollover()

        expect(YearSettingsService.rollover).not.toHaveBeenCalled()
    })

    it("shows why the year could not be created and lets the manager retry", async () => {
        vi.mocked(YearSettingsService.rollover).mockResolvedValue({
            result: null as never,
            success: false,
            errors: ["Weeks overlap"],
        })

        const { wrapper } = await submitRollover()

        expect(wrapper.text()).toContain("Weeks overlap")
        const create = wrapper.findAllComponents({ name: "QBtn" }).find((b) => b.props("label") === "Create 2028")!
        expect(create.props("loading")).toBeFalsy()
    })

    it("reloads the years and selects the created year", async () => {
        vi.mocked(YearSettingsService.rollover).mockResolvedValue({
            result: { gradYear: 2028, weeksCreated: 50, weeksReused: 2, didacticsCopied: 3, weeklyPrefsCreated: 50 },
            success: true,
            errors: [],
        })

        const { router } = await submitRollover()

        await vi.waitFor(() => expect(router.currentRoute.value.query.year).toBe("2028"))
        expect(YearSettingsService.getYears).toHaveBeenCalledTimes(2)
        // The router uses the shared window history, so later tests start without the year
        await router.replace({ query: {} })
    })

    it("stays on the current year when the reload after a rollover fails", async () => {
        vi.mocked(YearSettingsService.rollover).mockResolvedValue({
            result: { gradYear: 2028, weeksCreated: 50, weeksReused: 2, didacticsCopied: 3, weeklyPrefsCreated: 50 },
            success: true,
            errors: [],
        })
        vi.mocked(YearSettingsService.getYears)
            .mockResolvedValueOnce({ result: [year(2027), year(2026)], success: true, errors: [] })
            .mockResolvedValue({ result: [], success: false, errors: ["Boom"] })

        const { router, wrapper } = await submitRollover()

        await vi.waitFor(() => expect(wrapper.text()).toContain("Boom"))
        expect(router.currentRoute.value.query.year).toBeUndefined()
        expect(wrapper.text()).toContain("Student selection")
    })

    it("keeps the saved values for the year when the reload after a save fails", async () => {
        vi.mocked(YearSettingsService.updateYear).mockResolvedValue({
            result: { ...year(2026), saStreamCrn: "22222" },
            success: true,
            errors: [],
        })
        const { router } = setupTest()
        await router.replace({ query: { year: "2026" } })
        const wrapper = createTestWrapper({ component: YearSettingsPage, router })
        const crn = () => wrapper.find<HTMLInputElement>("input[aria-label='Fall VET433A CRN']")
        await vi.waitFor(() => expect(crn().exists()).toBe(true))
        vi.mocked(YearSettingsService.getYears).mockResolvedValue({ result: [], success: false, errors: ["Boom"] })

        wrapper.findAllComponents({ name: "QForm" })[0]!.vm.$emit("submit")
        await vi.waitFor(() => expect(wrapper.text()).toContain("Boom"))
        await router.replace({ query: { year: "2027" } })
        await router.replace({ query: { year: "2026" } })
        await flushPromises()

        expect(crn().element.value).toBe("22222")
        await router.replace({ query: {} })
    })

    it("keeps the settings form when the reload after a save fails", async () => {
        vi.mocked(YearSettingsService.updateYear).mockResolvedValue({ result: year(2026), success: true, errors: [] })
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: YearSettingsPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Student selection"))
        vi.mocked(YearSettingsService.getYears).mockResolvedValue({ result: [], success: false, errors: ["Boom"] })

        wrapper.findAllComponents({ name: "QForm" })[0]!.vm.$emit("submit")

        await vi.waitFor(() => expect(wrapper.text()).toContain("Boom"))
        expect(wrapper.text()).toContain("Student selection")
    })

    it("shows the create form for the year after the latest one only when asked", async () => {
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: YearSettingsPage, router })
        await vi.waitFor(() => expect(openButton(wrapper)).toBeDefined())
        expect(wrapper.text()).not.toContain("First week starts")

        await openCreate(wrapper)
        expect(wrapper.text()).toContain("First week starts")
        // Pressing Cancel takes the focus from the first field
        const start = wrapper.find("input[aria-label='First week starts *']")
        await start.trigger("focusin")
        await start.trigger("focusout")
        // Quasar handles the blur, then checks the field, in separate timeouts
        await new Promise((resolve) => {
            setTimeout(resolve, 50)
        })
        await flushPromises()
        expect(wrapper.text()).not.toContain("Required")

        await wrapper
            .findAllComponents({ name: "QBtn" })
            .find((b) => b.props("label") === "Cancel")!
            .trigger("click")
        expect(wrapper.text()).not.toContain("First week starts")
    })

    it("shows why the years could not be loaded", async () => {
        vi.mocked(YearSettingsService.getYears).mockResolvedValue({ result: [], success: false, errors: ["Boom"] })
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: YearSettingsPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("Boom"))
    })

    it("shows an old year whose externship dates are blank", async () => {
        const old = { ...year(2026), extRequestOpen: null, extRequestDeadline: null, extRequestReopen: null }
        vi.mocked(YearSettingsService.getYears).mockResolvedValue({ result: [old], success: true, errors: [] })
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: YearSettingsPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("Externship requests"))
    })

    it("keeps the seconds of dates that were not changed", async () => {
        const saved = { ...year(2026), closeDate: "2025-02-10T23:59:59" }
        vi.mocked(YearSettingsService.getYears).mockResolvedValue({ result: [saved], success: true, errors: [] })
        vi.mocked(YearSettingsService.updateYear).mockResolvedValue({ result: saved, success: true, errors: [] })
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: YearSettingsPage, router })
        const input = (label: string) =>
            wrapper.findAllComponents({ name: "QInput" }).find((i) => i.props("label") === label)!
        await vi.waitFor(() => expect(input("Opens *")).toBeDefined())

        input("Opens *").vm.$emit("update:modelValue", "2025-01-11T09:00")
        wrapper.findComponent({ name: "QForm" }).vm.$emit("submit")

        await vi.waitFor(() =>
            expect(YearSettingsService.updateYear).toHaveBeenCalledWith(
                2026,
                expect.objectContaining({ openDate: "2025-01-11T09:00", closeDate: "2025-02-10T23:59:59" }),
            ),
        )
    })

    it("saves a cleared reopen date as null", async () => {
        const saved = year(2026)
        vi.mocked(YearSettingsService.updateYear).mockResolvedValue({ result: saved, success: true, errors: [] })
        const { wrapper, input } = await openChecked()

        await input("Reopen").setValue("")
        wrapper.findComponent({ name: "QForm" }).vm.$emit("submit")

        await vi.waitFor(() =>
            expect(YearSettingsService.updateYear).toHaveBeenCalledWith(
                2026,
                expect.objectContaining({ extRequestDeadline: saved.extRequestDeadline, extRequestReopen: null }),
            ),
        )
    })

    async function openChecked() {
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: YearSettingsPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Fall CRNs and weeks"))
        await flushPromises()
        const input = (label: string) => wrapper.find<HTMLInputElement>(`input[aria-label='${label}']`)
        return { wrapper, input }
    }

    it("flags values that differ from Banner and fills in the expected ones", async () => {
        const { wrapper, input } = await openChecked()
        expect(wrapper.text()).toContain("Fall VET433A CRN: Banner has 11111.")
        expect(wrapper.text()).not.toContain("the Weeks page has")

        await wrapper
            .findAllComponents({ name: "QBtn" })
            .find((b) => b.props("label") === "Use expected values")!
            .trigger("click")

        expect(input("Fall VET433A CRN").element.value).toBe("11111")
        expect(input("Fall VET434A CRN").element.value).toBe("22222")
        expect(wrapper.text()).toContain("The CRNs match Banner")
        expect(YearSettingsService.updateYear).not.toHaveBeenCalled()
    })

    it("names the default year only on other years", async () => {
        vi.mocked(YearSettingsService.getYears).mockResolvedValue({
            result: [
                { ...year(2027), defaultSelectionYear: true },
                { ...year(2026), defaultGradYear: true },
            ],
            success: true,
            errors: [],
        })

        const { wrapper } = await openChecked()
        const labels = wrapper.findAllComponents({ name: "QCheckbox" }).map((c) => c.props("label"))

        expect(labels).toContain("Default grad year")
        expect(labels).toContain("Default student selection year (currently 2027)")
    })

    it("keeps the checked fields disabled until the box is ticked", async () => {
        const { wrapper, input } = await openChecked()
        const labels = ["Fall VET433A CRN", "Fall VET434A CRN", "Number of Weeks *"]
        expect(labels.map((l) => input(l).element.disabled)).toStrictEqual([true, true, true])

        await wrapper.find("[role='checkbox'][aria-label='Edit CRNs and number of weeks']").trigger("click")

        expect(labels.map((l) => input(l).element.disabled)).toStrictEqual([false, false, false])
    })

    it.each([
        ["the course is not in Banner yet", true, "Fall VET433A CRN: nothing in Banner to compare with."],
        ["the check fails", false, "The CRNs and weeks could not be checked."],
    ])("does not claim a match when %s", async (_name, success, message) => {
        vi.mocked(YearSettingsService.getExpected).mockResolvedValue({
            result: { saStreamCrn: null, laStreamCrn: null, numWeeks: 52 },
            success,
            errors: [],
        })

        const { wrapper } = await openChecked()

        expect(wrapper.text()).toContain(message)
        expect(wrapper.text()).not.toContain("match Banner")
    })

    it("loads the weeks of the grad year in the URL", async () => {
        const { router } = setupTest()
        await router.replace({ query: { year: "2027" } })

        createTestWrapper({ component: WeeksPage, router })

        await vi.waitFor(() => expect(YearSettingsService.getWeeks).toHaveBeenCalledWith(2027))
    })

    it("does not say the year has no weeks when they fail to load", async () => {
        vi.mocked(YearSettingsService.getWeeks).mockResolvedValue({ result: [], success: false, errors: ["Offline"] })
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: WeeksPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("The weeks could not be loaded."))
        expect(wrapper.text()).not.toContain("This grad year has no weeks.")
    })

    it("warns which weeks overlap", async () => {
        const next = {
            ...week(3, 202602),
            weekId: 12,
            dateStart: "2026-05-04T00:00:00",
            dateEnd: "2026-05-10T00:00:00",
        }
        vi.mocked(YearSettingsService.getWeeks).mockResolvedValue({
            result: [week(2, 202602), { ...week(1, 202602), weekId: 11 }, next],
            success: true,
            errors: [],
        })
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: WeeksPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("Weeks 1, 2 overlap"))
    })

    it("keeps the new year's rows when a save for the previous year finishes late", async () => {
        vi.mocked(YearSettingsService.getWeeks).mockImplementation(async (gradYear) => ({
            result: [week(gradYear === 2026 ? 52 : 1, 202_602)],
            success: true,
            errors: [],
        }))
        const { pending, finish } = deferred<WeekResponse>()
        vi.mocked(YearSettingsService.updateWeek).mockReturnValue(pending)
        const { router } = setupTest()
        await router.replace({ query: { year: "2026" } })
        const wrapper = createTestWrapper({ component: WeeksPage, router })
        const rows = () => wrapper.findComponent({ name: "QTable" }).props("rows") as ManagedWeek[]
        await vi.waitFor(() => expect(rows()[0]?.weekNum).toBe(52))
        await startEdit(wrapper)
        wrapper.findComponent({ name: "RecordFormDialog" }).vm.$emit("submit")
        await vi.waitFor(() => expect(YearSettingsService.updateWeek).toHaveBeenCalledWith(2026, 10, expect.anything()))

        await router.replace({ query: { year: "2027" } })
        await vi.waitFor(() => expect(rows()[0]?.weekNum).toBe(1))
        finish({ result: week(52, 202_603), success: true, errors: [] })

        await vi.waitFor(() => expect(YearSettingsService.getWeeks).toHaveBeenCalledTimes(3))
        await vi.waitFor(() => expect(rows()[0]?.weekNum).toBe(1))
    })

    it("saves a week to the year it was opened in after the year changes", async () => {
        vi.mocked(YearSettingsService.getWeeks).mockResolvedValue({
            result: [week(52, 202_602)],
            success: true,
            errors: [],
        })
        vi.mocked(YearSettingsService.updateWeek).mockResolvedValue({
            result: week(52, 202_603),
            success: true,
            errors: [],
        })
        const { router } = setupTest()
        await router.replace({ query: { year: "2026" } })
        const wrapper = createTestWrapper({ component: WeeksPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("202602"))
        await startEdit(wrapper)

        await router.replace({ query: { year: "2027" } })
        await vi.waitFor(() => expect(YearSettingsService.getWeeks).toHaveBeenLastCalledWith(2027))
        wrapper.findComponent({ name: "RecordFormDialog" }).vm.$emit("submit")

        await vi.waitFor(() => expect(YearSettingsService.updateWeek).toHaveBeenCalledWith(2026, 10, expect.anything()))
    })

    it("does not let a load that began before a save restore the old values", async () => {
        const loaded = (termCode: number) => ({ result: [week(52, termCode)], success: true, errors: [] })
        vi.mocked(YearSettingsService.getWeeks).mockResolvedValue(loaded(202_602))
        const save = deferred<WeekResponse>()
        vi.mocked(YearSettingsService.updateWeek).mockReturnValue(save.pending)
        const { router } = setupTest()
        await router.replace({ query: { year: "2026" } })
        const wrapper = createTestWrapper({ component: WeeksPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("202602"))
        await startEdit(wrapper)
        wrapper.findComponent({ name: "RecordFormDialog" }).vm.$emit("submit")

        // Away and back, so 2026 is loading again when the save finishes
        await router.replace({ query: { year: "2027" } })
        const oldLoad = deferred<WeeksResponse>()
        vi.mocked(YearSettingsService.getWeeks).mockReturnValueOnce(oldLoad.pending)
        await router.replace({ query: { year: "2026" } })
        await vi.waitFor(() => expect(YearSettingsService.getWeeks).toHaveBeenCalledTimes(3))
        vi.mocked(YearSettingsService.getWeeks).mockResolvedValue(loaded(202_603))
        save.finish({ result: week(52, 202_603), success: true, errors: [] })
        await flushPromises()
        oldLoad.finish(loaded(202_602))
        await flushPromises()

        const rows = wrapper.findComponent({ name: "QTable" }).props("rows") as ManagedWeek[]
        expect(rows[0]?.termCode).toBe(202_603)
    })
})
