const STATUS_NOTIFICATION_DISPLAY_MS = 3000
const STATUS_NOTIFICATION_FADE_MS = 350

let activeEl: HTMLElement | null = null
let hideTimeoutId: ReturnType<typeof setTimeout> | null = null
let removeTimeoutId: ReturnType<typeof setTimeout> | null = null

/**
 * Transient success toast per DESIGN.md's "Banner or toast?" rule: a persistent page state uses
 * StatusBanner, a one-off confirmation like a save uses this. Mirrors the Razor pages' plain-DOM
 * `showStatusNotification()` (web/wwwroot/js/qtable.js) so the toast looks the same everywhere;
 * styled by `.viper-status-notification` in src/styles/base.css, kept in sync with
 * web/wwwroot/css/site.css.
 *
 * Reuses one notification element rather than stacking a new one per call, so a second call
 * before the first has faded replaces its message and restarts its timers instead of leaving
 * both on screen at once.
 */
function showStatusNotification(message: string): void {
    if (hideTimeoutId !== null) {
        clearTimeout(hideTimeoutId)
    }
    if (removeTimeoutId !== null) {
        clearTimeout(removeTimeoutId)
    }

    const isNew = activeEl === null
    const el = activeEl ?? document.createElement("div")
    if (isNew) {
        el.setAttribute("role", "status")
        el.setAttribute("aria-live", "polite")
        el.className = "viper-status-notification"
        document.body.append(el)
        activeEl = el
    }

    // Set the text in a later microtask, after the live region already exists in the DOM -
    // assistive tech can miss content that was already present when the region was inserted.
    queueMicrotask(() => {
        el.textContent = message
        // Trigger reflow so the CSS transition activates
        void el.offsetHeight
        el.classList.add("viper-status-notification--visible")
        hideTimeoutId = setTimeout(() => {
            el.classList.remove("viper-status-notification--visible")
            removeTimeoutId = setTimeout(() => {
                el.remove()
                if (activeEl === el) {
                    activeEl = null
                }
            }, STATUS_NOTIFICATION_FADE_MS)
        }, STATUS_NOTIFICATION_DISPLAY_MS)
    })
}

export { showStatusNotification }
