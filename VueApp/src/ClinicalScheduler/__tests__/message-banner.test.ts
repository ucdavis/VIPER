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
