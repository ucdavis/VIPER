/**
 * Warnings for visiting student entries that are unusual but possible, from what the page already holds.
 */
import type { ExternalStudent, ExternalStudentSettings, PersonOption, Visitor } from "../types/visiting-types"

type Name = Pick<ExternalStudentSettings, "firstName" | "lastName">

const UC_DAVIS_EMAIL = /^[^@\s]+@ucdavis\.edu$/iu

const key = (text: string) => text.trim().toLowerCase()

/** Whether a "Last, First Middle" name is this student's */
function isNamed(fullName: string, { firstName, lastName }: Name) {
    const [last = "", first = ""] = fullName.split(",").map((part) => key(part))
    return key(firstName) !== "" && last === key(lastName) && `${first} `.startsWith(`${key(firstName)} `)
}

function externalWarnings(
    form: Name & { email: string },
    listed: { externals: ExternalStudent[]; visitors: Visitor[] },
    isEdit: boolean,
) {
    const warnings: string[] = []
    const email = key(form.email)
    if (UC_DAVIS_EMAIL.test(email)) {
        warnings.push(
            `This is a UC Davis address. If they have VIPER access, ${isEdit ? "promote them" : "add them as a visitor"} instead.`,
        )
    }
    const sameEmail = listed.externals.find((s) => email !== "" && key(s.email) === email)
    const sameName = listed.externals.find(
        (s) => key(s.firstName) === key(form.firstName) && key(s.lastName) === key(form.lastName),
    )
    if (sameEmail) {
        warnings.push(`${sameEmail.lastName}, ${sameEmail.firstName} is already listed with this email.`)
    } else if (sameName) {
        warnings.push(`${sameName.lastName}, ${sameName.firstName} is already listed with a different email.`)
    }
    const visitor = listed.visitors.find((v) => isNamed(v.fullName, form))
    if (visitor) {
        warnings.push(`${visitor.fullName} is already a visitor this year.`)
    }
    return warnings
}

/** A visitor being added who is still listed without access, so adding would leave their schedule behind */
function visitorWarnings(fullName: string, externals: ExternalStudent[]) {
    return externals.some((s) => s.mothraId === null && isNamed(fullName, s))
        ? [`${fullName} is listed under No TAF yet. Promote them there so their schedule moves too.`]
        : []
}

/** Who a campus email belongs to, compared with the student being promoted. Null person means no one. */
function promoteCheck(person: PersonOption | null, student: Name) {
    if (!person) {
        return { type: "warning" as const, message: "No one in VIPER has this email." }
    }
    return isNamed(person.fullName, student)
        ? { type: "info" as const, message: `Matches ${person.fullName}.` }
        : {
              type: "warning" as const,
              message: `This email belongs to ${person.fullName}, not ${student.firstName} ${student.lastName}.`,
          }
}

export { UC_DAVIS_EMAIL, externalWarnings, visitorWarnings, promoteCheck }
