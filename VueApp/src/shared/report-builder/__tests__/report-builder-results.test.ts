import { mount } from "@vue/test-utils"
import { Quasar } from "quasar"
import ReportBuilderResults from "../ReportBuilderResults.vue"
import ReportBuilderTable from "../ReportBuilderTable.vue"
import type { ReportRunResult } from "../report-builder-types"
import { resultOf } from "./report-builder-fixtures"

function mountResults(result: ReportRunResult = resultOf([{ Name: "Ada" }]), overrides: Record<string, unknown> = {}) {
    return mount(ReportBuilderResults, {
        props: {
            result,
            pagination: { page: 1, rowsPerPage: 25, sortBy: null, descending: false, rowsNumber: 1 },
            paginate: true,
            canSort: true,
            title: "Faculty roster",
            running: false,
            ...overrides,
        },
        global: { plugins: [[Quasar, {}]] },
    })
}

describe("report results", () => {
    it("passes the table's page requests on", () => {
        expect.hasAssertions()
        const wrapper = mountResults()
        const request = { page: 2, rowsPerPage: 25, sortBy: null, descending: false }

        wrapper.findComponent(ReportBuilderTable).vm.$emit("request", request)

        expect(wrapper.emitted("request")).toStrictEqual([[request]])
    })

    it("says when the row cap cut the result short", () => {
        expect.hasAssertions()

        expect(mountResults(resultOf([{ Name: "Ada" }], { truncated: true })).text()).toContain(
            "Only the first 50,000 rows are shown.",
        )
    })

    it("says no rows were found when no filter narrowed the run", () => {
        expect.hasAssertions()
        const wrapper = mountResults(resultOf([]))

        expect(wrapper.text()).toContain("No rows found.")
        expect(wrapper.text()).not.toContain("No rows match these filters.")
        expect(wrapper.findComponent(ReportBuilderTable).exists()).toBeFalsy()
    })

    it("says no rows match the filters when a search or parameter narrowed the run", () => {
        expect.hasAssertions()
        const wrapper = mountResults(resultOf([]), { hasActiveFilter: true })

        expect(wrapper.text()).toContain("No rows match these filters.")
        expect(wrapper.findComponent(ReportBuilderTable).exists()).toBeFalsy()
    })

    it("puts the top-right slot's content beside the empty message, not just the table", () => {
        expect.hasAssertions()
        const wrapper = mount(ReportBuilderResults, {
            props: {
                result: resultOf([]),
                pagination: { page: 1, rowsPerPage: 25, sortBy: null, descending: false, rowsNumber: 0 },
                paginate: true,
                canSort: true,
                title: "Faculty roster",
                running: false,
            },
            slots: { "top-right": "<button>Export</button>" },
            global: { plugins: [[Quasar, {}]] },
        })

        expect(wrapper.find("button").text()).toBe("Export")
    })

    it("keeps the table while a new page loads", () => {
        expect.hasAssertions()

        expect(mountResults(resultOf([]), { running: true }).findComponent(ReportBuilderTable).exists()).toBeTruthy()
    })

    it("keeps the table and its pager for an empty later page, instead of stranding the user there", () => {
        expect.hasAssertions()
        const wrapper = mountResults(resultOf([]), {
            pagination: { page: 2, rowsPerPage: 25, sortBy: null, descending: false, rowsNumber: 25 },
        })

        expect(wrapper.text()).not.toContain("No rows match these filters.")
        expect(wrapper.findComponent(ReportBuilderTable).exists()).toBeTruthy()
    })

    it("forwards the top-right slot into the table itself when there are rows", () => {
        expect.hasAssertions()
        const wrapper = mount(ReportBuilderResults, {
            props: {
                result: resultOf([{ Name: "Ada" }]),
                pagination: { page: 1, rowsPerPage: 25, sortBy: null, descending: false, rowsNumber: 1 },
                paginate: true,
                canSort: true,
                title: "Faculty roster",
                running: false,
            },
            slots: { "top-right": "<button>Export</button>" },
            global: { plugins: [[Quasar, {}]] },
        })

        expect(wrapper.find("button").text()).toBe("Export")
        expect(wrapper.findComponent(ReportBuilderTable).exists()).toBeTruthy()
    })

    it("passes canSort on to the table", () => {
        expect.hasAssertions()

        const wrapper = mountResults(undefined, { canSort: false })

        expect(wrapper.findComponent(ReportBuilderTable).props("canSort")).toBeFalsy()
    })
})
