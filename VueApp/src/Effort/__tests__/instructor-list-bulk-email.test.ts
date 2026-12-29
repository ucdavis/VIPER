import { flushPromises, mount } from "@vue/test-utils"
import { createPinia, setActivePinia } from "pinia"
import { Quasar } from "quasar"
import { useUserStore } from "@/store/UserStore"
import InstructorList from "../pages/InstructorList.vue"

const { mockGetInstructors, mockGetDepartments } = vi.hoisted(() => ({
    mockGetInstructors: vi.fn<() => Promise<unknown[]>>(),
    mockGetDepartments: vi.fn<() => Promise<unknown[]>>(),
}))

vi.mock("vue-router", () => ({
    useRoute: () => ({ params: { termCode: "202609" }, query: {} }),
    useRouter: () => ({ replace: vi.fn<() => void>() }),
    onBeforeRouteLeave: vi.fn<() => void>(),
}))
vi.mock("../services/term-service", () => ({
    termService: { getTerms: () => Promise.resolve([{ termCode: 202609, termName: "Fall Semester 2026" }]) },
}))
vi.mock("../services/verification-service", () => ({
    verificationService: { getSettings: () => Promise.resolve({ verificationReplyDays: 7 }) },
}))
vi.mock("../services/instructor-service", () => ({
    instructorService: { getInstructors: mockGetInstructors, getInstructorDepartments: mockGetDepartments },
}))

function instructor(personId: number, effortDept: string) {
    return {
        personId,
        effortDept,
        fullName: `Person ${personId}`,
        canSendVerificationEmail: true,
        lastEmailedDate: null,
    }
}

async function mountPage(permissions: string[]) {
    setActivePinia(createPinia())
    useUserStore().setPermissions(permissions)
    const wrapper = mount(InstructorList, {
        global: { plugins: [Quasar], stubs: { InstructorAddDialog: true, RouterLink: true, QTable: true } },
    })
    await flushPromises()
    return wrapper
}

describe("InstructorList bulk email button", () => {
    beforeEach(() => {
        // One person is only listed through a shared report unit
        mockGetInstructors.mockResolvedValue([instructor(1, "VME"), instructor(2, "PMI")])
        mockGetDepartments.mockResolvedValue([{ code: "VME", name: "VME", group: "Academic" }])
    })

    it("is offered only for departments the user is authorized for", async () => {
        const wrapper = await mountPage(["SVMSecure.Effort.ViewDept"])

        // Groups are sorted, so PMI's header comes before VME's
        const [pmi, vme] = wrapper.text().split("VME (1)")
        expect(pmi).toContain("PMI (1)")
        expect(pmi).not.toContain("Email 1 Unverified")
        expect(vme).toContain("Email 1 Unverified")
    })

    it("is offered for every department with ViewAllDepartments", async () => {
        const wrapper = await mountPage(["SVMSecure.Effort.ViewAllDepartments"])

        expect(wrapper.text().match(/Email 1 Unverified/g)).toHaveLength(2)
    })
})
