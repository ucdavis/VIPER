import { ManagementService } from "../services/management-service"
import TemplatesPage from "../pages/TemplatesPage.vue"
import { templateWarnings } from "../utils/template-body"
import type { EmailTemplate } from "../types/management-types"
import { createTestWrapper, setupTest } from "./test-utils"

vi.mock("../services/management-service")
vi.mock("@/components/RichTextEditor.vue", () => ({
    default: { name: "RichTextEditor", props: ["modelValue"], template: "<div />" },
}))

const ok = <T>(result: T) => ({ result, success: true, errors: [] })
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

describe("email template warnings", () => {
    const settings = { ...template(1, "Evaluation", false), text: "Hi %Student%, %dateRange% %url%" }

    it("accepts merge fields in any case, as ColdFusion replaces them", () => {
        expect(templateWarnings({ ...settings, fromEmail: "a@vetmed.ucdavis.edu" }, ["Other"])).toStrictEqual([])
    })

    it("warns about a mistyped field, an outside sender and a repeated name", () => {
        expect(templateWarnings({ ...settings, text: "%studnet% %studnet%" }, [" evaluation "])).toStrictEqual([
            "Another template is already named Evaluation.",
            "From email is not a ucdavis.edu address, so it may be marked as spam.",
            "%studnet% is not a merge field, so it will be sent as typed.",
        ])
    })

    it("checks the evaluation link against what the template is used for", () => {
        const sender = { ...settings, fromEmail: "a@ucdavis.edu" }

        expect(templateWarnings({ ...sender, isDefault: true, text: "Hi" }, [])).toStrictEqual([
            "Evaluation emails need %url%, the link to the evaluation form.",
        ])
        expect(templateWarnings({ ...sender, externshipLetter: true }, [])).toStrictEqual([
            "Welcome letters do not fill in %url%.",
        ])
    })

    it("names the template that holds a role and shows warnings on the page", async () => {
        vi.mocked(ManagementService.getTemplates).mockResolvedValue(
            ok([template(1, "Evaluation", true), { ...template(2, "Welcome", false), text: "%studnet%" }]),
        )
        const { router } = setupTest()
        await router.replace({ query: { template: "2" } })
        const wrapper = createTestWrapper({ component: TemplatesPage, router })

        await vi.waitFor(() => expect(wrapper.text()).toContain("%studnet% is not a merge field"))
        const labels = wrapper.findAllComponents({ name: "QCheckbox" }).map((c) => c.props("label"))
        expect(labels).toContain("Default for evaluation emails (currently Evaluation)")
        expect(labels).toContain("Externship welcome letter")
    })
})
