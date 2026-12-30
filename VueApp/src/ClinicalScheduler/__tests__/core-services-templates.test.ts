import { flushPromises } from "@vue/test-utils"
import { ManagementService } from "../services/management-service"
import CoreServicesPage from "../pages/CoreServicesPage.vue"
import TemplatesPage from "../pages/TemplatesPage.vue"
import type { CoreService, EmailTemplate } from "../types/management-types"
import { createTestWrapper, setupTest } from "./test-utils"

vi.mock("../services/management-service")
const mockConfirmAction = vi.fn<(...args: unknown[]) => Promise<boolean>>()
vi.mock("@/composables/use-confirm-dialog", () => ({
    useConfirmDialog: () => ({ confirmAction: (...args: unknown[]) => mockConfirmAction(...args) }),
}))
// QEditor needs the execCommand family that happy-dom lacks; a v-model stand-in keeps the body bound
vi.mock("@/components/RichTextEditor.vue", () => ({
    default: {
        name: "RichTextEditor",
        props: ["modelValue", "errorId"],
        emits: ["update:modelValue"],
        template: "<div />",
    },
}))

const ok = <T>(result: T) => ({ result, success: true, errors: [] })
const core: CoreService = {
    coreId: 5,
    coreName: "Core Surgery",
    emphasisId: 1,
    numWeeks: 2,
    minWeeks: 1,
    maxWeeks: 3,
    coreOrder: 1,
    inUse: false,
    services: [{ serviceId: 1, serviceName: "Surgery" }],
}
const template = (templateId: number, label: string, isDefault: boolean): EmailTemplate => ({
    templateId,
    label,
    text: "Hi %student%",
    fromEmail: "a@b.edu",
    fromName: "A",
    isDefault,
    externshipLetter: false,
    html: false,
    modified: "2026-12-01T00:00:00",
    modifiedBy: "mgr1",
})

describe("core services page", () => {
    it("loads the core services of the emphasis in the URL", async () => {
        vi.mocked(ManagementService.getEmphases).mockResolvedValue(
            ok([{ clinicalEmphasisId: 1, name: "Small Animal" }]),
        )
        vi.mocked(ManagementService.getServices).mockResolvedValue(ok([]))
        vi.mocked(ManagementService.getCoreServices).mockResolvedValue(ok([core]))
        const { router } = setupTest()
        await router.replace({ query: { emphasis: "1" } })

        const wrapper = createTestWrapper({ component: CoreServicesPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("1-3 (default 2)"))
        expect(ManagementService.getCoreServices).toHaveBeenCalledWith(1)
    })

    it("names each service chip's remove button after its service", async () => {
        vi.mocked(ManagementService.getEmphases).mockResolvedValue(
            ok([{ clinicalEmphasisId: 1, name: "Small Animal" }]),
        )
        vi.mocked(ManagementService.getServices).mockResolvedValue(
            ok([{ serviceId: 1, serviceName: "Surgery", active: true }] as never),
        )
        vi.mocked(ManagementService.getCoreServices).mockResolvedValue(ok([core]))
        const { router } = setupTest()
        await router.replace({ query: { emphasis: "1" } })
        const wrapper = createTestWrapper({ component: CoreServicesPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Core Surgery"))

        await wrapper
            .findAll("button")
            .find((b) => b.text().includes("Core Surgery"))!
            .trigger("click")

        await vi.waitFor(() => expect(document.body.querySelector("[aria-label='Remove Surgery']")).not.toBeNull())
    })

    it("shows in the dialog that the services could not be loaded", async () => {
        vi.mocked(ManagementService.getEmphases).mockResolvedValue(
            ok([{ clinicalEmphasisId: 1, name: "Small Animal" }]),
        )
        vi.mocked(ManagementService.getServices).mockResolvedValue({ result: [], success: false, errors: ["Boom"] })
        vi.mocked(ManagementService.getCoreServices).mockResolvedValue(ok([core]))
        const { router } = setupTest()
        await router.replace({ query: { emphasis: "1" } })
        const wrapper = createTestWrapper({ component: CoreServicesPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Boom"))

        await wrapper
            .findAll("button")
            .find((b) => b.text().includes("Add core service"))!
            .trigger("click")

        await vi.waitFor(() => expect(wrapper.findComponent({ name: "ManagementDialog" }).props("error")).toBe("Boom"))
    })

    it("does not say the emphasis has no core services when they fail to load", async () => {
        vi.mocked(ManagementService.getEmphases).mockResolvedValue(ok([]))
        vi.mocked(ManagementService.getServices).mockResolvedValue(ok([]))
        vi.mocked(ManagementService.getCoreServices).mockResolvedValue({
            result: [],
            success: false,
            errors: ["Offline"],
        })
        const { router } = setupTest()
        await router.replace({ query: { emphasis: "1" } })

        const wrapper = createTestWrapper({ component: CoreServicesPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("The core services could not be loaded."))
        expect(wrapper.text()).not.toContain("This emphasis has no core services.")
    })

    it("keeps a save failure when the core services load finishes after it", async () => {
        let finish!: (response: Awaited<ReturnType<typeof ManagementService.getCoreServices>>) => void
        vi.mocked(ManagementService.getEmphases).mockResolvedValue(
            ok([{ clinicalEmphasisId: 1, name: "Small Animal" }]),
        )
        vi.mocked(ManagementService.getServices).mockResolvedValue(ok([]))
        vi.mocked(ManagementService.getCoreServices).mockReturnValue(
            new Promise((resolve) => {
                finish = resolve
            }),
        )
        vi.mocked(ManagementService.saveCoreService).mockResolvedValue({
            result: core,
            success: false,
            errors: ["Nope"],
        })
        const { router } = setupTest()
        await router.replace({ query: { emphasis: "1" } })
        const wrapper = createTestWrapper({ component: CoreServicesPage, router })
        await vi.waitFor(() => expect(ManagementService.getCoreServices).toHaveBeenCalledWith(1))
        await wrapper
            .findAll("button")
            .find((b) => b.text().includes("Add core service"))!
            .trigger("click")
        const dialog = wrapper.findComponent({ name: "ManagementDialog" })
        dialog.vm.$emit("submit")
        await vi.waitFor(() => expect(dialog.props("error")).toBe("Nope"))

        finish(ok([core]))

        await vi.waitFor(() => expect(wrapper.text()).toContain("Core Surgery"))
        expect(dialog.props("error")).toBe("Nope")
    })

    it("keeps the saved rows while the list reloads, so the edited row can take focus back", async () => {
        vi.mocked(ManagementService.getEmphases).mockResolvedValue(
            ok([{ clinicalEmphasisId: 1, name: "Small Animal" }]),
        )
        vi.mocked(ManagementService.getServices).mockResolvedValue(ok([]))
        vi.mocked(ManagementService.getCoreServices).mockResolvedValueOnce(ok([core]))
        vi.mocked(ManagementService.getCoreServices).mockReturnValueOnce(new Promise(() => undefined))
        vi.mocked(ManagementService.saveCoreService).mockResolvedValue(ok({ ...core, coreName: "Core Surgery II" }))
        const { router } = setupTest()
        await router.replace({ query: { emphasis: "1" } })
        const wrapper = createTestWrapper({ component: CoreServicesPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Core Surgery"))

        await wrapper.find("button[aria-label='Edit Core Surgery']").trigger("click")
        wrapper.findComponent({ name: "ManagementDialog" }).vm.$emit("submit")

        await vi.waitFor(() => expect(ManagementService.getCoreServices).toHaveBeenCalledTimes(2))
        // Reopening it during the reload must not copy the values from before the save
        expect(wrapper.find("button[aria-label='Edit Core Surgery II']").exists()).toBe(true)
    })
})

describe("email templates page", () => {
    it("opens the template in the URL and blocks deleting the one scheduled emails use", async () => {
        vi.mocked(ManagementService.getTemplates).mockResolvedValue(ok([template(1, "Evaluation", true)]))
        const { router } = setupTest()
        await router.replace({ query: { template: "1" } })

        const wrapper = createTestWrapper({ component: TemplatesPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("Last changed 2026-12-01 by mgr1"))
        const deleteButton = wrapper.findAll("button").find((b) => b.text().includes("Delete"))
        expect(deleteButton?.attributes("disabled")).toBeDefined()
    })

    it("warns when two templates are set for the same scheduled emails", async () => {
        vi.mocked(ManagementService.getTemplates).mockResolvedValue(
            ok([template(1, "Evaluation", true), template(2, "Other", true)]),
        )
        const { router } = setupTest()

        const wrapper = createTestWrapper({ component: TemplatesPage, router })

        await vi.waitFor(() =>
            expect(wrapper.text()).toContain("Evaluation, Other are each set for scheduled evaluation request emails"),
        )
        expect(wrapper.text()).not.toContain("set for scheduled externship welcome letters")
    })

    it("keeps the open template when the list cannot be refreshed after a save", async () => {
        const saved = template(1, "Evaluation", true)
        vi.mocked(ManagementService.getTemplates).mockResolvedValueOnce(ok([saved]))
        vi.mocked(ManagementService.getTemplates).mockResolvedValue({ result: [], success: false, errors: ["Boom"] })
        vi.mocked(ManagementService.saveTemplate).mockResolvedValue(ok(saved))
        const { router } = setupTest()
        await router.replace({ query: { template: "1" } })
        const wrapper = createTestWrapper({ component: TemplatesPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Last changed 2026-12-01 by mgr1"))

        wrapper.findComponent({ name: "QForm" }).vm.$emit("submit")

        await vi.waitFor(() => expect(wrapper.text()).toContain("Boom"))
        expect(wrapper.text()).toContain("Last changed 2026-12-01 by mgr1")
    })

    it("moves the evaluations role in the kept list when the refresh after a save fails", async () => {
        vi.mocked(ManagementService.getTemplates).mockResolvedValueOnce(
            ok([template(1, "Evaluation", true), template(2, "Welcome", false)]),
        )
        vi.mocked(ManagementService.getTemplates).mockResolvedValue({ result: [], success: false, errors: ["Boom"] })
        vi.mocked(ManagementService.saveTemplate).mockResolvedValue(ok(template(2, "Welcome", true)))
        const { router } = setupTest()
        await router.replace({ query: { template: "2" } })
        const wrapper = createTestWrapper({ component: TemplatesPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Last changed 2026-12-01 by mgr1"))

        wrapper.findComponent({ name: "QForm" }).vm.$emit("submit")

        await vi.waitFor(() => expect(wrapper.text()).toContain("Boom"))
        const labels = [...(wrapper.findComponent({ name: "QSelect" }).props("options") as { label: string }[])].map(
            (o) => o.label,
        )
        expect(labels).toStrictEqual(["Create new template", "Evaluation", "Welcome (evaluations)"])
    })

    it("keeps a new template draft started while the list loads", async () => {
        let finish!: (response: Awaited<ReturnType<typeof ManagementService.getTemplates>>) => void
        vi.mocked(ManagementService.getTemplates).mockReturnValue(
            new Promise((resolve) => {
                finish = resolve
            }),
        )
        const { router } = setupTest()
        await router.replace({ query: { template: "1" } })
        const wrapper = createTestWrapper({ component: TemplatesPage, router })
        await router.replace({ query: {} })
        await vi.waitFor(() => expect(wrapper.find("input[aria-label='Label *']").exists()).toBeTruthy())
        await wrapper.find("input[aria-label='Label *']").setValue("Draft")

        finish(ok([template(1, "Evaluation", true)]))

        await vi.waitFor(() => expect(wrapper.findComponent({ name: "QSelect" }).props("options")).toHaveLength(2))
        expect(wrapper.find<HTMLInputElement>("input[aria-label='Label *']").element.value).toBe("Draft")
    })
})

describe("email templates page with overlapping requests", () => {
    it("stays on the template chosen while a save runs", async () => {
        let finish!: (response: Awaited<ReturnType<typeof ManagementService.saveTemplate>>) => void
        vi.mocked(ManagementService.getTemplates).mockResolvedValue(
            ok([template(1, "Evaluation", true), template(2, "Welcome", false)]),
        )
        vi.mocked(ManagementService.saveTemplate).mockReturnValue(
            new Promise((resolve) => {
                finish = resolve
            }),
        )
        const { router } = setupTest()
        await router.replace({ query: { template: "1" } })
        const wrapper = createTestWrapper({ component: TemplatesPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Last changed 2026-12-01 by mgr1"))
        wrapper.findComponent({ name: "QForm" }).vm.$emit("submit")
        // The keyboard cannot edit the form while the save runs
        await vi.waitFor(() => expect(wrapper.find("form").attributes("inert")).toBeDefined())
        await router.replace({ query: { template: "2" } })

        finish(ok(template(1, "Evaluation", true)))

        await vi.waitFor(() => expect(ManagementService.getTemplates).toHaveBeenCalledTimes(2))
        expect(router.currentRoute.value.query.template).toBe("2")
        expect(wrapper.find<HTMLInputElement>("input[aria-label='Label *']").element.value).toBe("Welcome")
    })

    it("shows the saved values in the same template reopened while its save runs", async () => {
        let finish!: (response: Awaited<ReturnType<typeof ManagementService.saveTemplate>>) => void
        vi.mocked(ManagementService.getTemplates).mockResolvedValueOnce(
            ok([template(1, "Evaluation", true), template(2, "Welcome", false)]),
        )
        vi.mocked(ManagementService.getTemplates).mockReturnValue(new Promise(() => undefined))
        vi.mocked(ManagementService.saveTemplate).mockReturnValue(
            new Promise((resolve) => {
                finish = resolve
            }),
        )
        const { router } = setupTest()
        await router.replace({ query: { template: "1" } })
        const wrapper = createTestWrapper({ component: TemplatesPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Last changed 2026-12-01 by mgr1"))
        const label = () => wrapper.find<HTMLInputElement>("input[aria-label='Label *']")
        await label().setValue("Evaluation 2")
        wrapper.findComponent({ name: "QForm" }).vm.$emit("submit")
        await router.replace({ query: { template: "2" } })
        await router.replace({ query: { template: "1" } })
        await flushPromises()
        expect(label().element.value).toBe("Evaluation")

        finish(ok(template(1, "Evaluation 2", true)))

        await vi.waitFor(() => expect(label().element.value).toBe("Evaluation 2"))
        await router.replace({ query: {} })
    })

    it("leaves a deleted template reopened while its delete runs", async () => {
        let finish!: (response: Awaited<ReturnType<typeof ManagementService.deleteTemplate>>) => void
        mockConfirmAction.mockResolvedValue(true)
        vi.mocked(ManagementService.getTemplates).mockResolvedValueOnce(
            ok([template(1, "Evaluation", true), template(2, "Welcome", false)]),
        )
        vi.mocked(ManagementService.getTemplates).mockResolvedValue({ result: [], success: false, errors: ["Boom"] })
        vi.mocked(ManagementService.deleteTemplate).mockReturnValue(
            new Promise((resolve) => {
                finish = resolve
            }),
        )
        const { router } = setupTest()
        await router.replace({ query: { template: "2" } })
        const wrapper = createTestWrapper({ component: TemplatesPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Last changed 2026-12-01 by mgr1"))
        await wrapper
            .findAll("button")
            .find((b) => b.text().includes("Delete"))
            ?.trigger("click")
        await vi.waitFor(() => expect(ManagementService.deleteTemplate).toHaveBeenCalledWith(2))
        await router.replace({ query: { template: "1" } })
        await router.replace({ query: { template: "2" } })

        finish(ok(undefined))

        await vi.waitFor(() => expect(wrapper.text()).toContain("Boom"))
        expect(router.currentRoute.value.query.template).toBeUndefined()
    })

    it("clears the moved role in a form opened while a save runs", async () => {
        let finish!: (response: Awaited<ReturnType<typeof ManagementService.saveTemplate>>) => void
        vi.mocked(ManagementService.getTemplates).mockResolvedValueOnce(
            ok([template(1, "Evaluation", true), template(2, "Welcome", false)]),
        )
        vi.mocked(ManagementService.getTemplates).mockResolvedValue({ result: [], success: false, errors: ["Boom"] })
        vi.mocked(ManagementService.saveTemplate).mockReturnValue(
            new Promise((resolve) => {
                finish = resolve
            }),
        )
        const { router } = setupTest()
        await router.replace({ query: { template: "2" } })
        const wrapper = createTestWrapper({ component: TemplatesPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Last changed 2026-12-01 by mgr1"))
        wrapper.findComponent({ name: "QForm" }).vm.$emit("submit")
        await router.replace({ query: { template: "1" } })

        finish(ok(template(2, "Welcome", true)))

        await vi.waitFor(() => expect(wrapper.text()).toContain("Boom"))
        const evaluationRole = wrapper
            .findAllComponents({ name: "QCheckbox" })
            .find((c) => String(c.props("label")).startsWith("Use for scheduled evaluation"))!
        expect(evaluationRole.props("modelValue")).toBeFalsy()
    })

    it("keeps a save failure when the first list load finishes after it", async () => {
        let finish!: (response: Awaited<ReturnType<typeof ManagementService.getTemplates>>) => void
        vi.mocked(ManagementService.getTemplates).mockReturnValue(
            new Promise((resolve) => {
                finish = resolve
            }),
        )
        vi.mocked(ManagementService.saveTemplate).mockResolvedValue({
            result: template(2, "Draft", false),
            success: false,
            errors: ["Nope"],
        })
        const { router } = setupTest()
        await router.replace({ query: { template: "1" } })
        const wrapper = createTestWrapper({ component: TemplatesPage, router })
        await router.replace({ query: {} })
        await vi.waitFor(() => expect(wrapper.find("input[aria-label='Label *']").exists()).toBeTruthy())
        wrapper.findComponent({ name: "QForm" }).vm.$emit("submit")
        await vi.waitFor(() => expect(wrapper.text()).toContain("Nope"))

        finish(ok([template(1, "Evaluation", true)]))
        await flushPromises()

        expect(wrapper.text()).toContain("Nope")
    })

    it("keeps a saved template when the first list load finishes after the save", async () => {
        let finish!: (response: Awaited<ReturnType<typeof ManagementService.getTemplates>>) => void
        vi.mocked(ManagementService.getTemplates)
            .mockReturnValueOnce(
                new Promise((resolve) => {
                    finish = resolve
                }),
            )
            .mockReturnValue(new Promise(() => undefined))
        vi.mocked(ManagementService.saveTemplate).mockResolvedValue(ok(template(2, "Draft", false)))
        const { router } = setupTest()
        await router.replace({ query: { template: "1" } })
        const wrapper = createTestWrapper({ component: TemplatesPage, router })
        await router.replace({ query: {} })
        await vi.waitFor(() => expect(wrapper.find("input[aria-label='Label *']").exists()).toBeTruthy())
        await wrapper.find("input[aria-label='Label *']").setValue("Draft")
        // In the app the router guard can hold navigation to the saved template while the old list arrives
        let navigate!: () => void
        const removeGuard = router.beforeEach(() => new Promise<void>((resolve) => (navigate = resolve)))
        wrapper.findComponent({ name: "QForm" }).vm.$emit("submit")
        await vi.waitFor(() => expect(navigate).toBeDefined())

        finish(ok([template(1, "Evaluation", true)]))
        await flushPromises()
        navigate()
        removeGuard()
        await vi.waitFor(() => expect(router.currentRoute.value.query.template).toBe("2"))
        await flushPromises()

        expect(wrapper.find<HTMLInputElement>("input[aria-label='Label *']").element.value).toBe("Draft")
        await router.replace({ query: {} })
    })

    it("drops the form of a template deleted elsewhere while a save runs", async () => {
        let finish!: (response: Awaited<ReturnType<typeof ManagementService.saveTemplate>>) => void
        vi.mocked(ManagementService.getTemplates).mockResolvedValueOnce(
            ok([template(1, "Evaluation", true), template(2, "Welcome", false)]),
        )
        vi.mocked(ManagementService.getTemplates).mockResolvedValue(ok([template(1, "Evaluation", true)]))
        vi.mocked(ManagementService.saveTemplate).mockReturnValue(
            new Promise((resolve) => {
                finish = resolve
            }),
        )
        const { router } = setupTest()
        await router.replace({ query: { template: "1" } })
        const wrapper = createTestWrapper({ component: TemplatesPage, router })
        await vi.waitFor(() => expect(wrapper.text()).toContain("Last changed 2026-12-01 by mgr1"))
        wrapper.findComponent({ name: "QForm" }).vm.$emit("submit")
        await router.replace({ query: { template: "2" } })

        finish(ok(template(1, "Evaluation", true)))

        await vi.waitFor(() => expect(wrapper.text()).toContain("This template could not be found"))
        expect(wrapper.findComponent({ name: "QForm" }).exists()).toBeFalsy()
    })

    it("ignores a list that arrives after a newer one", async () => {
        let finish!: (response: Awaited<ReturnType<typeof ManagementService.getTemplates>>) => void
        const saved = template(2, "Welcome", false)
        vi.mocked(ManagementService.getTemplates).mockReturnValueOnce(
            new Promise((resolve) => {
                finish = resolve
            }),
        )
        vi.mocked(ManagementService.getTemplates).mockResolvedValue(ok([template(1, "Evaluation", true), saved]))
        vi.mocked(ManagementService.saveTemplate).mockResolvedValue(ok(saved))
        const { router } = setupTest()
        await router.replace({ query: { template: "1" } })
        const wrapper = createTestWrapper({ component: TemplatesPage, router })
        await router.replace({ query: {} })
        await vi.waitFor(() => expect(wrapper.find("input[aria-label='Label *']").exists()).toBeTruthy())
        await wrapper.find("input[aria-label='Label *']").setValue("Welcome")
        wrapper.findComponent({ name: "QForm" }).vm.$emit("submit")
        await vi.waitFor(() => expect(ManagementService.getTemplates).toHaveBeenCalledTimes(2))
        await vi.waitFor(() => expect(router.currentRoute.value.query.template).toBe("2"))

        finish(ok([template(1, "Evaluation", true)]))
        await flushPromises()

        expect(wrapper.findComponent({ name: "QSelect" }).props("options")).toHaveLength(3)
        expect(wrapper.text()).not.toContain("This template could not be found")
        expect(wrapper.find<HTMLInputElement>("input[aria-label='Label *']").element.value).toBe("Welcome")
    })

    it("shows no form for a template that no longer exists", async () => {
        vi.mocked(ManagementService.getTemplates).mockResolvedValue(ok([template(1, "Evaluation", true)]))
        const { router } = setupTest()
        await router.replace({ query: { template: "17" } })
        const wrapper = createTestWrapper({ component: TemplatesPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("This template could not be found"))
        expect(wrapper.findComponent({ name: "QForm" }).exists()).toBeFalsy()

        await router.replace({ query: {} })
        await vi.waitFor(() => expect(wrapper.findComponent({ name: "QForm" }).exists()).toBeTruthy())
        expect(wrapper.text()).not.toContain("This template could not be found")
    })

    it("previews a plain text body and edits an HTML body in the rich text editor", async () => {
        vi.mocked(ManagementService.getTemplates).mockResolvedValue(
            ok([
                { ...template(1, "Evaluation", false), text: "Hi %student%\nReply to <a@b.edu> in < 7 days & thanks" },
            ]),
        )
        const { router } = setupTest()
        await router.replace({ query: { template: "1" } })
        const wrapper = createTestWrapper({ component: TemplatesPage, router })
        await vi.waitFor(() => expect(wrapper.find(".template-preview").text()).toContain("thanks"))

        const htmlBox = wrapper
            .findAllComponents({ name: "QCheckbox" })
            .find((c) => c.props("label") === "Body is HTML")
        htmlBox?.vm.$emit("update:modelValue", true)
        await flushPromises()

        expect(wrapper.findComponent({ name: "RichTextEditor" }).props("modelValue")).toBe(
            "Hi %student%<br>Reply to &lt;a@b.edu&gt; in &lt; 7 days &amp; thanks",
        )
        expect(wrapper.find(".template-preview").exists()).toBeFalsy()

        // Back to plain text shows the HTML source, and back again keeps it as HTML
        htmlBox?.vm.$emit("update:modelValue", false)
        await flushPromises()
        htmlBox?.vm.$emit("update:modelValue", true)
        await flushPromises()
        expect(wrapper.findComponent({ name: "RichTextEditor" }).props("modelValue")).toBe(
            "Hi %student%<br>Reply to &lt;a@b.edu&gt; in &lt; 7 days &amp; thanks",
        )
    })

    it("does not save an HTML body with no text", async () => {
        vi.mocked(ManagementService.getTemplates).mockResolvedValue(
            ok([{ ...template(1, "Evaluation", false), html: true, text: "<p><br></p>" }]),
        )
        const { router } = setupTest()
        await router.replace({ query: { template: "1" } })
        const wrapper = createTestWrapper({ component: TemplatesPage, router })
        await vi.waitFor(() => expect(wrapper.findComponent({ name: "RichTextEditor" }).exists()).toBeTruthy())

        wrapper.findComponent({ name: "QForm" }).vm.$emit("submit")
        await flushPromises()

        expect(wrapper.text()).toContain("Enter a body.")
        expect(wrapper.findComponent({ name: "RichTextEditor" }).props("errorId")).toBe("template-body-error")
        expect(ManagementService.saveTemplate).not.toHaveBeenCalled()
    })
})
