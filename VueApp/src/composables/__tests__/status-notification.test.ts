import { showStatusNotification } from "@/composables/status-notification"

/**
 * Unit tests for showStatusNotification: one toast reused across calls, rather than a new one
 * stacked per call, so a quick second call can't leave two messages on screen at once.
 */

const DISPLAY_MS = 3000
const FADE_MS = 350

function toasts(): HTMLElement[] {
    return [...document.querySelectorAll<HTMLElement>(".viper-status-notification")]
}

async function flushMicrotasks() {
    await Promise.resolve()
}

describe("status notification toast", () => {
    beforeEach(() => vi.useFakeTimers())

    afterEach(async () => {
        vi.runOnlyPendingTimers()
        await flushMicrotasks()
        vi.useRealTimers()
        document.body.innerHTML = ""
    })

    it("shows the message, then removes the toast after the display and fade duration", async () => {
        expect.hasAssertions()
        showStatusNotification("Saved.")
        await flushMicrotasks()

        expect(toasts()).toHaveLength(1)
        expect(toasts()[0]?.textContent).toBe("Saved.")

        vi.advanceTimersByTime(DISPLAY_MS + FADE_MS)
        expect(toasts()).toHaveLength(0)
    })

    it("replaces an on-screen toast instead of stacking a second one", async () => {
        expect.hasAssertions()
        showStatusNotification("Copied 2 email addresses.")
        await flushMicrotasks()
        vi.advanceTimersByTime(DISPLAY_MS - 1)

        showStatusNotification("The email addresses could not be copied.")
        await flushMicrotasks()

        expect(toasts()).toHaveLength(1)
        expect(toasts()[0]?.textContent).toBe("The email addresses could not be copied.")

        // The first call's display timer must not still fire and remove the reused toast early.
        vi.advanceTimersByTime(1)
        expect(toasts()).toHaveLength(1)

        vi.advanceTimersByTime(DISPLAY_MS + FADE_MS)
        expect(toasts()).toHaveLength(0)
    })
})
