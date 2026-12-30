import { flushPromises, mount } from "@vue/test-utils"
import { Quasar } from "quasar"
import { showStatusNotification } from "@/composables/status-notification"
import TemplateBodyField from "../components/TemplateBodyField.vue"
import { MERGE_FIELDS } from "../utils/template-body"

vi.mock("@/composables/status-notification")

const { token } = MERGE_FIELDS[0]!

async function copyFirstField() {
    const wrapper = mount(TemplateBodyField, {
        props: { modelValue: "", html: false, error: null },
        global: { plugins: [Quasar] },
    })
    await wrapper.find("button").trigger("click")
    await flushPromises()
    await wrapper.findComponent({ name: "QItem" }).trigger("click")
    await flushPromises()
    return wrapper
}

describe("copying a merge field", () => {
    it("says when it was copied", async () => {
        const write = vi.spyOn(navigator.clipboard, "writeText").mockResolvedValue()

        await copyFirstField()

        expect(write).toHaveBeenCalledWith(token)
        expect(showStatusNotification).toHaveBeenCalledWith(`Copied ${token}.`)
    })

    it("gives the text to type when the browser refuses", async () => {
        vi.spyOn(navigator.clipboard, "writeText").mockRejectedValue(new Error("denied"))

        const wrapper = await copyFirstField()

        expect(wrapper.find("[role='alert']").text()).toContain(`Type ${token} instead.`)
        expect(showStatusNotification).not.toHaveBeenCalled()
    })
})
