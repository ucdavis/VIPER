import { useDateFunctions } from "@/composables/DateFunctions"
import type { ManagedWeek } from "../types/management-types"

const { formatDate } = useDateFunctions()

/** Options for a week select, such as "Week 3 (5/11/2026)" */
const toWeekOptions = (weeks: ManagedWeek[]) =>
    weeks.map((w) => ({ label: `Week ${w.weekNum} (${formatDate(w.dateStart)})`, value: w.weekId }))

export { toWeekOptions }
