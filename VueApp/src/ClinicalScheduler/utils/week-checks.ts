import { inflect } from "inflection"
import type { ManagedWeek, WeekUpdate } from "../types/management-types"

// The term code a week gets when no semester term covers it
const NO_TERM = 999_999
const MS_PER_DAY = 86_400_000
const DAYS_PER_WEEK = 7
// Day 0 (1970-01-01) was a Thursday, three days after a Monday
const EPOCH_WEEKDAY = 3
const SIX_DIGITS = /^\d{6}$/u

/** Whole days since 1970 for "YYYY-MM-DD", with or without a time after it */
const day = (date: string) => Date.parse(date.slice(0, "YYYY-MM-DD".length)) / MS_PER_DAY
const isMondayToSunday = (start: number, end: number) =>
    (start + EPOCH_WEEKDAY) % DAYS_PER_WEEK === 0 && end - start === DAYS_PER_WEEK - 1

/** "Week 3" or "Weeks 1, 5-8" */
function weekList(nums: number[]) {
    const ranges: [number, number][] = []
    for (const n of [...new Set(nums)].toSorted((a, b) => a - b)) {
        const last = ranges.at(-1)
        if (last && n === last[1] + 1) {
            last[1] = n
        } else {
            ranges.push([n, n])
        }
    }
    const text = ranges.map(([from, to]) => {
        if (from === to) {
            return String(from)
        }
        return to === from + 1 ? `${from}, ${to}` : `${from}-${to}`
    })
    return `${inflect("Week", new Set(nums).size)} ${text.join(", ")}`
}

/** Weeks that share days, and weeks followed by missing days */
function dateProblems(weeks: ManagedWeek[]) {
    const overlaps: number[] = []
    const gaps: number[] = []
    let latest: ManagedWeek | null = null
    for (const w of weeks.toSorted((x, y) => x.dateStart.localeCompare(y.dateStart))) {
        if (latest && day(w.dateStart) <= day(latest.dateEnd)) {
            overlaps.push(latest.weekNum, w.weekNum)
        } else if (latest && day(w.dateStart) > day(latest.dateEnd) + 1) {
            gaps.push(latest.weekNum)
        }
        if (!latest || w.dateEnd > latest.dateEnd) {
            latest = w
        }
    }
    return { overlaps, gaps }
}

/** Weeks whose term is before that of a week they follow */
function earlierTermWeeks(weeks: ManagedWeek[]) {
    const found: number[] = []
    let highestTerm = 0
    for (const w of weeks.filter((x) => x.termCode !== NO_TERM).toSorted((x, y) => x.weekNum - y.weekNum)) {
        if (w.termCode < highestTerm) {
            found.push(w.weekNum)
        } else {
            highestTerm = w.termCode
        }
    }
    return found
}

/** Problems in a grad year's saved weeks. They are warnings: VIPER 1 never checked any of them. */
function weekListWarnings(weeks: ManagedWeek[]) {
    const { overlaps, gaps } = dateProblems(weeks)
    const oddLength = weeks.filter((w) => !isMondayToSunday(day(w.dateStart), day(w.dateEnd))).map((w) => w.weekNum)
    const noTerm = weeks.filter((w) => w.termCode === NO_TERM).map((w) => w.weekNum)
    const firstWeekNotStart = weeks.filter((w) => w.weekNum === 1 && !w.startWeek).map((w) => w.weekNum)
    const problems: [number[], (list: string) => string][] = [
        [overlaps, (list) => `${list} overlap. Fix their dates so each day falls in one week.`],
        [gaps, (list) => `There are days missing after ${list.toLowerCase()}. Fix the dates.`],
        [oddLength, (list) => `${list}: not Monday to Sunday. Check the dates.`],
        [earlierTermWeeks(weeks), (list) => `${list}: term is earlier than a previous week's. Check the term code.`],
        [noTerm, (list) => `${list}: no term (${NO_TERM}). Set the term code.`],
        [firstWeekNotStart, (list) => `${list} is not a start week. Edit it and check Start week.`],
    ]
    return problems.filter(([nums]) => nums.length > 0).map(([nums, describe]) => describe(weekList(nums)))
}

/** Problems with the values being entered for one week, compared with the other weeks of its grad year */
function weekFormWarnings(form: WeekUpdate, week: ManagedWeek, weeks: ManagedWeek[]) {
    const warnings: string[] = []
    const previous = weeks.find((w) => w.weekNum === week.weekNum - 1)
    const next = weeks.find((w) => w.weekNum === week.weekNum + 1)
    const start = day(form.dateStart)
    const end = day(form.dateEnd)

    // An empty or reversed range is already an error on the field
    if (start <= end) {
        if (!isMondayToSunday(start, end)) {
            warnings.push("A week normally runs Monday to Sunday.")
        }
        const overlapped = weeks
            .filter((w) => w.weekId !== week.weekId && start <= day(w.dateEnd) && end >= day(w.dateStart))
            .map((w) => w.weekNum)
        if (overlapped.length > 0) {
            warnings.push(`These dates overlap ${weekList(overlapped).toLowerCase()}.`)
        }
        if (previous && start > day(previous.dateEnd) + 1) {
            warnings.push(`This leaves days missing after week ${previous.weekNum}.`)
        }
        if (next && end < day(next.dateStart) - 1) {
            warnings.push(`This leaves days missing before week ${next.weekNum}.`)
        }
    }
    const earlierThanPrevious =
        previous !== undefined &&
        previous.termCode !== NO_TERM &&
        SIX_DIGITS.test(String(form.termCode)) &&
        form.termCode < previous.termCode
    if (earlierThanPrevious) {
        warnings.push(`The term is earlier than week ${previous.weekNum}'s (${previous.termCode}).`)
    }
    return warnings
}

export { weekFormWarnings, weekListWarnings }
