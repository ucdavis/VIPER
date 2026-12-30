import { reportClientError, resetReportedClientErrors } from "@/shared/client-error-reporting"

const postMock = vi.fn<
    (url: string, body: Record<string, unknown>, options: Record<string, unknown>) => Promise<unknown>
>(() => Promise.resolve({ success: true }))
vi.mock("@/composables/ViperFetch", () => ({
    useFetch: () => ({ post: postMock }),
}))

const REPORT_LIMIT = 10

// Reported messages are remembered per page load, so each test starts from a clean slate.
function freshPage(): void {
    resetReportedClientErrors()
}

describe("reportClientError()", () => {
    it("posts the message, stack, page and source", () => {
        expect.assertions(4)
        freshPage()
        const error = new Error("boom")
        reportClientError(error, "vue: render function")

        expect(postMock).toHaveBeenCalledOnce()
        const [url, body, options] = postMock.mock.calls[0]!
        expect(url).toMatch(/clientErrors$/u)
        expect(body).toStrictEqual({
            message: "boom",
            stack: error.stack,
            page: globalThis.location.pathname,
            source: "vue: render function",
        })
        // A failed report must not open the error dialog.
        expect(options).toStrictEqual({ silent: true })
    })

    it("falls back to the error name when the message is empty", () => {
        expect.assertions(1)
        freshPage()
        reportClientError(new TypeError("  "), "window.error")

        expect(postMock.mock.calls[0]![1].message).toBe("TypeError")
    })

    it("reports a non-Error value by its text", () => {
        expect.assertions(1)
        freshPage()
        reportClientError("plain rejection", "unhandledrejection")

        expect(postMock.mock.calls[0]![1].message).toBe("plain rejection")
    })

    it("reports a value that cannot become a string as an unknown error", () => {
        expect.assertions(1)
        freshPage()
        reportClientError(Object.create(null), "unhandledrejection")

        expect(postMock.mock.calls[0]![1].message).toBe("Unknown error")
    })

    it("sends each message once per page load", () => {
        expect.assertions(1)
        freshPage()
        // The Vue handler re-raises through reportError, so the window listener sees it again.
        reportClientError(new Error("boom"), "vue: render function")
        reportClientError(new Error("boom"), "window.error")

        expect(postMock).toHaveBeenCalledOnce()
    })

    it("stops after ten distinct errors", () => {
        expect.assertions(1)
        freshPage()
        for (const i of Array.from({ length: REPORT_LIMIT + 5 }, (_, n) => n)) {
            reportClientError(new Error(`boom ${i}`), "window.error")
        }

        expect(postMock).toHaveBeenCalledTimes(REPORT_LIMIT)
    })

    it("sends a message again after its report fails", async () => {
        expect.assertions(1)
        freshPage()
        postMock.mockResolvedValueOnce({ success: false })
        reportClientError(new Error("early"), "vue: setup function")
        // The reporter awaited this promise first, so its failure handling has run once it settles.
        await postMock.mock.results[0]!.value
        reportClientError(new Error("early"), "window.error")

        expect(postMock).toHaveBeenCalledTimes(2)
    })
})
