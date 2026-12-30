import type { Ref } from "vue"
import { onBeforeRouteLeave, onBeforeRouteUpdate } from "vue-router"
import { tryOnScopeDispose, useEventListener } from "@vueuse/core"
import { useConfirmDialog } from "@/composables/use-confirm-dialog"

interface GuardedForm {
    hasUnsaved: Ref<boolean>
    discard: () => void
}

// Every mounted form, so one answer covers a page and the dialog open on it
const guardedForms = new Set<GuardedForm>()
// The open prompt, shared by a navigation that starts before it is answered, such as a second Back
let openPrompt: Promise<boolean> | null = null

/**
 * Asks before unsaved edits are lost to another page, to another choice in the URL such as the
 * grad year, or to closing the tab.
 *
 * @param hasUnsaved Whether there are edits to lose; false while a save runs.
 * @param discard Must leave hasUnsaved false: the year context redirect runs the guard a second time.
 */
export function useConfirmDiscard(hasUnsaved: Ref<boolean>, discard: () => void): void {
    const { confirmAction } = useConfirmDialog()
    const form = { hasUnsaved, discard }
    guardedForms.add(form)
    tryOnScopeDispose(() => guardedForms.delete(form))

    async function canLeave() {
        const unsaved = [...guardedForms].filter((f) => f.hasUnsaved.value)
        if (unsaved.length === 0) {
            return true
        }
        openPrompt ??= confirmAction({
            title: "Unsaved Changes",
            message: "You have unsaved changes. Continue without saving them?",
            okLabel: "Discard Changes",
            okColor: "negative",
            cancelLabel: "Keep Editing",
        }).finally(() => {
            openPrompt = null
        })
        const confirmed = await openPrompt
        if (confirmed) {
            for (const f of unsaved) {
                f.discard()
            }
        }
        return confirmed
    }

    onBeforeRouteLeave(canLeave)
    onBeforeRouteUpdate(canLeave)
    useEventListener(window, "beforeunload", (event: BeforeUnloadEvent) => {
        if (hasUnsaved.value) {
            event.preventDefault()
        }
    })
}
