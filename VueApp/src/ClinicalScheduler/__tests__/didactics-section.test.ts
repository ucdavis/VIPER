import { flushPromises } from "@vue/test-utils"
import DidacticsSection from "../components/DidacticsSection.vue"
import { DidacticService } from "../services/didactic-service"
import { ManagementService } from "../services/management-service"
import { YearSettingsService } from "../services/year-settings-service"
import type { Didactic } from "../types/management-types"
import { createTestWrapper, setupTest } from "./test-utils"

vi.mock("../services/didactic-service")
vi.mock("../services/management-service")
vi.mock("../services/year-settings-service")

const mockConfirmAction = vi.fn<(...args: unknown[]) => Promise<boolean>>()
vi.mock("@/composables/use-confirm-dialog", () => ({
    useConfirmDialog: () => ({ confirmAction: (...args: unknown[]) => mockConfirmAction(...args) }),
}))

const ok = <T>(result: T) => ({ result, success: true, errors: [] })
const didactic = (didacticId: number, name: string, studentCount: number): Didactic => ({
    didacticId,
    name,
    courseNum: "433A",
    didacticType: "SE",
    numWeeks: 2,
    startWeekId: 10,
    endWeekId: 10,
    requires: "LA",
    requiresPrimaryEmphasis: "EQ",
    forcesClinicalEmphasisId: 3,
    studentCount,
})

beforeEach(() => {
    vi.mocked(DidacticService.getDidactics).mockResolvedValue(
        ok([didactic(1, "Equine Block", 4), didactic(2, "Unused", 0)]),
    )
    vi.mocked(DidacticService.getPrimaryEmphases).mockResolvedValue(
        ok([{ abbreviation: "EQ", name: "Equine", emphasisType: "LA" }]),
    )
    vi.mocked(ManagementService.getEmphases).mockResolvedValue(ok([{ clinicalEmphasisId: 3, name: "Large Animal" }]))
    vi.mocked(YearSettingsService.getWeeks).mockResolvedValue(
        ok([
            { weekId: 10, weekNum: 7, dateStart: "2026-06-08T00:00:00", termCode: 202_604 },
            { weekId: 9, weekNum: 8, dateStart: "2026-06-15T00:00:00", termCode: 202_604 },
        ] as never),
    )
    vi.mocked(DidacticService.getCourses).mockResolvedValue(
        ok([
            { termCode: 202_604, courseNum: "438", title: "Poultry" },
            { termCode: 202_609, courseNum: "433A", title: "SA Stream I" },
        ]),
    )
    mockConfirmAction.mockResolvedValue(true)
})

async function mountSection() {
    const { router } = setupTest()
    const wrapper = createTestWrapper({ component: DidacticsSection, props: { gradYear: 2027 }, router })
    await flushPromises()
    const dialogButton = (label: string) =>
        wrapper
            .findComponent({ name: "ManagementDialog" })
            .findAllComponents({ name: "QBtn" })
            .find((b) => b.props("label") === label)
    return { wrapper, dialogButton }
}

describe("didactics list", () => {
    it("lists the year's didactics with names instead of codes", async () => {
        const { wrapper } = await mountSection()

        expect(DidacticService.getDidactics).toHaveBeenCalledWith(2027)
        const row = wrapper.findAll("tbody tr").find((r) => r.text().includes("Equine Block"))!
        for (const text of ["Secondary Emphasis", "Week 7 (6/8/2026)", "Equine", "Large Animal"]) {
            expect(row.text()).toContain(text)
        }
    })

    it("flags didactics whose course is not in Banner for the term they start in", async () => {
        vi.mocked(DidacticService.getDidactics).mockResolvedValue(
            ok([didactic(1, "Wrong term", 0), { ...didactic(2, "Right term", 0), courseNum: "438" }]),
        )
        const { wrapper } = await mountSection()

        expect(wrapper.text()).toContain("Wrong term: VET 433A is not in Banner for 202604")
        expect(wrapper.text()).not.toContain("Right term: VET")
    })

    it("flags nothing for a term that has no courses in Banner yet", async () => {
        vi.mocked(DidacticService.getCourses).mockResolvedValue(
            ok([{ termCode: 202_609, courseNum: "438", title: "Poultry" }]),
        )
        const { wrapper } = await mountSection()

        expect(wrapper.text()).not.toContain("in Banner for")
    })

    it.each([
        { open: "Add Didactic", name: "Poultry" },
        { open: "Edit Unused", name: "Unused" },
    ])("fills in the chosen Banner course after $open, keeping a name already there", async ({ open, name }) => {
        const { wrapper } = await mountSection()
        await wrapper
            .findAll("button")
            .find((b) => b.attributes("aria-label") === open || b.text().includes(open))!
            .trigger("click")
        const dialog = wrapper.findComponent({ name: "ManagementDialog" })
        const search = dialog
            .findAllComponents({ name: "QSelect" })
            .find((s) => s.props("label") === "Fill in from a Banner course")!
        search.vm.$emit("filter", "poul", (fn: () => void) => fn())
        await flushPromises()

        expect(search.props("options")).toHaveLength(1)
        search.vm.$emit("update:modelValue", search.props("options")[0])
        await flushPromises()

        expect(dialog.props("form")).toMatchObject({ name, courseNum: "438" })
    })
})

describe("didactics editor", () => {
    it("does not offer to delete a didactic students chose", async () => {
        const { wrapper, dialogButton } = await mountSection()

        await wrapper.find("button[aria-label='Edit Equine Block']").trigger("click")

        expect(dialogButton("Delete")!.props("disable")).toBeTruthy()
    })

    it("describes Delete by the students who chose the didactic only when there are any", async () => {
        const { wrapper, dialogButton } = await mountSection()

        await wrapper.find("button[aria-label='Edit Equine Block']").trigger("click")
        const reasonId = dialogButton("Delete")!.attributes("aria-describedby")
        expect(document.querySelector(`[id='${reasonId}']`)?.textContent.trim()).toMatch(/^Chosen by \d+ students?\.$/u)

        await wrapper.find("button[aria-label='Edit Unused']").trigger("click")
        expect(dialogButton("Delete")!.attributes("aria-describedby")).toBeUndefined()
    })

    it("does not say the year has no didactics when they fail to load, even with the editor open", async () => {
        vi.mocked(DidacticService.getDidactics).mockResolvedValue({ result: [], success: false, errors: ["Offline"] })
        const { wrapper } = await mountSection()

        await wrapper
            .findAll("button")
            .find((b) => b.text().includes("Add Didactic"))!
            .trigger("click")

        expect(wrapper.text()).toContain("The didactics could not be loaded.")
        expect(wrapper.text()).not.toContain("This grad year has no didactics.")
    })

    it("flags an end week before the start week, by week number", async () => {
        const { wrapper } = await mountSection()
        await wrapper.find("button[aria-label='Edit Unused']").trigger("click")
        const week = (label: string) =>
            wrapper
                .findComponent({ name: "ManagementDialog" })
                .findAllComponents({ name: "QSelect" })
                .find((s) => s.props("label") === label)!

        week("Start Week *").vm.$emit("update:modelValue", 9)
        await flushPromises()

        const rules = week("End Week *").props("rules") as ((v: number) => string | boolean)[]
        expect(rules.map((rule) => rule(10))).toContain("Before the start week")
        expect(rules.map((rule) => rule(9))).toStrictEqual([true, true])
    })

    it("deletes an unused didactic from its own year", async () => {
        vi.mocked(DidacticService.deleteDidactic).mockResolvedValue(ok(null))
        const { wrapper, dialogButton } = await mountSection()
        await wrapper.find("button[aria-label='Edit Unused']").trigger("click")

        await dialogButton("Delete")!.trigger("click")
        await flushPromises()

        expect(DidacticService.deleteDidactic).toHaveBeenCalledWith(2027, 2)
        expect(wrapper.findComponent({ name: "ManagementDialog" }).props("modelValue")).toBeFalsy()
    })

    it("still says why the weeks are missing once the editor is open", async () => {
        vi.mocked(YearSettingsService.getWeeks).mockResolvedValue({ result: [], success: false, errors: ["No weeks"] })
        const { wrapper } = await mountSection()

        await wrapper.find("button[aria-label='Edit Unused']").trigger("click")

        expect(wrapper.findComponent({ name: "ManagementDialog" }).props("error")).toBe("No weeks")
    })

    it.each([
        { action: "add", open: "Add Didactic", expected: ["Equine Block", "Unused", "Renamed"] },
        { action: "edit", open: "Edit Unused", expected: ["Equine Block", "Renamed"] },
        { action: "delete", open: "Edit Unused", expected: ["Equine Block"] },
    ])(
        "keeps the list and shows the error when the reload after an $action fails",
        async ({ action, open, expected }) => {
            vi.mocked(DidacticService.saveDidactic).mockResolvedValue(
                ok(didactic(action === "add" ? 3 : 2, "Renamed", 0)),
            )
            vi.mocked(DidacticService.deleteDidactic).mockResolvedValue(ok(null))
            const { wrapper, dialogButton } = await mountSection()
            vi.mocked(DidacticService.getDidactics).mockResolvedValue({
                result: [],
                success: false,
                errors: ["Offline"],
            })
            await wrapper
                .findAll("button")
                .find((b) => b.attributes("aria-label") === open || b.text().includes(open))!
                .trigger("click")

            if (action === "delete") {
                await dialogButton("Delete")!.trigger("click")
            } else {
                wrapper.findComponent({ name: "ManagementDialog" }).vm.$emit("submit")
            }
            await flushPromises()

            expect(wrapper.findAll("tbody tr button").map((b) => b.attributes("aria-label"))).toStrictEqual(
                expected.map((name) => `Edit ${name}`),
            )
            expect(wrapper.text()).toContain("Offline")
        },
    )

    it("saves the edited settings without the student count and keeps the dialog open on failure", async () => {
        vi.mocked(DidacticService.saveDidactic).mockResolvedValue({
            result: null as never,
            success: false,
            errors: ["Nope"],
        })
        const { wrapper } = await mountSection()
        await wrapper.find("button[aria-label='Edit Unused']").trigger("click")

        const dialog = wrapper.findComponent({ name: "ManagementDialog" })
        dialog.vm.$emit("submit")
        await flushPromises()

        const { didacticId: _id, studentCount: _count, ...settings } = didactic(2, "Unused", 0)
        expect(DidacticService.saveDidactic).toHaveBeenCalledWith(2027, 2, settings)
        expect(dialog.props("error")).toBe("Nope")
        expect(dialog.props("modelValue")).toBeTruthy()
    })
})
