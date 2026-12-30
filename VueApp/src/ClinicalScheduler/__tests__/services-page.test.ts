import { flushPromises } from "@vue/test-utils"
import { ManagementService } from "../services/management-service"
import { PageDataService } from "../services/page-data-service"
import ServicesPage from "../pages/ServicesPage.vue"
import type { ManagedService } from "../types/management-types"
import { createTestWrapper, setupTest } from "./test-utils"

vi.mock("../services/management-service")
vi.mock("../services/page-data-service")
vi.mock("../services/year-settings-service")

const service = (serviceId: number, serviceName: string, settings: Partial<ManagedService> = {}) =>
    ({
        serviceId,
        serviceName,
        shortName: serviceName,
        active: true,
        chiefs: [],
        minWeeks: null,
        maxWeeks: null,
        minConsecutiveWeeks: 1,
        minStudents: null,
        maxStudents: null,
        hardMin: null,
        hardMax: null,
        canvasCourseId: null,
        scheduleEditPermission: null,
        lastModified: null,
        ...settings,
    }) as unknown as ManagedService
const ok = <T>(result: T) => ({ result, success: true, errors: [] })

const surgery = service(1, "Surgery", {
    minWeeks: 2,
    maxWeeks: 4,
    minConsecutiveWeeks: 2,
    minStudents: 3,
    maxStudents: 6,
    hardMin: 1,
    hardMax: 8,
    summerVisiting: true,
    saService: true,
    canvasCourseId: 500,
    lastModified: "2025-03-09T00:00:00",
    modifiedByName: "Doe, Jane",
})

async function openPage(services: ManagedService[]) {
    vi.mocked(ManagementService.getServices).mockResolvedValue(ok(services))
    vi.mocked(ManagementService.getService).mockImplementation((id) =>
        Promise.resolve(ok(services.find((s) => s.serviceId === id)!)),
    )
    const { router } = setupTest()
    const wrapper = createTestWrapper({ component: ServicesPage, router })
    await vi.waitFor(() => expect(wrapper.text()).toContain(services[0]!.serviceName))
    return wrapper
}

async function edit(wrapper: Awaited<ReturnType<typeof openPage>>, name: string) {
    await wrapper.find(`button[aria-label='Edit ${name}']`).trigger("click")
    await flushPromises()
}

describe("services page", () => {
    beforeEach(() => {
        document.body.innerHTML = ""
        vi.mocked(PageDataService.getPageData).mockResolvedValue({
            currentGradYear: 2027,
            currentSelectionYear: 2028,
            availableGradYears: [2027],
        })
        vi.mocked(ManagementService.getEditPermissions).mockResolvedValue(ok(["SVMSecure.ClnSched.Edit.Sx"]))
    })

    it("shows ColdFusion's columns and values", async () => {
        const wrapper = await openPage([surgery])

        const headings = wrapper.findAll("th").map((th) => th.text().replace("arrow_upward", ""))
        expect(headings).toStrictEqual([
            "Service",
            "Weeks min / max, min consecutive",
            "Students min / max, hard min / max",
            "Intensive",
            "Approval",
            "Summer",
            "EC weekend",
            "Requestable",
            "Rate crowding",
            "Type",
            "Canvas",
        ])
        expect(wrapper.text()).toContain("2 / 4\n2")
        expect(wrapper.text()).toContain("3 / 6\n1 / 8")
        expect(wrapper.text()).toContain("Visiting")
        expect(wrapper.find("a[href='https://canvas.ucdavis.edu/courses/500']").exists()).toBe(true)
    })

    it("loads the inactive services only when asked, keeping the order", async () => {
        const wrapper = await openPage([surgery, service(3, "Anesthesia")])
        expect(ManagementService.getServices).toHaveBeenCalledExactlyOnceWith(true)
        vi.mocked(ManagementService.getServices).mockResolvedValue(ok([service(2, "Cardiology", { active: false })]))

        await wrapper.find("[role='switch']").trigger("click")
        await flushPromises()

        expect(ManagementService.getServices).toHaveBeenLastCalledWith(false)
        const names = wrapper.findAll("button[aria-label^='Edit ']").map((b) => b.attributes("aria-label"))
        expect(names).toStrictEqual(["Edit Anesthesia", "Edit Cardiology", "Edit Surgery"])

        await wrapper.find("[role='switch']").trigger("click")
        await wrapper.find("[role='switch']").trigger("click")
        expect(ManagementService.getServices).toHaveBeenCalledTimes(2)
    })

    it("does not open the editor when the whole service cannot be loaded", async () => {
        const wrapper = await openPage([surgery])
        vi.mocked(ManagementService.getService).mockResolvedValue({
            result: undefined as never,
            success: false,
            errors: ["Not available."],
        })

        await edit(wrapper, "Surgery")

        expect(wrapper.text()).toContain("Not available.")
        expect(document.querySelector("form")).toBeNull()
    })

    it("finds a service by its chief", async () => {
        const chiefs = [{ id: 1, mothraId: "m1", fullName: "Stern, Joshua" }]
        const wrapper = await openPage([surgery, service(2, "Cardiology", { chiefs })])

        await wrapper.find("input[type='search']").setValue("stern")

        await vi.waitFor(() => expect(wrapper.text()).not.toContain("Surgery"))
        expect(wrapper.text()).toContain("Cardiology")
    })

    it("warns about unusual values in the editor", async () => {
        const other = service(2, "Cardiology", { canvasCourseId: 500 })
        const odd = service(1, "Surgery", {
            shortName: "cardiology",
            maxWeeks: 2,
            minConsecutiveWeeks: 4,
            minStudents: 2,
            maxStudents: 6,
            hardMin: 3,
            hardMax: 5,
            canvasCourseId: 500,
            scheduleEditPermission: "SVMSecure.ClnSched.Edit.Typo",
        })
        const wrapper = await openPage([odd, other])

        await edit(wrapper, "Surgery")

        const text = document.body.textContent
        expect(text).toContain("Cardiology already uses the short name Cardiology.")
        expect(text).toContain("Min consecutive weeks is above maximum weeks.")
        expect(text).toContain("Hard minimum is above minimum students.")
        expect(text).toContain("Hard maximum is below maximum students.")
        expect(text).toContain("Cardiology already uses this Canvas course.")
        expect(text).toContain("RAPS has no permission named SVMSecure.ClnSched.Edit.Typo")
    })

    it("shows who last changed the service", async () => {
        const wrapper = await openPage([surgery])

        await edit(wrapper, "Surgery")

        expect(document.body.textContent).toContain("Last modified 3/9/2025 by Doe, Jane")
    })

    it("does not save a maximum below its minimum", async () => {
        const wrapper = await openPage([service(1, "Surgery", { minStudents: 5, maxStudents: 2 })])
        await edit(wrapper, "Surgery")

        document.querySelector("form")!.dispatchEvent(new Event("submit"))
        await flushPromises()

        await vi.waitFor(() => expect(document.body.textContent).toContain("Below the minimum students"))
        expect(ManagementService.saveService).not.toHaveBeenCalled()
    })

    it("does not save without the minimum consecutive weeks", async () => {
        const wrapper = await openPage([service(1, "Surgery", { minConsecutiveWeeks: null })])
        await edit(wrapper, "Surgery")

        document.querySelector("form")!.dispatchEvent(new Event("submit"))
        await flushPromises()

        await vi.waitFor(() => expect(document.body.textContent).toContain("Required"))
        expect(ManagementService.saveService).not.toHaveBeenCalled()
    })

    it("adds a typed chief before saving", async () => {
        const wrapper = await openPage([surgery])
        let finishAdding!: (response: ReturnType<typeof ok<typeof surgery>>) => void
        vi.mocked(ManagementService.addChief).mockReturnValue(
            new Promise((resolve) => {
                finishAdding = resolve
            }),
        )
        vi.mocked(ManagementService.saveService).mockResolvedValue(ok(surgery))
        await edit(wrapper, "Surgery")
        wrapper.findComponent({ name: "ServiceChiefsEditor" }).vm.$emit("update:email", "jdoe@ucdavis.edu")
        await flushPromises()

        document.querySelector("form")!.dispatchEvent(new Event("submit"))

        await vi.waitFor(() => expect(ManagementService.addChief).toHaveBeenCalledWith(1, "jdoe@ucdavis.edu"))
        expect(ManagementService.saveService).not.toHaveBeenCalled()
        finishAdding(ok(surgery))
        await vi.waitFor(() => expect(ManagementService.saveService).toHaveBeenCalled())
    })
})
