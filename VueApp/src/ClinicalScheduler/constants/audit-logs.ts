import type { QTableColumn } from "quasar"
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
    /** Maps filter values to API query parameters when they differ */
    toParams?: (values: Record<string, string | number | null>) => Record<string, string | number | null>
}

const { formatDateTime, formatDate } = useDateFunctions()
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
        filters: [
            { key: "section", label: "Section", kind: "select", options: (r) => strings(r.sections) },
            { key: "student", label: "Student", kind: "select", options: (r) => people(r.students) },
            { key: "modifiedBy", label: "Modified By", kind: "select", options: (r) => people(r.modifiers) },
            { key: "search", label: "Search detail", kind: "text" },
        ],
        columns: [
            timeStampColumn,
            column("section", "Section"),
            column("action", "Action"),
            column("studentName", "Student"),
            { ...column("detail", "Detail"), sortable: false, classes: "audit-detail" },
            modifiedByColumn,
        ],
    },
    {
        key: "admin",
        label: "Management Changes",
        filters: [
            { key: "area", label: "Area", kind: "select", options: (r) => strings(r.areas) },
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
            timeStampColumn,
            column("area", "Area"),
            { ...column("message", "Action"), sortable: false, classes: "audit-detail" },
            column("rotationName", "Rotation"),
            {
                ...column("weekStart", "Week"),
                format: (value: string | null) => (value ? formatDate(value) : ""),
            },
            modifiedByColumn,
        ],
    },
    {
        key: "external-requests",
        label: "Externship Requests",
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
            timeStampColumn,
            column("area", "Area"),
            column("action", "Action"),
            column("studentName", "Student"),
            { ...column("detail", "Detail"), sortable: false, classes: "audit-detail" },
            modifiedByColumn,
        ],
        toParams: ({ areaAction, ...rest }) => {
            const [area = null, action = null] =
                typeof areaAction === "string" ? areaAction.split(ACTION_SEPARATOR) : []
            return { ...rest, area, action }
        },
    },
]

export { AUDIT_LOGS }
export type { AuditLogDefinition, AuditLogKey, FilterOption }
