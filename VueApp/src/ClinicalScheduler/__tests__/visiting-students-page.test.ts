import { PageDataService } from "../services/page-data-service"
import { VisitingStudentService } from "../services/visiting-student-service"
import { YearSettingsService } from "../services/year-settings-service"
import VisitingStudentsPage from "../pages/VisitingStudentsPage.vue"
import { createTestWrapper, setupTest } from "./test-utils"

vi.mock("../services/visiting-student-service")
vi.mock("../services/year-settings-service")
vi.mock("../services/page-data-service")
vi.mock("@/composables/use-confirm-dialog", () => ({ useConfirmDialog: () => ({ confirmAction: async () => true }) }))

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
        expect(VisitingStudentService.getExternalStudents).toHaveBeenCalledWith(2027, true)
        // Promoted students are loaded but hidden until asked for
        expect(wrapper.text()).not.toContain("Lee, Pat")
        await wrapper.findComponent({ name: "QToggle" }).trigger("click")
        expect(wrapper.text()).toContain("Lee, Pat")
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
        const add = () => wrapper.findAll("button").find((b) => b.text().includes("Add external student"))!
        await vi.waitFor(() => expect(add().attributes("disabled")).toBeUndefined())
        await add().trigger("click")
        const dialog = wrapper.findComponent({ name: "ManagementDialog" })
        await vi.waitFor(() => expect(dialog.props("modelValue")).toBe(true))

        wrapper.findComponent({ name: "RecordFormDialog" }).vm.$emit("submit")
        await router.replace({ query: { year: "2026" } })

        await vi.waitFor(() => expect(dialog.props("modelValue")).toBe(false))
        expect(VisitingStudentService.saveExternalStudent).toHaveBeenCalledWith(2027, null, expect.anything())
        finishSave({ result: undefined as never, success: false, errors: ["Boom"] })
        await vi.waitFor(() => expect(VisitingStudentService.getExternalStudents).toHaveBeenLastCalledWith(2026, true))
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
        const add = () => wrapper.findAll("button").find((b) => b.text().includes("Add external student"))!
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
        expect(wrapper.text()).toContain("No external students for this year.")
    })

    it("says so when the grad years fail to load", async () => {
        vi.mocked(PageDataService.getPageData).mockRejectedValue(new Error("down"))
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: VisitingStudentsPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("The grad years could not be loaded"))
    })
})

describe("visiting students page bad entries", () => {
    async function mountWithExternal(scheduledWeeks = 2) {
        vi.mocked(PageDataService.getPageData).mockResolvedValue({
            currentGradYear: 2027,
            currentSelectionYear: 2027,
            availableGradYears: [2027],
        })
        vi.mocked(VisitingStudentService.getVisitors).mockResolvedValue(ok([]))
        vi.mocked(VisitingStudentService.getExternalStudents).mockResolvedValue(
            ok([
                {
                    externalStudentId: 4,
                    firstName: "Sam",
                    lastName: "Smith",
                    email: "sam@vet.edu",
                    gradYear: 2027,
                    mothraId: null,
                    startWeekId: 2,
                    endWeekId: 1,
                    scheduledWeeks,
                },
            ]),
        )
        vi.mocked(YearSettingsService.getWeeks).mockResolvedValue(
            ok([
                { weekId: 1, weekNum: 1, dateStart: "2026-05-11", dateEnd: "2026-05-17" },
                { weekId: 2, weekNum: 2, dateStart: "2026-05-18", dateEnd: "2026-05-24" },
            ] as never),
        )
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: VisitingStudentsPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Smith, Sam"))
        return wrapper
    }

    it("flags an end week before the start week, and will not delete a scheduled student", async () => {
        expect.hasAssertions()
        const wrapper = await mountWithExternal()

        await wrapper.find("[aria-label='Edit Smith, Sam']").trigger("click")

        const dialog = wrapper.findComponent({ name: "ManagementDialog" })
        await vi.waitFor(() => expect(dialog.findAllComponents({ name: "QSelect" })).toHaveLength(2))
        const endRules = dialog.findAllComponents({ name: "QSelect" })[1]!.props("rules") as ((v: number) => unknown)[]
        expect(endRules.map((rule) => rule(1))).toStrictEqual([true, "Before the start week"])
        const remove = dialog.findAllComponents({ name: "QBtn" }).find((b) => b.props("label") === "Delete")!
        expect(remove.props("disable")).toBeTruthy()
    })

    it("leaves a dialog opened during a delete open", async () => {
        expect.hasAssertions()
        const wrapper = await mountWithExternal(0)
        let finishDelete!: (response: ReturnType<typeof ok<boolean>>) => void
        vi.mocked(VisitingStudentService.deleteExternalStudent).mockReturnValue(
            new Promise((resolve) => {
                finishDelete = resolve
            }),
        )
        await wrapper.find("[aria-label='Edit Smith, Sam']").trigger("click")
        const dialog = wrapper.findComponent({ name: "ManagementDialog" })
        await vi.waitFor(() => expect(dialog.findAllComponents({ name: "QSelect" })).toHaveLength(2))
        dialog
            .findAllComponents({ name: "QBtn" })
            .find((b) => b.props("label") === "Delete")!
            .vm.$emit("click")
        await vi.waitFor(() => expect(VisitingStudentService.deleteExternalStudent).toHaveBeenCalledOnce())
        // Blocks a second delete or a save until this one ends
        await vi.waitFor(() => expect(dialog.props("saving")).toBeTruthy())

        await wrapper.find("[aria-label='Promote Sam Smith']").trigger("click")
        finishDelete(ok(true))

        await vi.waitFor(() => expect(VisitingStudentService.getExternalStudents).toHaveBeenCalledTimes(2))
        expect(dialog.props("modelValue")).toBeTruthy()
        await vi.waitFor(() => expect(dialog.props("saving")).toBeFalsy())
    })

    it("says whose the campus email is before promoting", async () => {
        expect.hasAssertions()
        const wrapper = await mountWithExternal()
        vi.mocked(VisitingStudentService.searchPeople).mockResolvedValue(
            ok([{ mothraId: "b", fullName: "Jones, Alex", mailId: "ajones" }]),
        )
        await wrapper.find("[aria-label='Promote Sam Smith']").trigger("click")
        const dialog = wrapper.findComponent({ name: "ManagementDialog" })
        await vi.waitFor(() => expect(dialog.findComponent({ name: "QInput" }).exists()).toBeTruthy())

        const emailInput = dialog.findComponent({ name: "QInput" }).find("input")
        await emailInput.setValue("jones@ucdavis.edu")
        await emailInput.setValue("ajones@ucdavis.edu")

        await vi.waitFor(() =>
            expect(
                dialog
                    .findAllComponents({ name: "StatusBanner" })
                    .map((b) => b.text())
                    .join(" "),
            ).toContain("This email belongs to Jones, Alex, not Sam Smith."),
        )
        // Only the finished address is looked up
        expect(VisitingStudentService.searchPeople).toHaveBeenCalledExactlyOnceWith("ajones")
    })
})
