import { sameText } from "./same-text"
import type { EmailTemplateSettings } from "../types/management-types"

// The tokens ColdFusion's external.cfc getEmailArguments replaces, ignoring case
const MERGE_FIELDS = [
    { token: "%student%", meaning: "Student name" },
    { token: "%name%", meaning: "Evaluator name" },
    { token: "%rotation%", meaning: "Rotation" },
    { token: "%daterange%", meaning: "Rotation dates" },
    { token: "%date%", meaning: "Today's date" },
    { token: "%url%", meaning: "Link to the evaluation form" },
    { token: "%practiceName%", meaning: "Practice name" },
    { token: "%practiceEditUrl%", meaning: "Link for the practice to update its details" },
]
const KNOWN_TOKENS = new Set(MERGE_FIELDS.map((f) => f.token.toLowerCase()))

/** Things worth a second look that do not stop a save */
function templateWarnings(template: EmailTemplateSettings, otherLabels: string[]): string[] {
    const warnings: string[] = []
    const label = template.label.trim()
    if (otherLabels.some((other) => sameText(label, other))) {
        warnings.push(`Another template is already named ${label}.`)
    }
    const from = template.fromEmail.trim()
    if (from.includes("@") && !/[@.]ucdavis\.edu$/iu.test(from)) {
        warnings.push("From email is not a ucdavis.edu address, so it may be marked as spam.")
    }
    const used = new Map((template.text.match(/%[a-z]\w*%/giu) ?? []).map((t) => [t.toLowerCase(), t]))
    for (const [key, token] of used) {
        if (!KNOWN_TOKENS.has(key)) {
            warnings.push(`${token} is not a merge field, so it will be sent as typed.`)
        }
    }
    if (template.isDefault && template.text.trim() && !used.has("%url%")) {
        warnings.push("Evaluation emails need %url%, the link to the evaluation form.")
    }
    // Only evaluation requests create the link
    if (template.externshipLetter && used.has("%url%")) {
        warnings.push("Welcome letters do not fill in %url%.")
    }
    return warnings
}

/** Plain text for the HTML editor: special characters escaped and line breaks as <br> */
function plainTextToHtml(text: string): string {
    return text.replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;").replaceAll(/\r?\n/gu, "<br>")
}

/** The text an HTML body shows, to tell an empty editor from a written one */
function htmlText(html: string): string {
    return new DOMParser().parseFromString(html, "text/html").body.textContent ?? ""
}

export { htmlText, MERGE_FIELDS, plainTextToHtml, templateWarnings }
