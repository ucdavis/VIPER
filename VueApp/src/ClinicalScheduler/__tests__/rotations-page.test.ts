import { flushPromises } from "@vue/test-utils"
import { ManagementService } from "../services/management-service"
import { PageDataService } from "../services/page-data-service"
import RotationsPage from "../pages/RotationsPage.vue"
import type { ManagedRotation, ManagedService } from "../types/management-types"
import { createTestWrapper, setupTest } from "./test-utils"

vi.mock("../services/management-service")
vi.mock("../services/page-data-service")

const rotation: ManagedRotation = {
    rotId: 10,
    name: "Surgery A",
    abbreviation: "SA",
    subjectCode: "DVM",
    courseNumber: "450",
    serviceId: 1,
    serviceName: "Surgery",
    serviceActive: true,
    assignable: true,
    active: true,
}
const retired = { serviceId: 2, serviceName: "Retired", active: false } as ManagedService
const ok = <T>(result: T) => ({ result, success: true, errors: [] })

async function openEditor(name: string) {
    const { router } = setupTest()
    const wrapper = createTestWrapper({ component: RotationsPage, router })
    await vi.waitFor(() => expect(wrapper.text()).toContain(name))
    await wrapper.find(`button[aria-label='Edit ${name}']`).trigger("click")
    await flushPromises()
    return wrapper
}

describe("rotations page", () => {
    beforeEach(() => {
        // Dialogs of earlier tests stay in the body
        document.body.innerHTML = ""
        vi.mocked(PageDataService.getPageData).mockResolvedValue({
            currentGradYear: 2027,
            currentSelectionYear: 2028,
            availableGradYears: [2027],
        })
        vi.mocked(ManagementService.getServices).mockResolvedValue(ok([retired]))
        vi.mocked(ManagementService.getGradeModes).mockResolvedValue(
            ok([{ rotId: 10, gradeModes: ["letter"], hasOtherWeekModes: true }]),
        )
        vi.mocked(ManagementService.getRotationCourses).mockResolvedValue(
            ok([{ subjectCode: "DVM", courseNumber: "450", title: "CARDIOLOGY" }]),
        )
        vi.mocked(ManagementService.getRotations).mockResolvedValue(ok([rotation]))
    })

    it("shows ColdFusion's columns and explains the asterisk", async () => {
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: RotationsPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("* Some weeks differ"))

        expect(wrapper.findAll("th").map((th) => th.text().replace("arrow_upward", ""))).toStrictEqual([
            "Rotation",
            "VOLES",
            "Course",
            "Service",
            "Assignable by Brain",
            "Grade mode",
            "Actions",
        ])
        // Course number alone, as ColdFusion listed it
        expect(wrapper.findAll("tbody td")[2]!.text()).toBe("450")
    })

    it("opens Pre-Schedule in VIPER 1 for the selected year", async () => {
        const { router } = setupTest()
        const wrapper = createTestWrapper({ component: RotationsPage, router })
        await vi.waitFor(() => expect(wrapper.find("a[aria-label^='Pre-Schedule']").exists()).toBeTruthy())

        const page = encodeURIComponent("/clinicalscheduler/manage/default.cfm?page=preSchedule&rotID=10")
        expect(wrapper.find("a[aria-label^='Pre-Schedule']").attributes("href")).toBe(
            `/clinicalscheduler/default.cfm?page=gradYear&GradYear=2027&returnUrl=${page}`,
        )
    })

    it("names a matching Banner course and warns about nothing", async () => {
        await openEditor("Surgery A")

        expect(document.body.textContent).toContain("CARDIOLOGY")
        expect(document.body.textContent).not.toContain("is not in Banner")
    })

    it("warns about an unknown course, an inactive service and duplicates of another active rotation", async () => {
        const bad = { ...rotation, rotId: 11, name: "surgery a", courseNumber: "0", serviceId: 2 }
        vi.mocked(ManagementService.getRotations).mockResolvedValue(ok([rotation, bad]))

        await openEditor("surgery a")

        const text = document.body.textContent
        expect(text).toContain("Course DVM 0 is not in Banner.")
        expect(text).toContain("The service Retired is inactive.")
        expect(text).toContain("Another active rotation is already named Surgery A.")
        expect(text).toContain("Surgery A already uses the VOLES abbreviation SA.")
    })

    it("does not warn about courses when Banner's courses cannot be loaded", async () => {
        vi.mocked(ManagementService.getRotationCourses).mockResolvedValue({ result: [], success: false, errors: ["x"] })
        vi.mocked(ManagementService.getRotations).mockResolvedValue(ok([{ ...rotation, courseNumber: "999" }]))

        await openEditor("Surgery A")

        expect(document.body.textContent).not.toContain("is not in Banner")
    })
})
