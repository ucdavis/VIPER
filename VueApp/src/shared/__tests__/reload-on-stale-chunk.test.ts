import { reloadOnStaleChunk } from "@/shared/reload-on-stale-chunk"

const RELOADED_KEY = "viper.staleChunkReloaded"

type Handler = (event: Event) => void

// Captures the handler instead of registering it, so one test's listener cannot answer another's.
function install(ready: Promise<void>, reload: () => void): Handler {
    const addEventListener = vi.spyOn(globalThis, "addEventListener").mockReturnValue()
    reloadOnStaleChunk({ isReady: () => ready }, reload)
    return addEventListener.mock.calls[0]![1] as Handler
}

function failChunkLoad(handler: Handler): Event {
    const event = new Event("vite:preloadError", { cancelable: true })
    handler(event)
    return event
}

describe("reloadOnStaleChunk()", () => {
    it("reloads once, then lets the error through when the reloaded page fails to start", async () => {
        expect.hasAssertions()
        sessionStorage.clear()
        const reload = vi.fn<() => void>()
        const startup = Promise.reject(new Error("chunk missing"))
        const handler = install(startup, reload)
        await Promise.allSettled([startup])

        const first = failChunkLoad(handler)
        const second = failChunkLoad(handler)

        expect(reload).toHaveBeenCalledOnce()
        expect(first.defaultPrevented).toBeTruthy()
        expect(second.defaultPrevented).toBeFalsy()
    })

    it("reloads again for a later deploy once the reloaded page has started", async () => {
        expect.hasAssertions()
        sessionStorage.setItem(RELOADED_KEY, "1")
        const reload = vi.fn<() => void>()
        const startup = Promise.resolve()
        const handler = install(startup, reload)
        await Promise.allSettled([startup])

        failChunkLoad(handler)

        expect(reload).toHaveBeenCalledOnce()
    })

    // The router can finish starting between the reload request and the browser replacing the
    // page. Clearing the marker then would let a chunk that stays missing reload forever.
    it("keeps the marker when startup finishes after this page asked for a reload", async () => {
        expect.hasAssertions()
        sessionStorage.clear()
        const startup = Promise.resolve()
        const handler = install(startup, vi.fn<() => void>())

        // Raised in the same tick, so the startup check has not run yet.
        failChunkLoad(handler)
        await Promise.allSettled([startup])

        expect(sessionStorage.getItem(RELOADED_KEY)).toBe("1")
    })
})
