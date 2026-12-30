import { externalWarnings, promoteCheck, visitorWarnings } from "../utils/visiting-student-checks"
import type { ExternalStudent } from "../types/visiting-types"

const sam: ExternalStudent = {
    externalStudentId: 4,
    firstName: "Sam",
    lastName: "Smith",
    email: "sam@vet.edu",
    gradYear: 2027,
    mothraId: null,
    startWeekId: null,
    endWeekId: null,
    scheduledWeeks: 0,
}
const visitor = {
    id: 1,
    mothraId: "stu1",
    fullName: "Doe, Jane Q",
    startWeekId: 1,
    endWeekId: 2,
    startWeekNum: 1,
    endWeekNum: 2,
}

describe("visiting student checks", () => {
    it("warns about an external student who is already listed", () => {
        expect.hasAssertions()
        const form = { firstName: "sam", lastName: "smith ", email: "SAM@vet.edu" }
        expect(externalWarnings(form, { externals: [sam], visitors: [] }, false)).toStrictEqual([
            "Smith, Sam is already listed with this email.",
        ])
        expect(
            externalWarnings({ ...form, email: "s@other.edu" }, { externals: [sam], visitors: [] }, false),
        ).toStrictEqual(["Smith, Sam is already listed with a different email."])
    })

    it("warns about a UC Davis address and a name that is already a visitor", () => {
        expect.hasAssertions()
        const form = { firstName: "Jane", lastName: "Doe", email: "jdoe@ucdavis.edu" }
        expect(externalWarnings(form, { externals: [], visitors: [visitor] }, false)).toStrictEqual([
            "This is a UC Davis address. If they have VIPER access, add them as a visitor instead.",
            "Doe, Jane Q is already a visitor this year.",
        ])
        expect(
            externalWarnings(
                { firstName: "New", lastName: "One", email: "n@vet.edu" },
                { externals: [sam], visitors: [visitor] },
                false,
            ),
        ).toStrictEqual([])
    })

    it("warns when a visitor being added is still listed without access", () => {
        expect.hasAssertions()
        expect(visitorWarnings("Smith, Sam", [sam])).toHaveLength(1)
        expect(visitorWarnings("Smith, Sam", [{ ...sam, mothraId: "stu2" }])).toStrictEqual([])
    })

    it("says whether a campus email is the student's", () => {
        expect.hasAssertions()
        expect(promoteCheck({ mothraId: "a", fullName: "Smith, Sam", mailId: "ssmith" }, sam).type).toBe("info")
        expect(promoteCheck({ mothraId: "b", fullName: "Smith, Alex", mailId: "asmith" }, sam).message).toBe(
            "This email belongs to Smith, Alex, not Sam Smith.",
        )
        expect(promoteCheck({ mothraId: "c", fullName: "Smith, Samantha", mailId: "sasmith" }, sam).type).toBe(
            "warning",
        )
        expect(promoteCheck({ mothraId: "a", fullName: "Smith, Sam Lee", mailId: "ssmith" }, sam).type).toBe("info")
        expect(promoteCheck(null, sam).message).toBe("No one in VIPER has this email.")
    })
})
