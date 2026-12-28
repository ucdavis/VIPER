import type { Capability } from "../types"

/**
 * Management pages, in nav order. Each is gated by its capability in the router guard and listed on
 * the home page for users who hold it. Pages not built yet render ManagementPlaceholder; a later
 * ticket swaps in its component. Keep in step with ClinicalSchedulerNavMenu.cs.
 */
export const managementPages: { path: string; name: string; title: string; capability: Capability }[] = [
    {
        path: "manage/year-settings",
        name: "ManageYearSettings",
        title: "Year & Didactic Settings",
        capability: "manage",
    },
    { path: "manage/weeks", name: "ManageWeeks", title: "Weeks", capability: "manage" },
    { path: "manage/services", name: "ManageServices", title: "Services", capability: "manage" },
    { path: "manage/rotations", name: "ManageRotations", title: "Rotations", capability: "manage" },
    { path: "manage/weekly-prefs", name: "ManageWeeklyPrefs", title: "Weekly Preferences", capability: "manage" },
    { path: "manage/core-services", name: "ManageCoreServices", title: "Core Services", capability: "manage" },
    { path: "manage/templates", name: "ManageTemplates", title: "Templates", capability: "manage" },
    { path: "audit", name: "AuditLog", title: "Audit Trail", capability: "manage" },
    {
        path: "manage/visiting-students",
        name: "ManageVisitingStudents",
        title: "Visiting Students",
        capability: "manage",
    },
    {
        path: "manage/external-evaluations",
        name: "ManageExternalEvaluations",
        title: "External Evaluations",
        capability: "manage",
    },
    { path: "manage/welcome-letters", name: "ManageWelcomeLetters", title: "Welcome Letters", capability: "manage" },
]
