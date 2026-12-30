import { whole } from "../utils/form-rules"
import { sameText } from "../utils/same-text"

describe("whole number rule", () => {
    it.each([null, undefined, "", 1, 99])("accepts %s", (value) => {
        expect(whole(99, 1)(value)).toBeTruthy()
        expect(whole(99, 1)(value)).not.toBeTypeOf("string")
    })

    it.each([0, 100, 1.5, "x"])("rejects %s", (value) => {
        expect(whole(99, 1)(value)).toBe("Whole number, 1 to 99")
    })
})

describe("matching names", () => {
    it("ignores case and outer spaces, and never matches blanks", () => {
        expect(sameText(" Surgery", "surgery ")).toBeTruthy()
        expect(sameText("Surgery", null)).toBeFalsy()
        expect(sameText(" ", "")).toBeFalsy()
        expect(sameText(null, null)).toBeFalsy()
    })
})
