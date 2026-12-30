import { PageDataService } from "../services/page-data-service"
import { YearSettingsService } from "../services/year-settings-service"
import WeeksPage from "../pages/WeeksPage.vue"
import { weekFormWarnings, weekListWarnings } from "../utils/week-checks"
import type { ManagedWeek } from "../types/management-types"
import { createTestWrapper, setupTest } from "./test-utils"

vi.mock("../services/year-settings-service")
vi.mock("../services/page-data-service")

const week = (weekNum: number, dateStart: string, dateEnd: string, termCode = 202_602): ManagedWeek => ({
    weekId: weekNum,
    weekNum,
    dateStart: `${dateStart}T00:00:00`,
    dateEnd: `${dateEnd}T00:00:00`,
    termCode,
    startWeek: true,
    extendedRotation: false,
    forcedVacation: false,
    sharedWithGradYears: [],
})
// Three Monday-to-Sunday weeks in a row
const weeks = [
    week(1, "2026-04-13", "2026-04-19"),
    week(2, "2026-04-20", "2026-04-26"),
    week(3, "2026-04-27", "2026-05-03"),
]
const form = (dateStart: string, dateEnd: string, termCode = 202_602) => ({
    dateStart,
    dateEnd,
    termCode,
    startWeek: true,
    extendedRotation: false,
})

describe("week checks", () => {
    it("says nothing about weeks in order", () => {
        expect(weekListWarnings(weeks)).toStrictEqual([])
        expect(weekFormWarnings(form("2026-04-20", "2026-04-26"), weeks[1]!, weeks)).toStrictEqual([])
    })

    it("names the weeks with gaps, odd lengths, terms going back, no term and no start", () => {
        const warnings = weekListWarnings([
            { ...week(1, "2026-04-13", "2026-04-19", 202_609), startWeek: false },
            week(2, "2026-04-27", "2026-05-02"),
            week(3, "2026-05-04", "2026-05-10"),
            week(4, "2026-05-11", "2026-05-17"),
            week(5, "2026-05-18", "2026-05-24", 999_999),
        ])

        expect(warnings).toStrictEqual([
            "There are days missing after weeks 1, 2. Fix the dates.",
            "Week 2: not Monday to Sunday. Check the dates.",
            "Weeks 2-4: term is earlier than a previous week's. Check the term code.",
            "Week 5: no term (999999). Set the term code.",
            "Week 1 is not a start week. Edit it and check Start week.",
        ])
    })

    it("warns about entered dates and terms that do not fit the neighbouring weeks", () => {
        const check = (value: ReturnType<typeof form>) => weekFormWarnings(value, weeks[1]!, weeks)

        expect(check(form("2026-04-19", "2026-04-26"))).toStrictEqual([
            "A week normally runs Monday to Sunday.",
            "These dates overlap week 1.",
        ])
        expect(check(form("2026-04-21", "2026-04-25", 202_509))).toStrictEqual([
            "A week normally runs Monday to Sunday.",
            "This leaves days missing after week 1.",
            "This leaves days missing before week 3.",
            "The term is earlier than week 1's (202602).",
        ])
    })
})

describe("weeks page", () => {
    beforeEach(() => {
        vi.mocked(PageDataService.getPageData).mockResolvedValue({
            currentGradYear: 2027,
            currentSelectionYear: 2028,
            availableGradYears: [2027, 2028],
        })
        vi.mocked(YearSettingsService.getWeeks).mockResolvedValue({ result: weeks, success: true, errors: [] })
    })

    it("shows VIPER 1's columns with short dates and locks week 1 as a start week", async () => {
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: WeeksPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("Week 1"))
        expect(wrapper.findAll("th").map((th) => th.text())).toStrictEqual([
            "Week",
            "Start",
            "End",
            "Extended rotation",
            "Term code",
            "Start week",
            "Forced vacation",
        ])
        expect(wrapper.text()).toContain("4/13/2026")

        await wrapper.find("button[aria-label='Edit Week 1']").trigger("click")

        const dialog = wrapper.findComponent({ name: "RecordFormDialog" })
        const startWeek = dialog.findComponent({ name: "QCheckbox" })
        expect(startWeek.props("disable")).toBeTruthy()
    })
})
