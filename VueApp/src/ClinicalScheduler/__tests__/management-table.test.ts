import { mount } from "@vue/test-utils"
import { Quasar, Screen } from "quasar"
import ManagementTable from "../components/ManagementTable.vue"

const Page = {
    components: { ManagementTable },
    data: () => ({
        rows: [{ id: 1, name: "Surgery", active: true, virtual: false }],
        columns: [
            { name: "name", label: "Service", field: "name" },
            { name: "active", label: "Active", field: "active" },
            { name: "virtual", label: "Virtual", field: "virtual" },
        ],
    }),
    template: `<ManagementTable :rows="rows" :columns="columns" row-key="id">
        <template #cell-name="{ value }">Edit {{ value }}</template>
    </ManagementTable>`,
}
const mountTable = () => mount(Page, { global: { plugins: [Quasar] } })

describe("management table", () => {
    afterEach(() => {
        Screen.lt.md = false
    })

    it("shows a check mark for true and nothing for false", () => {
        const cells = mountTable().findAll("tbody td")

        expect(cells[0]!.text()).toBe("Edit Surgery")
        expect(cells[1]!.find("[aria-label='Yes']").exists()).toBeTruthy()
        expect(cells[2]!.text()).toBe("")
    })

    it("shows each row as a card on small screens, leaving out blank values", () => {
        Screen.lt.md = true
        const wrapper = mountTable()

        expect(wrapper.find("table").exists()).toBeFalsy()
        expect(wrapper.find(".q-card").text()).toContain("Edit Surgery")
        expect(wrapper.findAll(".list-card-field").map((f) => f.text())).toStrictEqual(["ActiveYes"])
    })
})
