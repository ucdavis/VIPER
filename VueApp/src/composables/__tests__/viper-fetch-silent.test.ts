import { createPinia, setActivePinia } from "pinia"
import { useErrorStore } from "@/store/ErrorStore"
import { useFetch } from "@/composables/ViperFetch"

// Background requests such as browser error reports must fail quietly: the error goes back in
// the result, and the error store that drives the error dialog stays untouched.
describe("useFetch silent option", () => {
    it("keeps a transport failure out of the error store", async () => {
        expect.hasAssertions()
        setActivePinia(createPinia())
        vi.stubGlobal("fetch", vi.fn().mockRejectedValue(new TypeError("Failed to fetch")))

        const result = await useFetch().post("/api/clientErrors", {}, { silent: true })

        expect(result.success).toBeFalsy()
        expect(result.errors).toStrictEqual(["TypeError: Failed to fetch"])
        expect(useErrorStore().errorMessage).toBeFalsy()
    })

    it("returns a rejected envelope as a failure without touching the error store", async () => {
        expect.hasAssertions()
        setActivePinia(createPinia())
        const body = { success: false, result: null, errorMessage: "Rejected" }
        vi.stubGlobal("fetch", vi.fn().mockResolvedValue(Response.json(body)))

        const result = await useFetch().post("/api/clientErrors", {}, { silent: true })

        expect(result.success).toBeFalsy()
        expect(result.errors).toStrictEqual(["Rejected"])
        expect(useErrorStore().errorMessage).toBeFalsy()
    })

    it("returns an auth failure without touching the error store", async () => {
        expect.hasAssertions()
        setActivePinia(createPinia())
        vi.stubGlobal("fetch", vi.fn().mockResolvedValue(Response.json({}, { status: 401 })))

        const result = await useFetch().post("/api/clientErrors", {}, { silent: true })

        expect(result.success).toBeFalsy()
        expect(result.status).toBe(401)
        expect(useErrorStore().status).toBeNull()
    })

    it("still reports an auth failure without it", async () => {
        expect.hasAssertions()
        setActivePinia(createPinia())
        vi.stubGlobal("fetch", vi.fn().mockResolvedValue(Response.json({}, { status: 401 })))

        await useFetch().post("/api/anything", {})

        expect(useErrorStore().status).toBe(401)
    })

    it("still reports a transport failure without it", async () => {
        expect.hasAssertions()
        setActivePinia(createPinia())
        vi.stubGlobal("fetch", vi.fn().mockRejectedValue(new TypeError("Failed to fetch")))

        await useFetch().post("/api/anything", {})

        expect(useErrorStore().errorMessage).toContain("Failed to fetch")
    })
})
