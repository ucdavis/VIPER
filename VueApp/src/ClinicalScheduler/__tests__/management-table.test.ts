import { flushPromises, mount } from "@vue/test-utils"
import { Quasar, Screen } from "quasar"
import { ref } from "vue"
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
        vi.unstubAllGlobals()
    })

    it("draws a long list in batches, sorting all of it", async () => {
        const observed: IntersectionObserverCallback[] = []
        vi.stubGlobal(
            "IntersectionObserver",
            class {
                observe = vi.fn<() => void>()
                disconnect = vi.fn<() => void>()
                constructor(callback: IntersectionObserverCallback) {
                    observed.push(callback)
                }
            },
        )
        const rows = Array.from({ length: 150 }, (_, i) => ({ id: i, name: 150 - i }))
        const columns = [{ name: "name", label: "Name", field: "name", sortable: true }]
        const wrapper = mount(ManagementTable, { props: { rows, columns }, global: { plugins: [Quasar] } })
        await flushPromises()
        expect(wrapper.findAll("tbody tr")).toHaveLength(100)

        await wrapper.find("th").trigger("click")
        expect(wrapper.find("tbody td").text()).toBe("1")

        observed.at(-1)!([{ isIntersecting: true } as IntersectionObserverEntry], {} as IntersectionObserver)
        await flushPromises()
        expect(wrapper.findAll("tbody tr")).toHaveLength(150)

        await wrapper.setProps({ rows: rows.slice(0, 10) })
        await wrapper.setProps({ rows })
        expect(wrapper.findAll("tbody tr")).toHaveLength(100)
    })

    it("leaves a page's own paging alone when its list gets shorter", async () => {
        const rows = ref(Array.from({ length: 150 }, (_, i) => ({ id: i, name: i })))
        const pagination = ref({ page: 1, rowsPerPage: 25 })
        const AuditPage = {
            components: { ManagementTable },
            setup: () => ({ rows, pagination, columns: [{ name: "name", label: "Name", field: "name" }] }),
            template: `<ManagementTable v-model:pagination="pagination" :rows="rows" :columns="columns" row-key="id" />`,
        }
        const wrapper = mount(AuditPage, { global: { plugins: [Quasar] } })
        await flushPromises()

        rows.value = rows.value.slice(0, 50)
        await flushPromises()

        expect(pagination.value.rowsPerPage).toBe(25)
        expect(wrapper.findAll("tbody tr")).toHaveLength(25)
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
