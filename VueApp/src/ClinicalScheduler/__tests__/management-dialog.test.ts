import { flushPromises } from "@vue/test-utils"
import ManagementDialog from "../components/ManagementDialog.vue"
import { createTestWrapper, setupTest } from "./test-utils"

const mockDialog = vi.hoisted(() => vi.fn<(options: unknown) => unknown>())
vi.mock("quasar", async (importOriginal) => {
    const actual = await importOriginal<Record<string, unknown>>()
    return { ...actual, useQuasar: () => ({ dialog: mockDialog }) }
})

// $q.dialog() returns a chainable object; this one answers "Keep Editing"
const keepEditing = {
    onOk: () => keepEditing,
    onCancel: (callback: () => void) => {
        callback()
        return keepEditing
    },
    onDismiss: () => keepEditing,
}

async function open(saving = false) {
    const { router } = setupTest()
    const wrapper = createTestWrapper({
        component: ManagementDialog,
        props: { modelValue: true, title: "Edit", form: { name: "A" }, isEdit: true, saving, error: null },
        router,
    })
    await flushPromises()
    return wrapper
}

async function cancel(wrapper: Awaited<ReturnType<typeof open>>) {
    const button = wrapper.findAllComponents({ name: "QBtn" }).find((b) => b.props("label") === "Cancel")
    await button!.trigger("click")
    await flushPromises()
}

describe("management dialog", () => {
    beforeEach(() => {
        mockDialog.mockReturnValue(keepEditing)
    })

    it("closes without asking when nothing changed", async () => {
        const wrapper = await open()

        await cancel(wrapper)

        expect(mockDialog).not.toHaveBeenCalled()
        expect(wrapper.emitted("update:modelValue")).toStrictEqual([[false]])
    })

    it("stays open when the user keeps editing unsaved changes", async () => {
        const wrapper = await open()
        await wrapper.setProps({ form: { name: "B" } })

        await cancel(wrapper)

        expect(mockDialog).toHaveBeenCalledOnce()
        expect(wrapper.emitted("update:modelValue")).toBeUndefined()
    })

    it("cannot be closed while saving", async () => {
        const wrapper = await open(true)

        await cancel(wrapper)

        expect(wrapper.emitted("update:modelValue")).toBeUndefined()
    })

    it("blocks the keyboard from its fields only while saving", async () => {
        const wrapper = await open(true)
        const inert = () =>
            wrapper.findComponent({ name: "QForm" }).element.querySelector(".dialog-fields")!.getAttribute("inert")
        expect(inert()).toBe("")

        await wrapper.setProps({ saving: false })

        expect(inert()).toBeNull()
    })

    it("moves focus to the fallback when the button that opened it is gone", async () => {
        const fallback = document.createElement("button")
        document.body.append(fallback)
        const wrapper = await open()
        await wrapper.setProps({ returnFocus: { $el: fallback } })
        if (document.activeElement instanceof HTMLElement) document.activeElement.blur()

        wrapper.findComponent({ name: "QDialog" }).vm.$emit("hide")

        expect(document.activeElement).toBe(fallback)
        fallback.remove()
    })
})
