import { effectScope, nextTick, ref } from "vue"
import { useKeepFocus } from "../composables/use-keep-focus"

function setup() {
    const busy = ref(false)
    const scope = effectScope()
    scope.run(() => useKeepFocus(busy))
    const button = document.createElement("button")
    document.body.append(button)
    button.focus()
    return { busy, button, scope }
}

describe("keeping focus through a request", () => {
    it("puts focus back on the element that lost it while busy", async () => {
        expect.hasAssertions()
        const { busy, button, scope } = setup()
        busy.value = true
        await nextTick()
        button.blur()

        busy.value = false
        await nextTick()
        await nextTick()

        expect(document.activeElement).toBe(button)
        button.remove()
        scope.stop()
    })

    it("leaves focus alone when the element is gone", async () => {
        expect.hasAssertions()
        const { busy, button, scope } = setup()
        busy.value = true
        await nextTick()
        button.remove()

        busy.value = false
        await nextTick()
        await nextTick()

        expect(document.activeElement).toBe(document.body)
        scope.stop()
    })
})
