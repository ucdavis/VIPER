import { hasRequiredValues, initialValues, isEmptyValue, toQuery, toRequestParameters } from "../report-builder-query"
import { deptParameter, hiredParameter, roster, textParameter } from "./report-builder-fixtures"

describe("starting values", () => {
    it("takes values from the query first", () => {
        expect.hasAssertions()

        const values = initialValues(roster.parameters, { Name: "Ada", Dept: ["VME", "PMI"], Hired: "2026-03-01" })

        expect(values).toStrictEqual({ Name: "Ada", Dept: ["VME", "PMI"], Hired: "2026-03-01" })
    })

    it("then from the embedding page, then from the defaults", () => {
        expect.hasAssertions()

        const values = initialValues(roster.parameters, {}, { Name: "Bo", Dept: "VME" })

        expect(values).toStrictEqual({ Name: "Bo", Dept: ["VME"], Hired: "2026-01-01" })
    })

    it("leaves a parameter without a value empty", () => {
        expect.hasAssertions()

        expect(initialValues([textParameter, deptParameter], { Name: "" })).toStrictEqual({ Name: null, Dept: [] })
    })

    it("ignores query values that aren't strings", () => {
        expect.hasAssertions()

        expect(initialValues([textParameter], { Name: [null, "Ada"] })).toStrictEqual({ Name: "Ada" })
    })
})

describe("required values", () => {
    it("is true only when every required parameter has a value", () => {
        expect.hasAssertions()

        expect(hasRequiredValues([textParameter, hiredParameter], { Name: null, Hired: "2026-01-01" })).toBeTruthy()
        expect(hasRequiredValues([textParameter, hiredParameter], { Name: "Ada", Hired: null })).toBeFalsy()
    })
})

describe("request and query", () => {
    const values = { Name: "Ada", Dept: ["VME", "PMI"], Hired: null, Unknown: "x" }

    it("sends every known parameter as a list, empty for one with no value", () => {
        expect.hasAssertions()

        expect(toRequestParameters(roster.parameters, values)).toStrictEqual({
            Name: ["Ada"],
            Dept: ["VME", "PMI"],
            Hired: [],
        })
    })

    it("writes single values plainly and repeats the key for lists", () => {
        expect.hasAssertions()

        // Hired has a configured default and nothing here, so it's an explicit clear ("") rather
        // than being left out, same as any other defaulted parameter with no value.
        expect(toQuery(roster.parameters, values)).toStrictEqual({ Name: "Ada", Dept: ["VME", "PMI"], Hired: "" })
    })

    it("marks a cleared default explicitly, so a bookmarked reload doesn't restore it", () => {
        expect.hasAssertions()
        const optional = { ...hiredParameter, required: false }

        expect(toQuery([optional], { Hired: null })).toStrictEqual({ Hired: "" })
        // A parameter with no default has nothing to protect against restoring, so it's still
        // simply left out, keeping the common case's URL short.
        expect(toQuery([textParameter], { Name: null })).toStrictEqual({})
    })

    it("restores an explicitly cleared field as cleared, not its own default or the embedding page's value", () => {
        expect.hasAssertions()

        expect(initialValues([hiredParameter], { Hired: "" }, { Hired: "2026-02-01" })).toStrictEqual({ Hired: null })
    })

    it("canonicalizes an accepted choice to the choice's own value, whatever case it arrives in", () => {
        expect.hasAssertions()

        expect(initialValues([deptParameter], { Dept: "vme" })).toStrictEqual({ Dept: ["VME"] })
        expect(initialValues([{ ...deptParameter, type: "Choice" }], {}, { Dept: "pmi" })).toStrictEqual({
            Dept: "PMI",
        })
    })

    it("leaves a value none of the parameter's choices match, for the server to reject", () => {
        expect.hasAssertions()

        expect(initialValues([deptParameter], { Dept: "nope" })).toStrictEqual({ Dept: ["nope"] })
    })

    it("leaves a value ambiguous between two choices distinguished only by case unresolved", () => {
        expect.hasAssertions()
        const ambiguous = {
            ...deptParameter,
            choices: [
                { value: "HR", label: "Human Resources" },
                { value: "hr", label: "Hour" },
            ],
        }

        expect(initialValues([ambiguous], { Dept: "Hr" })).toStrictEqual({ Dept: ["Hr"] })
    })

    it("does not match a non-ASCII token by case, leaving it for the server to decide", () => {
        expect.hasAssertions()
        const accented = {
            ...deptParameter,
            choices: [{ value: "café", label: "Café" }],
        }

        // An ASCII token against a non-ASCII choice doesn't match either way.
        expect(initialValues([accented], { Dept: "cafe" })).toStrictEqual({ Dept: ["cafe"] })
        // Beyond ASCII the client leaves the token as sent, rather than risk folding two values
        // the server's own ordinal comparison would keep distinct (as "ß" and "ss", or "ƛ" and
        // "Ƛ" depending on platform, have each turned out to).
        expect(initialValues([accented], { Dept: "CAFÉ" })).toStrictEqual({ Dept: ["CAFÉ"] })
    })

    it('does not match a Turkish dotless i to "I" by case, since it isn\'t ASCII', () => {
        expect.hasAssertions()
        const dotlessI = {
            ...deptParameter,
            choices: [{ value: "I", label: "I" }],
        }

        expect(initialValues([dotlessI], { Dept: "ı" })).toStrictEqual({ Dept: ["ı"] })
    })
})

describe("empty values", () => {
    it.each([null, undefined, "", []])("treats %j as empty", (value) => {
        expect.hasAssertions()

        expect(isEmptyValue(value)).toBeTruthy()
    })

    it("treats text and lists with values as filled in", () => {
        expect.hasAssertions()

        expect(isEmptyValue("x")).toBeFalsy()
        expect(isEmptyValue(["x"])).toBeFalsy()
    })
})
