import { enableAutoUnmount, mount } from "@vue/test-utils"
import { defineComponent, h, ref } from "vue"
import { createMemoryHistory, createRouter, RouterView } from "vue-router"
import { useConfirmDiscard } from "../composables/use-confirm-discard"
import { carryYearContext } from "../composables/use-year-context"

const mockConfirmAction = vi.fn<(...args: unknown[]) => Promise<boolean>>()
vi.mock("@/composables/use-confirm-dialog", () => ({
    useConfirmDialog: () => ({ confirmAction: (...args: unknown[]) => mockConfirmAction(...args) }),
}))

enableAutoUnmount(afterEach)

const hasUnsaved = ref(false)
const dialogUnsaved = ref(false)
const OpenDialog = defineComponent({
    setup() {
        useConfirmDiscard(dialogUnsaved, () => {
            dialogUnsaved.value = false
        })
        return () => null
    },
})
const FormPage = defineComponent({
    setup() {
        useConfirmDiscard(hasUnsaved, () => {
            hasUnsaved.value = false
        })
        return () => h(OpenDialog)
    },
})

async function openForm() {
    const router = createRouter({
        history: createMemoryHistory(),
        routes: [
            { path: "/form", component: FormPage },
            { path: "/other", component: { render: () => null } },
        ],
    })
    // As in the app's router
    router.beforeEach((to, from) => carryYearContext(to, from) ?? true)
    await router.push("/form?year=2027")
    mount(RouterView, { global: { plugins: [router] } })
    hasUnsaved.value = true
    return { router }
}

describe("use confirm discard", () => {
    it.each(["/other", "/form?year=2026"])("stays when the user keeps editing instead of going to %s", async (to) => {
        mockConfirmAction.mockResolvedValue(false)
        const { router } = await openForm()

        await router.push(to)

        expect(router.currentRoute.value.fullPath).toBe("/form?year=2027")
        expect(hasUnsaved.value).toBeTruthy()
    })

    it("asks once, though the year context redirects the navigation", async () => {
        mockConfirmAction.mockResolvedValue(true)
        const { router } = await openForm()

        await router.push("/other")

        expect(router.currentRoute.value.fullPath).toBe("/other?year=2027")
        expect(mockConfirmAction).toHaveBeenCalledOnce()
    })

    it.each([false, true])(
        "asks once for a page and its open dialog, and keeps or drops both (%s)",
        async (confirmed) => {
            mockConfirmAction.mockResolvedValue(confirmed)
            const { router } = await openForm()
            dialogUnsaved.value = true

            await router.push("/other")

            expect(mockConfirmAction).toHaveBeenCalledOnce()
            expect([hasUnsaved.value, dialogUnsaved.value]).toStrictEqual([!confirmed, !confirmed])
            dialogUnsaved.value = false
        },
    )

    it("shares one prompt with a navigation started while it is open", async () => {
        let answer!: (confirmed: boolean) => void
        mockConfirmAction.mockReturnValue(
            new Promise((resolve) => {
                answer = resolve
            }),
        )
        const { router } = await openForm()

        const navigations = [router.push("/other"), router.push("/form?year=2026")]
        await vi.waitFor(() => expect(mockConfirmAction).toHaveBeenCalledWith(expect.anything()))
        answer(false)
        await Promise.all(navigations)

        expect(mockConfirmAction).toHaveBeenCalledOnce()
        expect(router.currentRoute.value.fullPath).toBe("/form?year=2027")
        expect(hasUnsaved.value).toBeTruthy()
    })

    it("does not ask when there is nothing to lose", async () => {
        const { router } = await openForm()
        hasUnsaved.value = false

        await router.push("/other")

        expect(mockConfirmAction).not.toHaveBeenCalled()
    })

    it("warns before the tab closes only while there are unsaved edits", async () => {
        await openForm()
        const close = () => {
            const event = new Event("beforeunload", { cancelable: true })
            globalThis.dispatchEvent(event)
            return event.defaultPrevented
        }

        expect(close()).toBeTruthy()
        hasUnsaved.value = false
        expect(close()).toBeFalsy()
    })
})
