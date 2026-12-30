import { isInvalidWeek, weeklyPrefWarnings } from "../utils/weekly-pref-checks"
import type { WeeklyPref } from "../types/management-types"

const week = (weekNum: number, over: Partial<WeeklyPref> = {}) =>
    ({
        weekNum,
        minStudents: 1,
        maxStudents: 4,
        closed: false,
        gradeMode: "letter",
        gradeModeLevel: "rotation",
        ...over,
    }) as WeeklyPref
const limits = { minStudents: 1, maxStudents: 4, hardMin: null, hardMax: null }

describe("weekly preference checks", () => {
    it.each([
        [{ minStudents: 5 }, true],
        [{ maxStudents: 100 }, true],
        [{ minStudents: -1 }, true],
        [{ maxStudents: "" as unknown as number }, true],
        [{}, false],
    ])("rejects %j as the server would: %s", (over, invalid) => {
        expect(isInvalidWeek(week(1, over))).toBe(invalid)
    })

    it("names open weeks with no room, and skips closed ones", () => {
        const none = { minStudents: 0, maxStudents: 0 }

        expect(
            weeklyPrefWarnings([week(1, none), week(2, none), week(3, { ...none, closed: true })], limits),
        ).toStrictEqual(["Weeks 1, 2: open with a maximum of 0 students."])
    })

    it("says nothing about a service that takes no students", () => {
        const zero = { minStudents: 0, maxStudents: 0, hardMin: null, hardMax: null }

        expect(weeklyPrefWarnings([week(1, { minStudents: 0, maxStudents: 0 })], zero)).toStrictEqual([])
    })

    it("flags rotation-level weeks that disagree on grade mode", () => {
        expect(weeklyPrefWarnings([week(1), week(2, { gradeMode: "pnp" })], null)).toStrictEqual([
            "More than one rotation grade mode. Choose one and set it.",
        ])
    })
})
