import { mount } from "@vue/test-utils"
import { Quasar } from "quasar"
import MessageBanner from "../components/MessageBanner.vue"
import DeleteButton from "../components/DeleteButton.vue"

const global = { plugins: [Quasar] }

describe("shared management messages", () => {
    it("shows one line per message, and nothing without any", async () => {
        const wrapper = mount(MessageBanner, { props: { type: "warning", messages: ["First", "Second"] }, global })
        const lines = wrapper.findAll("div").filter((div) => div.element.children.length === 0 && div.text() !== "")
        expect(lines.map((line) => line.text())).toStrictEqual(["First", "Second"])

        await wrapper.setProps({ messages: null })

        expect(wrapper.text()).toBe("")
    })

    it("scrolls a new error into view, but not a warning", async () => {
        const scroll = vi.spyOn(Element.prototype, "scrollIntoView").mockReturnValue()
        const wrapper = mount(MessageBanner, { props: { type: "warning", messages: null }, global })
        await wrapper.setProps({ messages: "Check this." })
        expect(scroll).not.toHaveBeenCalled()

        await wrapper.setProps({ type: "error", messages: "Not saved." })

        expect(scroll).toHaveBeenCalledOnce()
    })

    it("explains a blocked delete to screen readers", async () => {
        const props = { blocked: true, reason: "Still in use.", saving: false }
        const wrapper = mount(DeleteButton, { props, global })
        const button = () => wrapper.find("button")
        expect(wrapper.find(`[id='${button().attributes("aria-describedby")}']`).text()).toBe("Still in use.")
        await button().trigger("click")
        expect(wrapper.emitted("delete")).toBeUndefined()

        await wrapper.setProps({ blocked: false })
        await button().trigger("click")

        expect(wrapper.emitted("delete")).toHaveLength(1)
        expect(button().attributes("aria-describedby")).toBeUndefined()
    })
})
