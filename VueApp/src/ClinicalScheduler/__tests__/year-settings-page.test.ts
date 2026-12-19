import { flushPromises } from "@vue/test-utils"
import { PageDataService } from "../services/page-data-service"
import { YearSettingsService } from "../services/year-settings-service"
import YearSettingsPage from "../pages/YearSettingsPage.vue"
import WeeksPage from "../pages/WeeksPage.vue"
import type { ManagedWeek, YearSettings } from "../types/management-types"
import { createTestWrapper, setupTest } from "./test-utils"

vi.mock("../services/year-settings-service")
vi.mock("../services/page-data-service")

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
    })

    it("offers to create the year after the latest one", async () => {
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: YearSettingsPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("Create grad year 2028"))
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

        await vi.waitFor(() => expect(wrapper.text()).toContain("Externship requests open"))
    })

    it("keeps the seconds of dates that were not changed", async () => {
        const saved = { ...year(2026), closeDate: "2025-02-10T23:59:59" }
        vi.mocked(YearSettingsService.getYears).mockResolvedValue({ result: [saved], success: true, errors: [] })
        vi.mocked(YearSettingsService.updateYear).mockResolvedValue({ result: saved, success: true, errors: [] })
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: YearSettingsPage, router })
        const input = (label: string) =>
            wrapper.findAllComponents({ name: "QInput" }).find((i) => i.props("label") === label)!
        await vi.waitFor(() => expect(input("Student selection opens *")).toBeDefined())

        input("Student selection opens *").vm.$emit("update:modelValue", "2025-01-11T09:00")
        wrapper.findComponent({ name: "QForm" }).vm.$emit("submit")

        await vi.waitFor(() =>
            expect(YearSettingsService.updateYear).toHaveBeenCalledWith(
                2026,
                expect.objectContaining({ openDate: "2025-01-11T09:00", closeDate: "2025-02-10T23:59:59" }),
            ),
        )
    })

    it("loads the weeks of the grad year in the URL", async () => {
        const { router } = setupTest()
        await router.replace({ query: { year: "2027" } })

        createTestWrapper({ component: WeeksPage, router })

        await vi.waitFor(() => expect(YearSettingsService.getWeeks).toHaveBeenCalledWith(2027))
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
