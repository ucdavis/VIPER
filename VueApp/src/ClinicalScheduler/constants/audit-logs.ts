import { date } from "quasar"
import type { QTableColumn } from "quasar"
import { humanize, underscore } from "inflection"
import { useDateFunctions } from "@/composables/DateFunctions"
import type { AuditModifier } from "../types/audit-types"

/** The request, admin and externship request audit logs shown as tabs beside the schedule log */
type AuditLogKey = "requests" | "admin" | "external-requests"

interface FilterOption {
    label: string
    value: string | number
}

interface AuditLogFilter {
    key: string
    label: string
    /** "year" is a grad year select that defaults to the selection year; "text" is a free search */
    kind: "select" | "text" | "year"
    /** Builds the select's options from the log's options endpoint result */
    options?: (result: Record<string, unknown>) => FilterOption[]
}

interface AuditLogDefinition {
    key: AuditLogKey
    label: string
    filters: AuditLogFilter[]
    columns: QTableColumn[]
    /** The column that heads each phone card */
    titleColumn: string
    /** Adds a box that searches the loaded rows, for logs without a server-side search */
    quickSearch?: boolean
    /** How far back Date From starts, for logs that do not show everything at first */
    defaultMonths?: number
    /** Maps filter values to API query parameters when they differ */
    toParams?: (values: Record<string, string | number | null>) => Record<string, string | number | null>
}

const { formatDateTime, formatDate } = useDateFunctions()
// Server-side row cap (AuditViewerService.MaxRows and ScheduleAuditService)
const MAX_ROWS = 2500
const ROW_CAP_MESSAGE = `Showing the newest ${MAX_ROWS} entries. Narrow the filters to see older ones.`
// ISO dates from the date inputs compare as text
const dateRangeError = (from: unknown, to: unknown): string =>
    typeof from === "string" && typeof to === "string" && to && to < from ? "Date To is before Date From." : ""
const monthsAgo = (months: number) => date.formatDate(date.subtractFromDate(new Date(), { months }), "YYYY-MM-DD")
// Stored area codes such as "gradeMode" read as "Grade mode"
const areaLabel = (area = "") => humanize(underscore(area))
// Separates area and action in the externship log's combined "Action" filter value
const ACTION_SEPARATOR = "|"

const people = (list: unknown): FilterOption[] =>
    ((list as AuditModifier[] | undefined) ?? []).map((p) => ({ label: p.displayName, value: p.mothraId }))
const strings = (list: unknown): FilterOption[] =>
    ((list as string[] | undefined) ?? []).map((s) => ({ label: s, value: s }))

const timeStampColumn: QTableColumn = {
    name: "timeStamp",
    label: "Date",
    field: "timeStamp",
    align: "left",
    sortable: true,
    format: (value: string) => formatDateTime(value, { dateStyle: "short", timeStyle: "short" }),
}
const modifiedByColumn: QTableColumn = {
    name: "modifiedByName",
    label: "Modified By",
    field: "modifiedByName",
    align: "left",
    sortable: true,
}
const column = (field: string, label: string): QTableColumn => ({
    name: field,
    label,
    field,
    align: "left",
    sortable: true,
})

const AUDIT_LOGS: AuditLogDefinition[] = [
    {
        key: "requests",
        label: "Student Requests",
        titleColumn: "studentName",
        filters: [
            { key: "section", label: "Section", kind: "select", options: (r) => strings(r.sections) },
            { key: "student", label: "Student", kind: "select", options: (r) => people(r.students) },
            { key: "modifiedBy", label: "Modified By", kind: "select", options: (r) => people(r.modifiers) },
            { key: "search", label: "Search detail", kind: "text" },
        ],
        columns: [
            column("section", "Section"),
            column("action", "Action"),
            column("studentName", "Student"),
            { ...column("detail", "Detail"), sortable: false },
            modifiedByColumn,
            timeStampColumn,
        ],
    },
    {
        key: "admin",
        label: "Management Changes",
        titleColumn: "message",
        quickSearch: true,
        filters: [
            {
                key: "area",
                label: "Area",
                kind: "select",
                options: (r) => strings(r.areas).map((o) => ({ ...o, label: areaLabel(o.label) })),
            },
            {
                key: "rotationId",
                label: "Rotation",
                kind: "select",
                options: (r) =>
                    ((r.rotations as { rotationId: number; name: string }[] | undefined) ?? []).map((rotation) => ({
                        label: rotation.name,
                        value: rotation.rotationId,
                    })),
            },
            { key: "modifiedBy", label: "Modified By", kind: "select", options: (r) => people(r.modifiers) },
        ],
        columns: [
            { ...column("area", "Area"), format: areaLabel },
            { ...column("message", "Action"), sortable: false },
            column("rotationName", "Rotation"),
            {
                ...column("weekStart", "Week"),
                // Keeps the sort arrow beside the label when the column is empty and narrow
                headerClasses: "text-no-wrap",
                format: (value: string | null) => (value ? formatDate(value) : ""),
            },
            modifiedByColumn,
            timeStampColumn,
        ],
    },
    {
        key: "external-requests",
        label: "Externship Requests",
        titleColumn: "action",
        quickSearch: true,
        defaultMonths: 2,
        filters: [
            { key: "gradYear", label: "Grad Year", kind: "year" },
            {
                key: "areaAction",
                label: "Action",
                kind: "select",
                options: (r) =>
                    ((r.actions as { area: string; action: string }[] | undefined) ?? []).map((a) => ({
                        label: `${a.area}: ${a.action}`,
                        value: `${a.area}${ACTION_SEPARATOR}${a.action}`,
                    })),
            },
            { key: "student", label: "Student", kind: "select", options: (r) => people(r.students) },
        ],
        columns: [
            column("area", "Area"),
            column("action", "Action"),
            column("studentName", "Student"),
            modifiedByColumn,
            timeStampColumn,
            { ...column("detail", "Detail"), sortable: false },
        ],
        toParams: ({ areaAction, ...rest }) => {
            const [area = null, action = null] =
                typeof areaAction === "string" ? areaAction.split(ACTION_SEPARATOR) : []
            return { ...rest, area, action }
        },
    },
]

export { AUDIT_LOGS, MAX_ROWS, ROW_CAP_MESSAGE, dateRangeError, monthsAgo }
export type { AuditLogDefinition, AuditLogKey, FilterOption }
