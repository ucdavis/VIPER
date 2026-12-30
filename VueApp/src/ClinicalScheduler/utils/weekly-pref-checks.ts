import { inflect } from "inflection"
import type { ServiceLimits, WeeklyPref } from "../types/management-types"

// The range the server accepts
const MOST_STUDENTS = 99

const isCount = (n: number) => Number.isInteger(n) && n >= 0 && n <= MOST_STUDENTS

/** A week the server would reject */
const isInvalidWeek = (w: WeeklyPref) =>
    !isCount(w.minStudents) || !isCount(w.maxStudents) || w.minStudents > w.maxStudents

type Range = { end: "minimum" | "maximum"; usual: number | null; hard: number | null }

/** What is unusual about one end of an open week's range; the hard limit is reported over the usual one */
function limitProblem(value: number, { end, usual, hard }: Range) {
    const beyond = (limit: number | null) => limit !== null && (end === "minimum" ? value < limit : value > limit)
    const side = end === "minimum" ? "below" : "above"
    if (beyond(hard)) {
        return `${end} is ${side} the service's hard ${end} of ${hard}`
    }
    if (beyond(usual)) {
        return `${end} is ${side} the service's usual ${end} of ${usual}`
    }
    return null
}

function weekProblems(w: WeeklyPref, limits: ServiceLimits) {
    if (w.maxStudents === 0 && (limits.maxStudents ?? 0) > 0) {
        return ["open with a maximum of 0 students"]
    }
    return [
        limitProblem(w.minStudents, { end: "minimum", usual: limits.minStudents, hard: limits.hardMin }),
        limitProblem(w.maxStudents, { end: "maximum", usual: limits.maxStudents, hard: limits.hardMax }),
    ].filter((p) => p !== null)
}

/** Unusual but allowed values, one line per problem naming its weeks, plus a rotation with two grade modes */
function weeklyPrefWarnings(weeks: WeeklyPref[], limits: ServiceLimits | null | undefined): string[] {
    const found = new Map<string, number[]>()
    for (const w of limits ? weeks.filter((week) => !week.closed && !isInvalidWeek(week)) : []) {
        for (const problem of weekProblems(w, limits!)) {
            found.set(problem, [...(found.get(problem) ?? []), w.weekNum])
        }
    }
    const warnings = [...found].map(
        ([problem, nums]) => `${inflect("Week", nums.length)} ${nums.join(", ")}: ${problem}.`,
    )
    const modes = new Set(weeks.filter((w) => w.gradeModeLevel === "rotation" && w.gradeMode).map((w) => w.gradeMode))
    if (modes.size > 1) {
        warnings.push("More than one rotation grade mode. Choose one and set it.")
    }
    return warnings
}

export { isInvalidWeek, weeklyPrefWarnings }
