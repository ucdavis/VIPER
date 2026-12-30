import type { Router } from "vue-router"

const RELOADED_KEY = "viper.staleChunkReloaded"

/**
 * A deploy replaces the hashed chunk files, so a shell left open from the previous build fails to
 * load its next lazy route. Reloading the page picks up the new build.
 */
export function reloadOnStaleChunk(
    router: Pick<Router, "isReady">,
    reload: () => void = () => globalThis.location.reload(),
): void {
    let reloadRequested = false

    // A page that starts cleanly is on the current build, so its next failure is a new deploy.
    // Not once this page has asked for a reload: the marker has to reach the page that follows.
    const clearMarkerOnceStarted = async (): Promise<void> => {
        try {
            await router.isReady()
            if (!reloadRequested) {
                sessionStorage.removeItem(RELOADED_KEY)
            }
        } catch {
            // Startup failed: keep the marker so the handler does not reload again.
        }
    }
    void clearMarkerOnceStarted()

    globalThis.addEventListener("vite:preloadError", (event) => {
        // Already reloaded and the page still did not start: the chunk is really missing, so let
        // the error surface instead of looping.
        if (sessionStorage.getItem(RELOADED_KEY) !== null) {
            return
        }

        sessionStorage.setItem(RELOADED_KEY, "1")
        reloadRequested = true
        event.preventDefault()
        reload()
    })
}
