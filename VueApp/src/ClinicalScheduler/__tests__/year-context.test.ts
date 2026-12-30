import { defineComponent, nextTick } from "vue"
import { mount, flushPromises } from "@vue/test-utils"
import { createRouter, createMemoryHistory } from "vue-router"
import { carryYearContext, useYearContext } from "../composables/use-year-context"
import { PageDataService } from "../services/page-data-service"
import ManagementPlaceholder from "../pages/ManagementPlaceholder.vue"
import { createTestWrapper } from "./test-utils"

vi.mock("../services/page-data-service")

function createTestRouter() {
    return createRouter({
        history: createMemoryHistory(),
        routes: [
            { path: "/a", component: { template: "<div />" } },
            { path: "/b", component: { template: "<div />" } },
        ],
    })
}

async function mountAt(path: string) {
    const router = createTestRouter()
    await router.push(path)
    const Probe = defineComponent({
        setup() {
            return { context: useYearContext() }
        },
        render: () => null,
    })
    const wrapper = mount(Probe, { global: { plugins: [router] } })
    await flushPromises()
    return { context: wrapper.vm.context, router }
}

describe("year context", () => {
    describe("carrying the year across navigation", () => {
        const router = createTestRouter()
        const resolve = (path: string) => router.resolve(path)

        it("carries year and selectionYear onto a target without them", () => {
            expect(carryYearContext(resolve("/b?x=1"), resolve("/a?year=2025&selectionYear=2027"))).toStrictEqual({
                path: "/b",
                hash: "",
                query: { x: "1", year: "2025", selectionYear: "2027" },
            })
        })

        it("leaves a target that sets its own year alone", () => {
            expect(carryYearContext(resolve("/b?year=2026"), resolve("/a?year=2025"))).toBeUndefined()
        })

        it("does nothing when the source has no year context", () => {
            expect(carryYearContext(resolve("/b"), resolve("/a"))).toBeUndefined()
        })
    })

    describe("reading and writing the year", () => {
        beforeEach(() => {
            vi.mocked(PageDataService.getPageData).mockResolvedValue({
                currentGradYear: 2026,
                currentSelectionYear: 2027,
                availableGradYears: [2026, 2025],
            })
        })

        it("defaults to the Status default years when the URL has none", async () => {
            const { context } = await mountAt("/a")

            expect(context.gradYear.value).toBe(2026)
            expect(context.selectionYear.value).toBe(2027)
            expect([...context.availableGradYears.value]).toStrictEqual([2026, 2025])
        })

        it("uses the years in the URL over the defaults", async () => {
            const { context } = await mountAt("/a?year=2024&selectionYear=2025")

            expect(context.gradYear.value).toBe(2024)
            expect(context.selectionYear.value).toBe(2025)
        })

        it("ignores a malformed year in the URL", async () => {
            const { context } = await mountAt("/a?year=abc")

            expect(context.gradYear.value).toBe(2026)
        })

        it("writes a new grad year to the URL, keeping other query values", async () => {
            const { context, router } = await mountAt("/a?selectionYear=2027&tab=x")

            await context.setGradYear(2025)
            await nextTick()

            expect(router.currentRoute.value.query).toStrictEqual({ selectionYear: "2027", tab: "x", year: "2025" })
            expect(context.gradYear.value).toBe(2025)
        })
    })

    it("does not show loading forever when the years fail to load", async () => {
        vi.mocked(PageDataService.getPageData).mockRejectedValue(new Error("down"))
        const router = createTestRouter()
        await router.push("/a")

        const wrapper = createTestWrapper({ component: ManagementPlaceholder, router })
        expect(wrapper.text()).toContain("loading...")
        await flushPromises()

        expect(wrapper.text()).toContain("not available")
    })
})
