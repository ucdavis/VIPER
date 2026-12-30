import { flushPromises } from "@vue/test-utils"
import { ManagementService } from "../services/management-service"
import { PageDataService } from "../services/page-data-service"
import { YearSettingsService } from "../services/year-settings-service"
import ServicesPage from "../pages/ServicesPage.vue"
import RotationsPage from "../pages/RotationsPage.vue"
import WeeklyPrefsPage from "../pages/WeeklyPrefsPage.vue"
import type { ManagedRotation, ManagedService, RotationWeeklyPrefs } from "../types/management-types"
import { createTestWrapper, setupTest } from "./test-utils"

vi.mock("../services/management-service")
vi.mock("../services/page-data-service")
vi.mock("../services/year-settings-service")

const service = (serviceId: number, serviceName: string, active: boolean) =>
    ({ serviceId, serviceName, shortName: serviceName, active, chiefs: [] }) as unknown as ManagedService
const rotation: ManagedRotation = {
    rotId: 10,
    name: "Surgery A",
    abbreviation: "SA",
    subjectCode: "VET",
    courseNumber: "450",
    serviceId: 1,
    serviceName: "Surgery",
    serviceActive: true,
    assignable: true,
    active: true,
}
const prefs: RotationWeeklyPrefs = {
    rotId: 10,
    gradYear: 2027,
    gradeMode: "letter",
    weeks: [
        {
            rotationWeeklyPrefId: 101,
            weekId: 1,
            weekNum: 1,
            dateStart: "2026-05-04T00:00:00",
            dateEnd: "2026-05-10T00:00:00",
            startWeek: true,
            minStudents: 1,
            maxStudents: 4,
            closed: false,
            virtual: false,
            gradeMode: "letter",
            gradeModeLevel: "rotation",
        },
    ],
}
const ok = <T>(result: T) => ({ result, success: true, errors: [] })

describe("services, rotations and weekly preferences pages", () => {
    beforeEach(() => {
        vi.mocked(PageDataService.getPageData).mockResolvedValue({
            currentGradYear: 2027,
            currentSelectionYear: 2028,
            availableGradYears: [2027, 2028],
        })
        vi.mocked(ManagementService.getServices).mockResolvedValue(
            ok([service(1, "Surgery", true), service(2, "Retired", false)]),
        )
        vi.mocked(ManagementService.getEditPermissions).mockResolvedValue(ok([]))
        vi.mocked(ManagementService.getRotations).mockResolvedValue(ok([rotation]))
        vi.mocked(ManagementService.getWeeklyPrefs).mockResolvedValue(ok(prefs))
        vi.mocked(ManagementService.getGradeModes).mockResolvedValue(ok([]))
        vi.mocked(ManagementService.getRotationCourses).mockResolvedValue(ok([]))
    })

    it("hides inactive services until asked", async () => {
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: ServicesPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("Surgery"))
        expect(wrapper.text()).not.toContain("Retired")
    })

    it("warns which other grad years share the weeks before service limits can be saved", async () => {
        let finishWeeks!: (value: unknown) => void
        vi.mocked(YearSettingsService.getWeeks).mockReturnValue(
            new Promise((resolve) => {
                finishWeeks = resolve
            }) as never,
        )
        vi.mocked(ManagementService.getService).mockResolvedValue(ok(service(1, "Surgery", true)))
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: ServicesPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Surgery"))

        await wrapper.find("button[aria-label='Edit Surgery']").trigger("click")
        await flushPromises()
        wrapper
            .findAllComponents({ name: "QCheckbox" })
            .find((c) => String(c.props("label")).startsWith("Also set min"))!
            .vm.$emit("update:modelValue", true)
        await flushPromises()
        const dialog = wrapper.findComponent({ name: "ManagementDialog" })
        expect(dialog.props("saving")).toBe(true)

        finishWeeks(
            ok([
                { weekId: 1, sharedWithGradYears: [2028] },
                { weekId: 2, sharedWithGradYears: [] },
            ]),
        )

        await vi.waitFor(() => expect(document.body.textContent).toContain("Some 2027 weeks are shared with 2028"))
        expect(dialog.props("saving")).toBe(false)
        expect(YearSettingsService.getWeeks).toHaveBeenCalledWith(2027)
    })

    it("keeps the grade mode failure after the rotations load", async () => {
        vi.mocked(ManagementService.getGradeModes).mockResolvedValue({ result: [], success: false, errors: ["Down"] })
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: RotationsPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("Surgery A"))
        await flushPromises()
        expect(wrapper.text()).toContain("Down")
        expect(wrapper.text()).not.toContain("Letter Only")
    })

    it("links each rotation to its weekly preferences", async () => {
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: RotationsPage, router })

        await vi.waitFor(() => expect(wrapper.find("a[href*='rotation=10']").exists()).toBe(true))
    })

    it.each([
        [[], false, "Letter Only (default, not set)"],
        [["pnp"], true, "Pass/No Pass Only *"],
        [["letter", "any"], false, "More than one mode. Set it again."],
    ] as const)("shows grade modes %j for the grad year as ColdFusion did", async (modes, differ, text) => {
        vi.mocked(ManagementService.getGradeModes).mockResolvedValue(
            ok([{ rotId: 10, gradeModes: [...modes], hasOtherWeekModes: differ }]),
        )
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: RotationsPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain(text))
        expect(ManagementService.getGradeModes).toHaveBeenCalledWith(2027)
    })

    it("loads the rotation and grad year from the URL and saves the edited weeks", async () => {
        vi.mocked(ManagementService.updateWeeklyPrefs).mockResolvedValue(ok(prefs))
        const { router } = setupTest()
        await router.replace({ query: { rotation: "10", year: "2027" } })

        const wrapper = createTestWrapper({ component: WeeklyPrefsPage, router })
        await vi.waitFor(() => expect(ManagementService.getWeeklyPrefs).toHaveBeenCalledWith(10, 2027))
        await vi.waitFor(() => expect(wrapper.text()).toContain("Set grade mode"))
        await wrapper.find("input[aria-label='Week 1 maximum students']").setValue(6)
        await wrapper.findComponent("[aria-label='Week 1 closed']").trigger("click")
        const saveButton = wrapper.findAll("button").find((b) => b.text().includes("Save"))
        await saveButton!.trigger("click")

        expect(ManagementService.updateWeeklyPrefs).toHaveBeenCalledWith(10, 2027, [
            { rotationWeeklyPrefId: 101, minStudents: 1, maxStudents: 6, closed: true, virtual: false },
        ])
    })

    it("names and marks the weeks whose minimum is above the maximum", async () => {
        const { router } = setupTest()
        await router.replace({ query: { rotation: "10", year: "2027" } })
        const wrapper = createTestWrapper({ component: WeeklyPrefsPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Set grade mode"))

        const input = wrapper.find("input[aria-label='Week 1 maximum students']")
        await input.setValue(0)
        const minimum = wrapper.find("input[aria-label='Week 1 minimum students']")
        const focus = vi.spyOn(minimum.element as HTMLInputElement, "focus")
        const saveButton = wrapper.findAll("button").find((b) => b.text().includes("Save"))
        await saveButton!.trigger("click")
        await flushPromises()

        expect(wrapper.text()).toContain("Fix the minimum and maximum students for week 1")
        expect(input.attributes("aria-invalid")).toBe("true")
        // The message is far above on a long table, so the first invalid week takes focus
        expect(focus).toHaveBeenCalledOnce()
        expect(ManagementService.updateWeeklyPrefs).not.toHaveBeenCalled()
    })

    it("warns about weeks outside the service's limits and lets them be saved", async () => {
        vi.mocked(ManagementService.getWeeklyPrefs).mockResolvedValue(
            ok({ ...prefs, serviceLimits: { minStudents: 2, maxStudents: 3, hardMin: 1, hardMax: 5 } }),
        )
        vi.mocked(ManagementService.updateWeeklyPrefs).mockResolvedValue(ok(prefs))
        const { router } = setupTest()
        await router.replace({ query: { rotation: "10", year: "2027" } })
        const wrapper = createTestWrapper({ component: WeeklyPrefsPage, router })

        await vi.waitFor(() =>
            expect(wrapper.text()).toContain("Week 1: minimum is below the service's usual minimum of 2."),
        )
        expect(wrapper.text()).toContain("Week 1: maximum is above the service's usual maximum of 3.")
        await wrapper.find("input[aria-label='Week 1 maximum students']").setValue(6)
        expect(wrapper.text()).toContain("maximum is above the service's hard maximum of 5.")
        await wrapper
            .findAll("button")
            .find((b) => b.text().includes("Save"))!
            .trigger("click")

        expect(ManagementService.updateWeeklyPrefs).toHaveBeenCalledOnce()
    })

    it("asks for a rotation before showing weekly preferences", async () => {
        const { router } = setupTest()
        await router.replace({ query: { year: "2027" } })

        const wrapper = createTestWrapper({ component: WeeklyPrefsPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("Choose a rotation to see its weekly preferences."))
    })

    it("shows a failed load of weekly preferences as an error instead of none", async () => {
        vi.mocked(ManagementService.getWeeklyPrefs).mockResolvedValue({
            result: prefs,
            success: false,
            errors: ["Boom"],
        })
        const { router } = setupTest()
        await router.replace({ query: { rotation: "10", year: "2027" } })

        const wrapper = createTestWrapper({ component: WeeklyPrefsPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("Boom"))
        expect(wrapper.text()).not.toContain("has no weekly preferences")
    })

    it("keeps the rotation list error after the weekly preferences load", async () => {
        let finish!: (response: Awaited<ReturnType<typeof ManagementService.getWeeklyPrefs>>) => void
        vi.mocked(ManagementService.getWeeklyPrefs).mockReturnValue(
            new Promise((resolve) => {
                finish = resolve
            }),
        )
        vi.mocked(ManagementService.getRotations).mockResolvedValue({
            result: [],
            success: false,
            errors: ["No rotations"],
        })
        const { router } = setupTest()
        await router.replace({ query: { rotation: "10", year: "2027" } })
        const wrapper = createTestWrapper({ component: WeeklyPrefsPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("No rotations"))

        finish(ok(prefs))

        await vi.waitFor(() => expect(wrapper.text()).toContain("Set grade mode"))
        expect(wrapper.text()).toContain("No rotations")
    })

    describe("when the user changes rotation during a save", () => {
        type SaveResponse = Awaited<ReturnType<typeof ManagementService.updateWeeklyPrefs>>

        async function saveAndLeave(gradeMode = false) {
            let finish!: (response: SaveResponse) => void
            const pending = new Promise<SaveResponse>((resolve) => {
                finish = resolve
            })
            vi.mocked(ManagementService.updateWeeklyPrefs).mockReturnValue(pending)
            vi.mocked(ManagementService.setRotationGradeMode).mockReturnValue(pending)
            const { router } = setupTest()
            await router.replace({ query: { rotation: "10", year: "2027" } })
            const wrapper = createTestWrapper({ component: WeeklyPrefsPage, router })
            await vi.waitFor(() => expect(wrapper.text()).toContain("Set grade mode"))
            if (gradeMode) {
                const select = wrapper
                    .findAllComponents({ name: "QSelect" })
                    .find((s) => s.props("label") === "Rotation grade mode")!
                select.vm.$emit("update:modelValue", "pnp")
                await flushPromises()
            }
            const label = gradeMode ? "Set grade mode" : "Save"
            const saveButton = wrapper.findAll("button").find((b) => b.text().includes(label))
            await saveButton!.trigger("click")
            await router.replace({ query: { rotation: "11", year: "2027" } })
            await vi.waitFor(() => expect(ManagementService.getWeeklyPrefs).toHaveBeenLastCalledWith(11, 2027))
            await flushPromises()
            return { wrapper, router, finish }
        }

        it("locks the rotation and year pickers until the weeks are saved", async () => {
            const { wrapper } = await saveAndLeave()

            const pickers = wrapper.findAllComponents({ name: "QSelect" }).slice(0, 2)
            expect(pickers.map((s) => [s.props("label"), s.props("disable")])).toStrictEqual([
                ["Rotation", true],
                ["Grad Year", true],
            ])
        })

        it("still shows that the save failed", async () => {
            const { wrapper, finish } = await saveAndLeave()

            finish({ result: prefs, success: false, errors: ["Boom"] })

            await vi.waitFor(() => expect(wrapper.text()).toContain("Surgery A, 2027: Boom"))
        })

        it("shows the saved values after coming back before it finishes", async () => {
            const { wrapper, router, finish } = await saveAndLeave()
            await router.replace({ query: { rotation: "10", year: "2027" } })
            await vi.waitFor(() => expect(ManagementService.getWeeklyPrefs).toHaveBeenCalledTimes(3))
            await flushPromises()
            const saved = { ...prefs, weeks: [{ ...prefs.weeks[0]!, maxStudents: 9 }] }
            vi.mocked(ManagementService.getWeeklyPrefs).mockResolvedValue(ok(saved))

            finish(ok(saved))

            await vi.waitFor(() =>
                expect(
                    wrapper.find<HTMLInputElement>("input[aria-label='Week 1 maximum students']").element.value,
                ).toBe("9"),
            )
        })

        it("keeps weekly edits made after coming back when a grade mode save finishes", async () => {
            const { wrapper, router, finish } = await saveAndLeave(true)
            await router.replace({ query: { rotation: "10", year: "2027" } })
            await vi.waitFor(() => expect(ManagementService.getWeeklyPrefs).toHaveBeenCalledTimes(3))
            await flushPromises()
            const maxInput = () => wrapper.find<HTMLInputElement>("input[aria-label='Week 1 maximum students']")
            await maxInput().setValue(7)
            const saved = {
                ...prefs,
                gradeMode: "pnp" as const,
                weeks: [{ ...prefs.weeks[0]!, gradeMode: "pnp" as const }],
            }
            vi.mocked(ManagementService.getWeeklyPrefs).mockResolvedValue(ok(saved))

            finish(ok(saved))

            await vi.waitFor(() => expect(ManagementService.getWeeklyPrefs).toHaveBeenCalledTimes(4))
            await flushPromises()
            expect(maxInput().element.value).toBe("7")
        })
    })

    it("says so when the grad years fail to load", async () => {
        vi.mocked(PageDataService.getPageData).mockRejectedValue(new Error("down"))
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: WeeklyPrefsPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("The grad years could not be loaded"))
    })
})
