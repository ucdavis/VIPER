import ViperLayout from "@/layouts/ViperLayout.vue"
import type { RouteComponent } from "vue-router"
import { managementPages } from "./management-pages"

// Management pages already built; the rest fall back to the placeholder
const builtPages: Partial<Record<string, () => Promise<RouteComponent>>> = {
    AuditLog: () => import("@/ClinicalScheduler/pages/AuditLogPage.vue"),
    ManageYearSettings: () => import("@/ClinicalScheduler/pages/YearSettingsPage.vue"),
    ManageWeeks: () => import("@/ClinicalScheduler/pages/WeeksPage.vue"),
    ManageServices: () => import("@/ClinicalScheduler/pages/ServicesPage.vue"),
    ManageRotations: () => import("@/ClinicalScheduler/pages/RotationsPage.vue"),
    ManageWeeklyPrefs: () => import("@/ClinicalScheduler/pages/WeeklyPrefsPage.vue"),
    ManageCoreServices: () => import("@/ClinicalScheduler/pages/CoreServicesPage.vue"),
    ManageTemplates: () => import("@/ClinicalScheduler/pages/TemplatesPage.vue"),
    ManageVisitingStudents: () => import("@/ClinicalScheduler/pages/VisitingStudentsPage.vue"),
}

const routes = [
    {
        path: "/ClinicalScheduler/",
        meta: { layout: ViperLayout },
        component: () => import("@/ClinicalScheduler/pages/ClinicalSchedulerHome.vue"),
        name: "ClinicalSchedulerHome",
    },
    {
        path: "/ClinicalScheduler/Home",
        meta: { layout: ViperLayout },
        component: () => import("@/ClinicalScheduler/pages/ClinicalSchedulerHome.vue"),
    },
    {
        path: "/ClinicalScheduler/rotation",
        meta: { layout: ViperLayout },
        component: () => import("@/ClinicalScheduler/pages/RotationScheduleView.vue"),
        name: "RotationSchedule",
    },
    {
        path: "/ClinicalScheduler/rotation/:rotationId",
        meta: { layout: ViperLayout },
        component: () => import("@/ClinicalScheduler/pages/RotationScheduleView.vue"),
        name: "RotationScheduleWithId",
    },
    {
        path: "/ClinicalScheduler/clinician",
        meta: { layout: ViperLayout },
        component: () => import("@/ClinicalScheduler/pages/ClinicianScheduleView.vue"),
        name: "ClinicianSchedule",
    },
    {
        path: "/ClinicalScheduler/clinician/:mothraId",
        meta: { layout: ViperLayout },
        component: () => import("@/ClinicalScheduler/pages/ClinicianScheduleView.vue"),
        name: "ClinicianScheduleWithId",
    },
    ...managementPages.map((page) => ({
        path: `/ClinicalScheduler/${page.path}`,
        meta: { layout: ViperLayout, capability: page.capability, title: page.title },
        component: builtPages[page.name] ?? (() => import("@/ClinicalScheduler/pages/ManagementPlaceholder.vue")),
        name: page.name,
    })),
]

export { routes as clinicalSchedulerRoutes }
