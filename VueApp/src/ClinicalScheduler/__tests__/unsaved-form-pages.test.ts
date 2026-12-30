import { enableAutoUnmount, flushPromises, mount } from "@vue/test-utils"
import type { Component } from "vue"
import { Quasar } from "quasar"
import { createMemoryHistory, createRouter, RouterView } from "vue-router"
import ManagementDialog from "../components/ManagementDialog.vue"
import TemplatesPage from "../pages/TemplatesPage.vue"
import WeeklyPrefsPage from "../pages/WeeklyPrefsPage.vue"
import YearSettingsPage from "../pages/YearSettingsPage.vue"
import { DidacticService } from "../services/didactic-service"
import { ManagementService } from "../services/management-service"
import { PageDataService } from "../services/page-data-service"
import { YearSettingsService } from "../services/year-settings-service"

vi.mock("../services/didactic-service")
vi.mock("../services/management-service")
vi.mock("../services/page-data-service")
vi.mock("../services/year-settings-service")
const mockConfirmAction = vi.fn<(...args: unknown[]) => Promise<boolean>>()
vi.mock("@/composables/use-confirm-dialog", () => ({
    useConfirmDialog: () => ({ confirmAction: (...args: unknown[]) => mockConfirmAction(...args) }),
}))

enableAutoUnmount(afterEach)

const ok = <T>(result: T) => ({ result, success: true, errors: [] })

/** Opens the page as the app does, inside a RouterView, so its leave guards are registered */
async function openPage(component: Component, url: string) {
    const router = createRouter({
        history: createMemoryHistory(),
        routes: [
            { path: "/form", component },
            { path: "/other", component: { render: () => null } },
        ],
    })
    await router.push(url)
    const wrapper = mount(RouterView, { global: { plugins: [[Quasar, {}], router] } })
    await flushPromises()
    return { router, wrapper }
}

describe("leaving a scheduler form", () => {
    beforeEach(() => {
        mockConfirmAction.mockResolvedValue(false)
        vi.mocked(PageDataService.getPageData).mockResolvedValue({
            currentGradYear: 2027,
            currentSelectionYear: 2027,
            availableGradYears: [2027],
        })
        vi.mocked(YearSettingsService.getWeeks).mockResolvedValue(ok([]))
        vi.mocked(YearSettingsService.getExpected).mockResolvedValue(
            ok({ saStreamCrn: null, laStreamCrn: null, numWeeks: null }),
        )
        vi.mocked(YearSettingsService.getYears).mockResolvedValue(
            ok([
                {
                    gradYear: 2027,
                    openDate: "2026-01-10T08:00:00",
                    closeDate: "2026-02-10T17:00:00",
                    numWeeks: 52,
                    saStreamCrn: "",
                    laStreamCrn: "",
                    extRequestOpen: null,
                    extRequestDeadline: null,
                    extRequestReopen: null,
                    defaultGradYear: false,
                    defaultSelectionYear: false,
                    publishSchedule: false,
                },
            ]),
        )
        vi.mocked(DidacticService.getDidactics).mockResolvedValue(ok([]))
        vi.mocked(DidacticService.getCourses).mockResolvedValue(ok([]))
        vi.mocked(DidacticService.getPrimaryEmphases).mockResolvedValue(ok([]))
        vi.mocked(ManagementService.getEmphases).mockResolvedValue(ok([]))
        vi.mocked(ManagementService.getTemplates).mockResolvedValue(ok([]))
        vi.mocked(ManagementService.getRotations).mockResolvedValue(ok([]))
        vi.mocked(ManagementService.getWeeklyPrefs).mockResolvedValue(
            ok({
                rotId: 1,
                gradYear: 2027,
                gradeMode: null,
                weeks: [
                    {
                        rotationWeeklyPrefId: 1,
                        weekId: 1,
                        weekNum: 1,
                        dateStart: "2026-05-11T00:00:00",
                        dateEnd: "2026-05-17T00:00:00",
                        startWeek: false,
                        minStudents: 1,
                        maxStudents: 2,
                        closed: false,
                        virtual: false,
                        gradeMode: null,
                        gradeModeLevel: null,
                    },
                ],
            }),
        )
    })

    const PAGES: [string, Component, string, string][] = [
        ["year settings", YearSettingsPage, "/form?year=2027", "input[aria-label='Opens *']"],
        ["email templates", TemplatesPage, "/form", "input[aria-label='Label *']"],
        [
            "weekly preferences",
            WeeklyPrefsPage,
            "/form?year=2027&rotation=1",
            "input[aria-label='Week 1 minimum students']",
        ],
    ]

    it.each(PAGES)("asks on %s only after an edit", async (_name, page, url, field) => {
        const { router, wrapper } = await openPage(page, url)
        await router.push("/other")
        expect(mockConfirmAction).not.toHaveBeenCalled()
        await router.push(url)
        await flushPromises()

        await wrapper.find(field).setValue("2")
        await router.push("/other")

        expect(mockConfirmAction).toHaveBeenCalledOnce()
        expect(router.currentRoute.value.path).toBe("/form")
    })

    it("asks when a dialog with edits is open, and closes it once discarded", async () => {
        mockConfirmAction.mockResolvedValue(true)
        const page = {
            components: { ManagementDialog },
            data: () => ({ open: true, form: { name: "A" } }),
            template: `<ManagementDialog v-model="open" title="Edit" :form="form" is-edit :saving="false" :error="null" />`,
        }
        const { router, wrapper } = await openPage(page, "/form")
        const vm = wrapper.findComponent(page).vm as unknown as { open: boolean; form: { name: string } }
        vm.form = { name: "B" }
        await flushPromises()

        await router.push("/form?year=2026")

        expect(mockConfirmAction).toHaveBeenCalledOnce()
        expect(vm.open).toBeFalsy()
    })
})
