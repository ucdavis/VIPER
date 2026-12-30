/** Quasar rule: 0 and false count as filled in, blank text does not */
const required = (v: unknown) => (typeof v === "string" ? v.trim() !== "" : v !== null && v !== undefined) || "Required"

/** Quasar rule: a whole number in the range. A blank passes, so add `required` where one is not allowed */
const whole =
    (max: number, min = 0) =>
    (v: unknown) =>
        v === null ||
        v === undefined ||
        v === "" ||
        (typeof v === "number" && Number.isInteger(v) && v >= min && v <= max) ||
        `Whole number, ${min} to ${max}`

export { required, whole }
