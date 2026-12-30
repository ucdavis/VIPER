import { createRouter, createMemoryHistory } from "vue-router"
import { createPinia, setActivePinia } from "pinia"
import { usePermissionsStore } from "../stores/permissions"
import { PermissionService } from "../services/permission-service"
import ClinicalSchedulerHome from "../pages/ClinicalSchedulerHome.vue"
import SchedulerNavigation from "../components/SchedulerNavigation.vue"
import { managementPages } from "../router/management-pages"
import { guardCapability } from "../router/guard-capability"
import { flushPromises } from "@vue/test-utils"
import { createTestWrapper, createMockUserPermissions } from "./test-utils"
import type { Capabilities } from "../types"

vi.mock("../services/permission-service")

const stub = { template: "<div />" }

function createRouterWithManagementRoutes() {
    return createRouter({
        history: createMemoryHistory(),
        routes: [
            { path: "/", name: "ClinicalSchedulerHome", component: stub },
            { path: "/audit", name: "AuditLog", component: stub },
            ...managementPages.map((page) => ({
                path: `/${page.path}`,
                name: page.name,
                component: stub,
                meta: { capability: page.capability },
            })),
        ],
    })
}

function capabilities(overrides: Partial<Capabilities> = {}): Capabilities {
    const none = Object.fromEntries(
        [
            "access",
            "manage",
            "viewOwnSchedule",
            "viewStudentSchedules",
            "viewClinicianSchedules",
            "viewRotationSchedules",
            "viewAccommodationSchedules",
            "editOwnSchedule",
            "editStudentSchedules",
            "editClinicianSchedules",
            "editServiceSchedule",
            "selectPrimaryEvaluator",
            "studentSelection",
            "externalRequestStudent",
            "externalRequestApprover",
            "externalRequestAdmin",
            "externshipTracking",
            "reports",
            "externshipReports",
        ].map((key) => [key, false]),
    ) as unknown as Capabilities
    return { ...none, ...overrides }
}

async function mountHome(granted: Partial<Capabilities>) {
    vi.mocked(PermissionService.getUserPermissions).mockResolvedValue(
        createMockUserPermissions({
            permissions: { ...createMockUserPermissions().permissions, hasEditOwnSchedulePermission: true },
            capabilities: capabilities(granted),
        }),
    )
    await usePermissionsStore().initialize()
    const wrapper = createTestWrapper({
        component: ClinicalSchedulerHome,
        router: createRouterWithManagementRoutes(),
    })
    await flushPromises()
    return wrapper
}

function resolveAs(name: string, granted: Partial<Capabilities>) {
    vi.mocked(PermissionService.getUserPermissions).mockResolvedValue(
        createMockUserPermissions({ capabilities: capabilities(granted) }),
    )
    const router = createRouterWithManagementRoutes()
    return guardCapability(router.resolve({ name, query: { year: "2026" } }))
}

describe("management nav gating", () => {
    describe("home page management list", () => {
        beforeEach(() => {
            setActivePinia(createPinia())
        })

        it("lists every management page for a manager", async () => {
            const wrapper = await mountHome({ manage: true })

            expect(wrapper.text()).toContain("Management")
            for (const page of managementPages) {
                expect(wrapper.text()).toContain(page.title)
            }
        })

        it("hides the management section without the manage capability", async () => {
            const wrapper = await mountHome({ reports: true })

            expect(wrapper.text()).toContain("Select Scheduling View")
            expect(wrapper.find("#management-heading").exists()).toBeFalsy()
            expect(wrapper.text()).not.toContain("Year & Didactic Settings")
        })

        it("says the permissions failed to load instead of denying access", async () => {
            vi.mocked(PermissionService.getUserPermissions).mockRejectedValue(new Error("down"))
            const wrapper = createTestWrapper({
                component: ClinicalSchedulerHome,
                router: createRouterWithManagementRoutes(),
            })
            await flushPromises()

            expect(wrapper.text()).toContain("Your permissions could not be loaded")
            expect(wrapper.text()).not.toContain("Access Denied")
        })

        it("shows the Audit Trail tab to an admin without the Manage permission", async () => {
            await mountHome({ manage: true })
            const wrapper = createTestWrapper({
                component: SchedulerNavigation,
                router: createRouterWithManagementRoutes(),
            })

            expect(wrapper.text()).toContain("Audit Trail")
        })
    })

    describe("capability route guard", () => {
        beforeEach(() => {
            setActivePinia(createPinia())
        })

        it("lets a manager open a management page", async () => {
            await expect(resolveAs("ManageWeeks", { manage: true })).resolves.toBe(true)
        })

        it("sends users without the capability home, keeping the year", async () => {
            await expect(resolveAs("ManageWeeks", { reports: true })).resolves.toStrictEqual({
                name: "ClinicalSchedulerHome",
                query: { year: "2026" },
            })
        })

        it("allows routes that need no capability", async () => {
            await expect(resolveAs("ClinicalSchedulerHome", {})).resolves.toBe(true)
            expect(PermissionService.getUserPermissions).not.toHaveBeenCalled()
        })
    })
})
