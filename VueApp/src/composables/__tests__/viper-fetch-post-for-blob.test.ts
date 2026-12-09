import { createPinia, setActivePinia } from "pinia"
import { useErrorStore } from "@/store/ErrorStore"
import { postForBlob } from "@/composables/ViperFetch"

/**
 * PostForBlob reports a non-ok HTTP response through the generic error store already; this covers
 * the gap where fetch itself rejects before any response (offline, DNS, CORS) - that must reach
 * the same error store, not vanish as an unhandled rejection.
 */

describe("postForBlob transport failures", () => {
    it("reports a transport failure through the error store and rethrows", async () => {
        expect.hasAssertions()
        setActivePinia(createPinia())
        const failure = new TypeError("Failed to fetch")
        vi.stubGlobal("fetch", vi.fn().mockRejectedValue(failure))

        await expect(postForBlob("/api/export", {})).rejects.toThrow(failure)

        const errorStore = useErrorStore()
        expect(errorStore.errorMessage).toContain("Failed to fetch")
    })
})
