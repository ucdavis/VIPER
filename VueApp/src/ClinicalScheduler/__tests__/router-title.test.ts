import { clinicalSchedulerRouter as router } from "../router"
import { guardCapability } from "../router/guard-capability"

vi.mock("@/composables/RequireLogin", () => ({
    useRequireLogin: () => ({ requireLogin: () => Promise.resolve(true) }),
}))
vi.mock("../router/guard-capability")

describe("page title", () => {
    it("names each management page", async () => {
        vi.mocked(guardCapability).mockResolvedValue(true)
        document.title = "VIPER - Schedule by Rotation"

        await router.push("/ClinicalScheduler/manage/welcome-letters")

        expect(document.title).toBe("VIPER - Welcome Letters")
    })
})
