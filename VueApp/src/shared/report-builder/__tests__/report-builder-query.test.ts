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

    it("does not fold accents away when matching a choice by case, since the server doesn't either", () => {
        expect.hasAssertions()
        const accented = {
            ...deptParameter,
            choices: [{ value: "café", label: "Café" }],
        }

        expect(initialValues([accented], { Dept: "cafe" })).toStrictEqual({ Dept: ["cafe"] })
        expect(initialValues([accented], { Dept: "CAFÉ" })).toStrictEqual({ Dept: ["café"] })
    })

    it("does not match a sharp s to \"ss\" by case, since JavaScript's uppercasing of one but not the other does not reflect the server's", () => {
        expect.hasAssertions()
        const sharpS = {
            ...deptParameter,
            choices: [{ value: "straße", label: "Straße" }],
        }

        expect(initialValues([sharpS], { Dept: "strasse" })).toStrictEqual({ Dept: ["strasse"] })
    })

    it("does not match two strings by case just because they are the same length and uppercase the same way", () => {
        expect.hasAssertions()
        const sharpS = {
            ...deptParameter,
            choices: [{ value: "ßs", label: "ßs" }],
        }

        expect(initialValues([sharpS], { Dept: "sß" })).toStrictEqual({ Dept: ["sß"] })
    })

    it("does not match a Turkish dotless i to \"I\" by case, since the server's ordinal comparison doesn't either", () => {
        expect.hasAssertions()
        const dotlessI = {
            ...deptParameter,
            choices: [{ value: "I", label: "I" }],
        }

        expect(initialValues([dotlessI], { Dept: "ı" })).toStrictEqual({ Dept: ["ı"] })
    })

    it("does not match a long s to \"S\" by case, since the server's ordinal comparison doesn't either", () => {
        expect.hasAssertions()
        const longS = {
            ...deptParameter,
            choices: [{ value: "S", label: "S" }],
        }

        expect(initialValues([longS], { Dept: "ſ" })).toStrictEqual({ Dept: ["ſ"] })
    })

    it("does not match a small lambda with stroke to its capital by case, since the server's ordinal comparison doesn't either", () => {
        expect.hasAssertions()
        const lambdaWithStroke = {
            ...deptParameter,
            choices: [{ value: "Ƛ", label: "Ƛ" }],
        }

        expect(initialValues([lambdaWithStroke], { Dept: "ƛ" })).toStrictEqual({ Dept: ["ƛ"] })
    })

    it("does not fold the micro sign into matching a Greek capital mu, leaving an ambiguous token unmatched", () => {
        expect.hasAssertions()
        const greekMu = {
            ...deptParameter,
            choices: [
                { value: "Μ", label: "Capital mu" },
                { value: "μ", label: "Lowercase mu" },
            ],
        }

        expect(initialValues([greekMu], { Dept: "µ" })).toStrictEqual({ Dept: ["µ"] })
    })

    it("stays ambiguous even when only one character of the token needs a non-Latin-1 fold", () => {
        expect.hasAssertions()
        const greekMu = {
            ...deptParameter,
            choices: [
                { value: "Aµ", label: "A, micro sign" },
                { value: "AΜ", label: "A, Greek capital mu" },
            ],
        }

        expect(initialValues([greekMu], { Dept: "aµ" })).toStrictEqual({ Dept: ["aµ"] })
    })

    it("stays ambiguous when an ordinary Greek letter pair folds alongside an ASCII case difference", () => {
        expect.hasAssertions()
        const greekPi = {
            ...deptParameter,
            choices: [
                { value: "AΠ", label: "A, Greek capital pi" },
                { value: "Aπ", label: "A, Greek lowercase pi" },
            ],
        }

        expect(initialValues([greekPi], { Dept: "aΠ" })).toStrictEqual({ Dept: ["aΠ"] })
    })

    it("stays ambiguous between two Greek letters whose case fold expands to the same several characters", () => {
        expect.hasAssertions()
        const greekIotaSubscript = {
            ...deptParameter,
            choices: [
                { value: "Aᾀ", label: "A, lowercase alpha with iota subscript" },
                { value: "Aᾈ", label: "A, capital alpha with iota adscript" },
            ],
        }

        expect(initialValues([greekIotaSubscript], { Dept: "aᾀ" })).toStrictEqual({ Dept: ["aᾀ"] })
    })

    it("does not match two different ligatures by case just because they expand to the same letters", () => {
        expect.hasAssertions()
        const stLigature = {
            ...deptParameter,
            choices: [{ value: "ﬆ", label: "st ligature" }],
        }

        expect(initialValues([stLigature], { Dept: "ﬅ" })).toStrictEqual({ Dept: ["ﬅ"] })
    })

    it("stays ambiguous for another member of the Greek iota-subscript family, not just the one tested directly", () => {
        expect.hasAssertions()
        const greekIotaSubscript = {
            ...deptParameter,
            choices: [
                { value: "Aᾁ", label: "A, lowercase alpha with dasia and iota subscript" },
                { value: "Aᾉ", label: "A, capital alpha with dasia and iota adscript" },
            ],
        }

        expect(initialValues([greekIotaSubscript], { Dept: "aᾁ" })).toStrictEqual({ Dept: ["aᾁ"] })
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
