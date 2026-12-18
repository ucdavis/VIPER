import { useGenericErrorHandler } from "./ErrorHandler"
import { useUserStore } from "@/store/UserStore"
import { ValidationError } from "./validation-error"
import { AuthError } from "./auth-error"

const errorHandler = useGenericErrorHandler()

const HTTP_STATUS = {
    BAD_REQUEST: 400,
    UNAUTHORIZED: 401,
    FORBIDDEN: 403,
    NOT_FOUND: 404,
    CONFLICT: 409,
    NO_CONTENT: 204,
    ACCEPTED: 202,
} as const

type Pagination = {
    page: number
    perPage: number
    pages: number
    totalRecords: number
    next: string | null
    previous: string | null
}

type Result = {
    result: any
    errors: any
    success: boolean
    pagination: Pagination | null
    status: number | null
}

type UrlParams = {
    [key: string]: string | number | null | undefined
}

function createUrlSearchParams(obj: UrlParams): URLSearchParams {
    const params = new URLSearchParams()
    for (const [key, value] of Object.entries(obj)) {
        if (value !== null && value !== undefined && typeof key === "string") {
            params.append(key, value.toString())
        }
    }
    return params
}

function addHeader(options: any, headerName: string, headerValue: string) {
    if (options.headers === undefined) {
        options.headers = {}
    }
    if (typeof headerName === "string" && !Object.hasOwn(options.headers, headerName)) {
        Object.defineProperty(options.headers, headerName, {
            value: headerValue,
            enumerable: true,
            writable: true,
            configurable: true,
        })
    }
}

function extractErrorMessage(result: any): string {
    if (result.errorMessage !== null && result.errorMessage !== undefined) {
        return result.errorMessage
    }
    if (result.detail !== null && result.detail !== undefined) {
        return result.detail
    }
    if (result.statusText !== null && result.statusText !== undefined) {
        return result.statusText
    }
    return ""
}

function isAntiforgeryError(status: number, result: any): boolean {
    return (
        status === HTTP_STATUS.BAD_REQUEST &&
        typeof result?.errorMessage === "string" &&
        result.errorMessage.toLowerCase().includes("antiforgery")
    )
}

async function handleViperFetchError(response: any) {
    if (!response.ok) {
        let result = null
        let message = ""
        let isAuthError = false
        try {
            try {
                result = await response.json()
            } catch {
                result = response
            }
            if (response.status === HTTP_STATUS.UNAUTHORIZED || response.status === HTTP_STATUS.FORBIDDEN) {
                isAuthError = true
            } else if (isAntiforgeryError(response.status, result)) {
                // CSRF token expired or invalid - treat as auth error so user refreshes
                isAuthError = true
                message = result.errorMessage
            } else {
                message = extractErrorMessage(result)
            }
        } catch {
            throw new Error("An error occurred")
        }
        if (isAuthError) {
            const authMessage =
                message ||
                result?.errorMessage ||
                (response.status === HTTP_STATUS.FORBIDDEN
                    ? "You don't have permission to perform this action."
                    : "You are not logged in.")
            throw new AuthError(authMessage, response.status)
        } else {
            throw new ValidationError(message, result?.errors, response.status)
        }
    }
    return response
}

async function fetchWrapper(url: string, options: any = {}) {
    // Silent: report failures only in the returned result, never in the global error UI.
    const silent = options.silent === true
    if (options.headers === undefined) {
        options.headers = {}
    }

    const userStore = useUserStore()
    const token = userStore.userInfo.token || ""
    addHeader(options, "X-CSRF-TOKEN", token)

    let errors: string[] = []
    let httpStatus: number | null = null
    const result = await fetch(url, options)
        .then((r) => handleViperFetchError(r))
        .then((r) => (r.status === HTTP_STATUS.NO_CONTENT || r.status === HTTP_STATUS.ACCEPTED ? r : r.json()))
        .then((r) => {
            let intialResult = r
            if (r.success !== undefined) {
                if (silent) {
                    if (!r.success) {
                        errors = [r.errorMessage || "Request failed"]
                    }
                } else if (!r.success || r.result === undefined) {
                    errorHandler.handleError(r)
                }
                intialResult = r.result
            }
            return r.pagination ? { result: intialResult, pagination: r.pagination } : intialResult
        })
        .catch((error: unknown) => {
            if (error instanceof ValidationError) {
                // Extract structured errors, falling back to message
                let validationErrors: string[] = []
                if (Array.isArray(error.errors)) {
                    validationErrors = error.errors
                } else if (error.errors && typeof error.errors === "object") {
                    validationErrors = Object.values(error.errors).flat()
                }
                errors = validationErrors.length > 0 ? validationErrors : [error.message]
                httpStatus = error.status ?? null
            } else if (error instanceof AuthError) {
                if (!silent) {
                    errorHandler.handleAuthError(error?.message, error.status)
                }
                errors = [error?.message || "Authentication error"]
                httpStatus = error.status ?? null
            } else if (silent) {
                errors = [String(error)]
            } else {
                // String() matches what handleError's join() did with a non-string value.
                errorHandler.handleError(String(error))
                errors = errorHandler.errors.value
            }
        })
    const resultObj: Result = {
        result,
        errors,
        success: errors.length === 0,
        pagination: null,
        status: httpStatus,
    }
    if (result && result.pagination) {
        resultObj.pagination = result.pagination
        resultObj.result = result.result
    }
    return resultObj
}

async function postForBlob(
    url: string = "",
    body: any = {},
    options: any = {},
): Promise<{ blob: Blob; filename: string | null }> {
    options.method = "POST"
    options.body = JSON.stringify(body)
    addHeader(options, "Content-Type", "application/json")

    if (options.headers === undefined) {
        options.headers = {}
    }

    const userStore = useUserStore()
    const token = userStore.userInfo.token || ""
    addHeader(options, "X-CSRF-TOKEN", token)

    // A transport failure (offline, DNS, CORS) rejects before any response - unlike a non-ok
    // response below, nothing else here reports it.
    const response = await fetch(url, options).catch((error: unknown) => {
        errorHandler.handleError(String(error))
        throw error
    })

    if (!response.ok) {
        let message = ""
        let isAuthError = false

        if (response.status === HTTP_STATUS.UNAUTHORIZED || response.status === HTTP_STATUS.FORBIDDEN) {
            isAuthError = true
            message = "Authentication required"
        } else {
            try {
                const result = await response.json()
                message = result.errorMessage || result.detail || response.statusText
            } catch {
                message = response.statusText || "An error occurred"
            }
        }

        if (isAuthError) {
            errorHandler.handleAuthError(message, response.status)
        } else {
            errorHandler.handleError(message)
        }

        throw new Error(message)
    }

    // Extract filename from Content-Disposition header
    const contentDisposition = response.headers.get("Content-Disposition")
    let filename: string | null = null

    if (contentDisposition) {
        // Try to extract filename from Content-Disposition header
        // Format: attachment; filename="filename.ext" or attachment; filename=filename.ext
        const filenameMatch = contentDisposition.match(
            /filename[^;=\n]*=(?<filename>(?<quote>['"]).*?\k<quote>|[^;\n]*)/u,
        )
        if (filenameMatch?.groups?.filename) {
            filename = filenameMatch.groups.filename.replaceAll(/['"]/gu, "")
        }
    }

    const blob = await response.blob()
    return { blob, filename }
}

function useFetch() {
    async function get(url: string = "", options: any = {}): Promise<Result> {
        options.method = "GET"
        addHeader(options, "Content-Type", "application/json")
        return await fetchWrapper(url, options)
    }

    async function post(url: string = "", body: any = {}, options: any = {}): Promise<Result> {
        options.method = "POST"
        options.body = JSON.stringify(body)
        addHeader(options, "Content-Type", "application/json")
        return await fetchWrapper(url, options)
    }

    async function put(url: string = "", body: any = {}, options: any = {}): Promise<Result> {
        options.method = "PUT"
        options.body = JSON.stringify(body)
        addHeader(options, "Content-Type", "application/json")
        return await fetchWrapper(url, options)
    }

    async function del(url: string = "", options: any = {}): Promise<Result> {
        options.method = "DELETE"
        addHeader(options, "Content-Type", "application/json")
        return await fetchWrapper(url, options)
    }

    async function patch(url: string = "", body: any = {}, options: any = {}): Promise<Result> {
        options.method = "PATCH"
        options.body = JSON.stringify(body)
        addHeader(options, "Content-Type", "application/json")
        return await fetchWrapper(url, options)
    }

    // Multipart variants for file uploads: the browser sets the Content-Type
    // (with boundary) itself, so no header is added here.
    async function postForm(url: string, body: FormData, options: any = {}): Promise<Result> {
        options.method = "POST"
        options.body = body
        return await fetchWrapper(url, options)
    }

    async function putForm(url: string, body: FormData, options: any = {}): Promise<Result> {
        options.method = "PUT"
        options.body = body
        return await fetchWrapper(url, options)
    }

    return { get, post, put, del, patch, postForm, putForm, createUrlSearchParams }
}

function downloadBlob(blob: Blob, filename: string): void {
    const url = globalThis.URL.createObjectURL(blob)
    const link = document.createElement("a")
    link.href = url
    link.download = filename
    document.body.append(link)
    link.click()
    queueMicrotask(() => {
        link.remove()
        globalThis.URL.revokeObjectURL(url)
    })
}

export { useFetch, postForBlob, downloadBlob, HTTP_STATUS }
export type { Result, Pagination }
