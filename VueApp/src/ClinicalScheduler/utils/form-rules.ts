/** Quasar rule: 0 and false count as filled in, blank text does not */
const required = (v: unknown) => (typeof v === "string" ? v.trim() !== "" : v !== null && v !== undefined) || "Required"

export { required }
