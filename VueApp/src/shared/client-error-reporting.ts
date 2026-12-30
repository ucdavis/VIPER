import type { App } from "vue"
import { useFetch } from "@/composables/ViperFetch"

// One bad page can throw the same error on every render, so each page load sends at most
// this many reports, and only one per distinct message.
const MAX_REPORTS_PER_PAGE = 10
const reported = new Set<string>()
let attempts = 0

// Match the server's StringLength limits, so a long stack is cut short rather than rejected.
const MAX_TEXT_LENGTH = 2000
const MAX_STACK_LENGTH = 8000
const MAX_SOURCE_LENGTH = 200

// String() throws on a value with no prototype, such as Promise.reject(Object.create(null)).
function describe(value: unknown): string {
    try {
        return String(value)
    } catch {
        return "Unknown error"
    }
}

function reportClientError(error: unknown, source: string): void {
    const err = error instanceof Error ? error : new Error(describe(error))
    // The server requires a message, and new Error() has an empty one.
    const message = err.message.trim() || err.name || "Unknown error"
    if (attempts >= MAX_REPORTS_PER_PAGE || reported.has(message)) {
        return
    }
    reported.add(message)
    attempts += 1

    void sendReport(message, {
        message: message.slice(0, MAX_TEXT_LENGTH),
        stack: err.stack?.slice(0, MAX_STACK_LENGTH),
        page: globalThis.location.pathname.slice(0, MAX_TEXT_LENGTH),
        source: source.slice(0, MAX_SOURCE_LENGTH),
    })
}

async function sendReport(message: string, body: Record<string, unknown>): Promise<void> {
    const { post } = useFetch()
    // Silent: a failed report must not open the error dialog for an error the user never saw.
    const result = await post(`${import.meta.env.VITE_API_URL}clientErrors`, body, { silent: true })
    // A failed post (say, before the antiforgery token is set) leaves the message free to be
    // sent again; attempts still caps the total.
    if (!result.success) {
        reported.delete(message)
    }
}

function installClientErrorReporting(app: App): void {
    app.config.errorHandler = (err, _instance, info) => {
        reportClientError(err, `vue: ${info}`)
        // Setting errorHandler silences Vue's own console output; this restores it as an
        // uncaught error. The window listener below then skips it as already reported.
        globalThis.reportError(err)
    }
    globalThis.addEventListener("error", (event) => reportClientError(event.error ?? event.message, "window.error"))
    globalThis.addEventListener("unhandledrejection", (event) => reportClientError(event.reason, "unhandledrejection"))
}

/** Test hook: forget what this page load has already reported. */
function resetReportedClientErrors(): void {
    reported.clear()
    attempts = 0
}

export { installClientErrorReporting, reportClientError, resetReportedClientErrors }
