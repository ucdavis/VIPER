import { nextTick, watch } from "vue"
import type { WatchSource } from "vue"

/**
 * Inert and disabled controls lose focus while a request runs. Puts focus back on the element
 * that had it once `busy` ends, if that element is still on the page and nothing else took focus.
 */
export function useKeepFocus(busy: WatchSource<boolean>) {
    let focused: HTMLElement | null = null
    // Runs before the DOM update, so the element still has focus when busy starts
    watch(busy, async (isBusy) => {
        if (isBusy) {
            focused = document.activeElement instanceof HTMLElement ? document.activeElement : null
            return
        }
        const target = focused
        focused = null
        await nextTick()
        if (target?.isConnected && document.activeElement === document.body) {
            target.focus()
        }
    })
}
