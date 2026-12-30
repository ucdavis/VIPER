import { PageDataService } from "../services/page-data-service"
import { VisitingStudentService } from "../services/visiting-student-service"
import { YearSettingsService } from "../services/year-settings-service"
import VisitingStudentsPage from "../pages/VisitingStudentsPage.vue"
import { createTestWrapper, setupTest } from "./test-utils"

vi.mock("../services/visiting-student-service")
vi.mock("../services/year-settings-service")
vi.mock("../services/page-data-service")

const ok = <T>(result: T) => ({ result, success: true, errors: [] })

describe("visiting students page", () => {
    it("loads both kinds of visiting student for the grad year in the URL", async () => {
        vi.mocked(PageDataService.getPageData).mockResolvedValue({
            currentGradYear: 2026,
            currentSelectionYear: 2027,
            availableGradYears: [2026, 2027],
        })
        vi.mocked(VisitingStudentService.getVisitors).mockResolvedValue(
            ok([
                {
                    id: 1,
                    mothraId: "stu1",
                    fullName: "Doe, Jane",
                    startWeekId: 1,
                    endWeekId: 2,
                    startWeekNum: 1,
                    endWeekNum: 2,
                },
            ]),
        )
        vi.mocked(VisitingStudentService.getExternalStudents).mockResolvedValue(
            ok([
                {
                    externalStudentId: 4,
                    firstName: "Sam",
                    lastName: "Smith",
                    email: "sam@vet.edu",
                    gradYear: 2027,
                    mothraId: null,
                    startWeekId: null,
                    endWeekId: null,
                    scheduledWeeks: 0,
                },
                {
                    externalStudentId: 5,
                    firstName: "Pat",
                    lastName: "Lee",
                    email: "pat@vet.edu",
                    gradYear: 2027,
                    mothraId: "stu9",
                    startWeekId: null,
                    endWeekId: null,
                    scheduledWeeks: 0,
                },
            ]),
        )
        vi.mocked(YearSettingsService.getWeeks).mockResolvedValue(ok([]))
        const { router } = setupTest()
        await router.replace({ query: { year: "2027" } })

        const wrapper = createTestWrapper({ component: VisitingStudentsPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("Smith, Sam"))
        expect(wrapper.text()).toContain("Doe, Jane")
        expect(VisitingStudentService.getExternalStudents).toHaveBeenCalledWith(2027, false)
        // As in ColdFusion, each student links to their schedule, which is still in VIPER 1
        const schedules = wrapper.findAll("a[aria-label^='Schedule for']").map((a) => a.attributes("href"))
        expect(wrapper.find("[aria-label='Promote Sam Smith']").exists()).toBeTruthy()
        // Through VIPER 1's year switch, so the schedule opens in this page's grad year
        const viaYear = (schedule: string) =>
            `/clinicalscheduler/default.cfm?page=gradYear&GradYear=2027&returnUrl=${encodeURIComponent(schedule)}`
        expect(schedules).toStrictEqual([
            viaYear("/clinicalscheduler/schedule/default.cfm?page=student&mothraId=stu1"),
            viaYear("/clinicalscheduler/schedule/default.cfm?page=scheduleExternal&externalStudentId=4"),
            // A promoted student's schedule is under their UC Davis account
            viaYear("/clinicalscheduler/schedule/default.cfm?page=student&mothraId=stu9"),
        ])

        // While another year loads, the old rows are gone
        type VisitorsResponse = Awaited<ReturnType<typeof VisitingStudentService.getVisitors>>
        let finishLoad: (response: VisitorsResponse) => void
        const pending = new Promise<VisitorsResponse>((resolve) => {
            finishLoad = resolve
        })
        vi.mocked(VisitingStudentService.getVisitors).mockReturnValue(pending)
        await router.replace({ query: { year: "2026" } })
        await vi.waitFor(() => expect(wrapper.text()).not.toContain("Doe, Jane"))
        // Nor can a dialog open with the old year's weeks
        const addButtons = wrapper.findAll("button").filter((b) => b.text().includes("Add"))
        expect(addButtons.map((b) => b.attributes("disabled") !== undefined)).toStrictEqual([true, true])
        finishLoad!(ok([]))
        await vi.waitFor(() => expect(wrapper.text()).toContain("Smith, Sam"))
    })

    it("keeps the rows and weeks while showing promoted students in the same year", async () => {
        vi.mocked(PageDataService.getPageData).mockResolvedValue({
            currentGradYear: 2026,
            currentSelectionYear: 2027,
            availableGradYears: [2026, 2027],
        })
        vi.mocked(VisitingStudentService.getVisitors).mockResolvedValue(
            ok([{ id: 1, mothraId: "stu1", fullName: "Doe, Jane", startWeekId: 1, endWeekId: 2 }] as never),
        )
        vi.mocked(VisitingStudentService.getExternalStudents).mockResolvedValue(ok([]))
        vi.mocked(YearSettingsService.getWeeks).mockResolvedValue(ok([]))
        const { router } = setupTest()
        await router.replace({ query: { year: "2027" } })
        const wrapper = createTestWrapper({ component: VisitingStudentsPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Doe, Jane"))
        vi.mocked(VisitingStudentService.getVisitors).mockReturnValue(new Promise(() => undefined))

        await wrapper.findComponent({ name: "QToggle" }).trigger("click")

        await vi.waitFor(() => expect(VisitingStudentService.getExternalStudents).toHaveBeenLastCalledWith(2027, true))
        expect(wrapper.text()).toContain("Doe, Jane")
        expect(YearSettingsService.getWeeks).toHaveBeenCalledTimes(1)
    })

    it("closes the dialog when the year changes, and a save already sent keeps its year", async () => {
        vi.mocked(PageDataService.getPageData).mockResolvedValue({
            currentGradYear: 2026,
            currentSelectionYear: 2027,
            availableGradYears: [2026, 2027],
        })
        vi.mocked(VisitingStudentService.getVisitors).mockResolvedValue(ok([]))
        vi.mocked(VisitingStudentService.getExternalStudents).mockResolvedValue(ok([]))
        type SaveResponse = Awaited<ReturnType<typeof VisitingStudentService.saveExternalStudent>>
        let finishSave!: (response: SaveResponse) => void
        vi.mocked(VisitingStudentService.saveExternalStudent).mockReturnValue(
            new Promise((resolve) => {
                finishSave = resolve
            }),
        )
        vi.mocked(YearSettingsService.getWeeks).mockResolvedValue(ok([]))
        const { router } = setupTest()
        await router.replace({ query: { year: "2027" } })
        const wrapper = createTestWrapper({ component: VisitingStudentsPage, router })
        const add = () => wrapper.findAll("button").find((b) => b.text().includes("Add External Student"))!
        await vi.waitFor(() => expect(add().attributes("disabled")).toBeUndefined())
        await add().trigger("click")
        const dialog = wrapper.findComponent({ name: "ManagementDialog" })
        await vi.waitFor(() => expect(dialog.props("modelValue")).toBe(true))

        wrapper.findComponent({ name: "RecordFormDialog" }).vm.$emit("submit")
        await router.replace({ query: { year: "2026" } })

        await vi.waitFor(() => expect(dialog.props("modelValue")).toBe(false))
        expect(VisitingStudentService.saveExternalStudent).toHaveBeenCalledWith(2027, null, expect.anything())
        finishSave({ result: undefined as never, success: false, errors: ["Boom"] })
        await vi.waitFor(() => expect(VisitingStudentService.getExternalStudents).toHaveBeenLastCalledWith(2026, false))
        await vi.waitFor(() => expect(wrapper.text()).toContain("Boom"))
    })

    async function openNewYearDialogDuringSave() {
        vi.mocked(PageDataService.getPageData).mockResolvedValue({
            currentGradYear: 2026,
            currentSelectionYear: 2027,
            availableGradYears: [2026, 2027],
        })
        vi.mocked(VisitingStudentService.getVisitors).mockResolvedValue(ok([]))
        vi.mocked(VisitingStudentService.getExternalStudents).mockResolvedValue(ok([]))
        type SaveResponse = Awaited<ReturnType<typeof VisitingStudentService.saveExternalStudent>>
        let finishSave!: (response: SaveResponse) => void
        vi.mocked(VisitingStudentService.saveExternalStudent).mockReturnValue(
            new Promise((resolve) => {
                finishSave = resolve
            }),
        )
        vi.mocked(YearSettingsService.getWeeks).mockResolvedValue(ok([]))
        const { router } = setupTest()
        await router.replace({ query: { year: "2027" } })
        const wrapper = createTestWrapper({ component: VisitingStudentsPage, router })
        const add = () => wrapper.findAll("button").find((b) => b.text().includes("Add External Student"))!
        await vi.waitFor(() => expect(add().attributes("disabled")).toBeUndefined())
        await add().trigger("click")
        wrapper.findComponent({ name: "RecordFormDialog" }).vm.$emit("submit")
        await router.replace({ query: { year: "2026" } })
        await vi.waitFor(() => expect(add().attributes("disabled")).toBeUndefined())
        await add().trigger("click")
        const dialog = wrapper.findComponent({ name: "ManagementDialog" })
        await vi.waitFor(() => expect(dialog.props("modelValue")).toBe(true))
        return { dialog, finishSave }
    }

    it("keeps a dialog opened in the new year open when the old year's save ends", async () => {
        const { dialog, finishSave } = await openNewYearDialogDuringSave()

        finishSave({ result: undefined as never, success: true, errors: [] })

        await vi.waitFor(() => expect(VisitingStudentService.getExternalStudents).toHaveBeenCalledTimes(3))
        expect(dialog.props("modelValue")).toBe(true)
    })

    it("says the old year's failed save was an earlier change in the new dialog", async () => {
        const { dialog, finishSave } = await openNewYearDialogDuringSave()

        finishSave({ result: undefined as never, success: false, errors: ["Weeks overlap"] })

        await vi.waitFor(() => expect(dialog.props("error")).toBe("An earlier change was not saved: Weeks overlap"))
    })
})

describe("visiting students page when a load fails", () => {
    it("does not say a list is empty when that list fails to load", async () => {
        vi.mocked(PageDataService.getPageData).mockResolvedValue({
            currentGradYear: 2026,
            currentSelectionYear: 2027,
            availableGradYears: [2026, 2027],
        })
        vi.mocked(VisitingStudentService.getVisitors).mockResolvedValue({
            result: [],
            success: false,
            errors: ["Offline"],
        })
        vi.mocked(VisitingStudentService.getExternalStudents).mockResolvedValue(ok([]))
        vi.mocked(YearSettingsService.getWeeks).mockResolvedValue(ok([]))
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: VisitingStudentsPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("The visiting students could not be loaded."))
        expect(wrapper.text()).toContain("This grad year has no external students.")
    })

    it("says so when the grad years fail to load", async () => {
        vi.mocked(PageDataService.getPageData).mockRejectedValue(new Error("down"))
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: VisitingStudentsPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("The grad years could not be loaded"))
    })
})
