import type { ManagedWeek } from "../types/management-types"

// Length of "YYYY-MM-DD"
const DATE_LENGTH = 10

/** Options for a week select, such as "Week 3 (2026-05-11)" */
const toWeekOptions = (weeks: ManagedWeek[]) =>
    weeks.map((w) => ({ label: `Week ${w.weekNum} (${w.dateStart.slice(0, DATE_LENGTH)})`, value: w.weekId }))

export { toWeekOptions }
