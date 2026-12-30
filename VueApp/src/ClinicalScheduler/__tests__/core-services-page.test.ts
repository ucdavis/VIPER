import { ManagementService } from "../services/management-service"
import CoreServicesPage from "../pages/CoreServicesPage.vue"
import type { CoreService } from "../types/management-types"
import { createTestWrapper, setupTest } from "./test-utils"

vi.mock("../services/management-service")

const ok = <T>(result: T) => ({ result, success: true, errors: [] })
const core = (coreId: number, settings: Partial<CoreService> = {}): CoreService => ({
    coreId,
    coreName: `Core ${coreId}`,
    emphasisId: 1,
    numWeeks: 2,
    minWeeks: null,
    maxWeeks: null,
    coreOrder: coreId,
    inUse: false,
    services: [{ serviceId: 1, serviceName: "Surgery" }],
    ...settings,
})

async function mountPage(cores: CoreService[], query: Record<string, string> = { emphasis: "1" }) {
    vi.mocked(ManagementService.getEmphases).mockResolvedValue(ok([{ clinicalEmphasisId: 1, name: "Small Animal" }]))
    vi.mocked(ManagementService.getServices).mockResolvedValue(
        ok([{ serviceId: 1, serviceName: "Surgery", active: false, minWeeks: 4, maxWeeks: 6 }] as never),
    )
    vi.mocked(ManagementService.getCoreServices).mockResolvedValue(ok(cores))
    const { router } = setupTest()
    await router.replace({ query })
    const wrapper = createTestWrapper({ component: CoreServicesPage, router })
    await vi.waitFor(() => expect(wrapper.text()).toContain(cores[0]!.coreName))
    return { wrapper, router }
}

async function openEditor(cores: CoreService[]) {
    const { wrapper } = await mountPage(cores)
    await wrapper
        .findAll("button")
        .find((b) => b.text().includes(cores[0]!.coreName))!
        .trigger("click")
}

const dialogText = () => document.body.querySelector("[role='dialog']")?.textContent ?? ""

describe("core services page checks", () => {
    afterEach(() => {
        document.body.innerHTML = ""
    })

    it("opens the first emphasis when the URL names none", async () => {
        const { router } = await mountPage([core(1)], {})

        expect(router.currentRoute.value.query.emphasis).toBe("1")
        expect(ManagementService.getCoreServices).toHaveBeenCalledWith(1)
    })

    it("warns about settings that look wrong", async () => {
        await openEditor([
            core(1, { coreName: "Twin", numWeeks: 3, minWeeks: 1, maxWeeks: 2 }),
            core(2, { coreName: "twin", coreOrder: 1 }),
        ])

        await vi.waitFor(() => expect(dialogText()).toContain("Another core service has this name."))
        expect(dialogText()).toContain("Order 1 is also used by twin.")
        expect(dialogText()).toContain("Inactive: Surgery.")
        expect(dialogText()).toContain("Weeks (3) is outside 1 to 2.")
        expect(dialogText()).toContain("No selected service offers 1 to 2 weeks.")
    })

    it("warns that a core without services cannot be met", async () => {
        await openEditor([core(1, { services: [] })])

        await vi.waitFor(() => expect(dialogText()).toContain("No service is selected"))
    })

    it("rejects a minimum above the maximum before saving", async () => {
        await openEditor([core(1, { minWeeks: 5, maxWeeks: 2 })])
        await vi.waitFor(() => expect(document.body.querySelector("form")).not.toBeNull())

        document.body.querySelector("form")!.dispatchEvent(new Event("submit"))

        await vi.waitFor(() => expect(dialogText()).toContain("Min is above max"))
        expect(ManagementService.saveCoreService).not.toHaveBeenCalled()
    })
})
