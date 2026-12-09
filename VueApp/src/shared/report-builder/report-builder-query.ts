import type { LocationQuery, LocationQueryRaw } from "vue-router"
import type {
    ReportChoice,
    ReportParameterValue,
    ReportParameterValues,
    ReportViewerParameter,
} from "./report-builder-types"

/**
 * Moves parameter values between the form, the URL query and the run request, so a report page
 * can be bookmarked or shared with its parameters filled in.
 */

type QueryValue = LocationQuery[string]

// A bare `?Name=` in the URL: vue-router reads a key with no value as "", distinct from the key
// being absent entirely (undefined). Used to mark a field the viewer deliberately cleared away
// from its own configured default, so restoring the URL doesn't put that default back.
const CLEARED = ""

function queryStrings(value: QueryValue | undefined): string[] {
    const list = Array.isArray(value) ? value : [value]
    return list.filter((item): item is string => typeof item === "string" && item !== "")
}

/** True for a value the user hasn't filled in; such values are left out of queries and requests. */
function isEmptyValue(value: ReportParameterValue | undefined): boolean {
    return value === null || value === undefined || value === "" || (Array.isArray(value) && value.length === 0)
}

/**
 * Whether a and b are equal the way .NET's StringComparer.OrdinalIgnoreCase treats them: a
 * one-code-point-for-one-code-point case fold, never JavaScript's full Unicode uppercasing, which
 * can expand a single character ("ß".toUpperCase() is the two characters "SS"). Comparing by
 * total length alone isn't enough to rule that out: "sß" and "ßs" are both length 2 and both
 * uppercase to "SSS", yet .NET treats them as different, since it never folds "ß" to anything
 * else. A character whose own uppercase form isn't a single character is left unfolded, so it can
 * only match itself.
 */
function ordinalIgnoreCaseEquals(a: string, b: string): boolean {
    const aChars = Array.from(a)
    const bChars = Array.from(b)
    return aChars.length === bChars.length && aChars.every((ch, i) => canonicalFold(ch) === canonicalFold(bChars[i]))
}

/**
 * Checked, character by character, against a real .NET runtime's StringComparer.OrdinalIgnoreCase:
 * for ordinary letters across Latin-1, Greek, Cyrillic and Armenian (confirmed, among others, for
 * both the micro sign "µ" / Greek "Μ"/"μ" and the Greek "Π"/"π" pairs) that each uppercase to a
 * single character, JavaScript's toUpperCase() agrees with .NET's ordinal comparison. Only a
 * small, specific set of such single-character folds are known to diverge outright: the Turkish
 * dotless "ı", which JavaScript folds to the ASCII "I" but .NET's ordinal comparison does not, and
 * the long "ſ", which JavaScript folds to "S" but .NET does not. Confirming a divergence like this
 * needs the same runtime and globalization backend production runs on: .NET's ordinal comparison
 * can disagree with itself between Windows (NLS) and Linux (ICU) for a letter recently added to
 * Unicode, as the small Latin letter lambda with stroke "ƛ"/"Ƛ" (added in Unicode 14.0) turned out
 * to — verifying it only on a Windows machine wrongly suggested a divergence that Linux's newer
 * ICU data doesn't have. Add a character here only once a divergence like that is confirmed
 * against the Linux .NET runtime this project tests and deploys on; don't add one on a guess.
 */
const CHARACTERS_WHERE_JAVASCRIPT_AND_DOTNET_DIVERGE = new Set(["ı", "ſ"])

/**
 * Equivalence classes for a character whose own uppercase fold expands to more than one
 * character, confirmed against a real .NET runtime; a shared expansion under JavaScript's
 * toUpperCase() is NOT by itself reliable evidence that .NET's ordinal comparison treats two such
 * characters as equal. "ᾀ" (Greek lowercase alpha with iota subscript) and its capital "ᾈ" both
 * expand to "ἈΙ" and ARE confirmed equal under .NET, but "ﬅ" (the "st" ligature with a long s) and
 * "ﬆ" (the plain "st" ligature) both expand to "ST" and are confirmed DISTINCT under .NET, the
 * same way German "ß" expands to "SS" and matches nothing else either. Rather than list such pairs
 * one at a time as each is found, every member of Greek Extended's iota-subscript/adscript family
 * — each precomposed lowercase alpha, eta or omega with iota subscript, paired with its capital
 * with iota adscript — is confirmed here at once, all 27 pairs across U+1F80-U+1FAF (with
 * breathing marks) and U+1FB3/U+1FBC, U+1FC3/U+1FCC, U+1FF3/U+1FFC (plain). A multi-character
 * expansion missing from this map is simply left unfolded by canonicalFold.
 */
const GREEK_IOTA_SUBSCRIPT_PAIRS: ReadonlyArray<readonly [string, string]> = [
    ["ᾀ", "ᾈ"],
    ["ᾐ", "ᾘ"],
    ["ᾠ", "ᾨ"],
    ["ᾁ", "ᾉ"],
    ["ᾑ", "ᾙ"],
    ["ᾡ", "ᾩ"],
    ["ᾂ", "ᾊ"],
    ["ᾒ", "ᾚ"],
    ["ᾢ", "ᾪ"],
    ["ᾃ", "ᾋ"],
    ["ᾓ", "ᾛ"],
    ["ᾣ", "ᾫ"],
    ["ᾄ", "ᾌ"],
    ["ᾔ", "ᾜ"],
    ["ᾤ", "ᾬ"],
    ["ᾅ", "ᾍ"],
    ["ᾕ", "ᾝ"],
    ["ᾥ", "ᾭ"],
    ["ᾆ", "ᾎ"],
    ["ᾖ", "ᾞ"],
    ["ᾦ", "ᾮ"],
    ["ᾇ", "ᾏ"],
    ["ᾗ", "ᾟ"],
    ["ᾧ", "ᾯ"],
    ["ᾳ", "ᾼ"],
    ["ῃ", "ῌ"],
    ["ῳ", "ῼ"],
]

const VERIFIED_MULTI_CHARACTER_EXPANSION_FOLDS = new Map<string, string>(
    GREEK_IOTA_SUBSCRIPT_PAIRS.flatMap(([lower, upper]) => [
        [lower, upper],
        [upper, upper],
    ]),
)

function canonicalFold(ch: string): string {
    if (CHARACTERS_WHERE_JAVASCRIPT_AND_DOTNET_DIVERGE.has(ch)) {
        return ch
    }
    const upper = ch.toUpperCase()
    if (Array.from(upper).length === 1) {
        return upper
    }
    return VERIFIED_MULTI_CHARACTER_EXPANSION_FOLDS.get(ch) ?? ch
}

/**
 * A token resolved to the matching choice's own value: an exact match, or (only when exactly
 * one choice's value differs from the token by case alone) that choice, same as the server's
 * own matching (ReportParameterBinder.ChoiceLookup). An unknown token is returned as is, for the
 * server to reject.
 */
function canonicalChoiceValue(choices: ReportChoice[], token: string): string {
    const exact = choices.find((choice) => choice.value === token)
    if (exact) {
        return exact.value
    }
    const byCase = choices.filter((choice) => ordinalIgnoreCaseEquals(choice.value, token))
    return byCase.length === 1 ? byCase[0].value : token
}

/**
 * A list of strings as the parameter holds it: all of them for multi-choice, otherwise the
 * first. A choice or multi-choice value is canonicalized to the matching choice's own value
 * first (a query, an embedding page or a configured default can give it in another case), so a
 * value the server would accept is also recognized by the form's own choice list.
 */
function toParameterValue(parameter: ReportViewerParameter, values: string[]): ReportParameterValue {
    const resolved =
        parameter.choices === null ? values : values.map((value) => canonicalChoiceValue(parameter.choices!, value))
    if (parameter.type === "MultiChoice") {
        return resolved
    }
    return resolved[0] ?? null
}

/**
 * The form's starting values. Each comes from the first source that has it: the URL query, the
 * values the embedding page passed, then the report's default.
 */
function initialValues(
    parameters: ReportViewerParameter[],
    query: LocationQuery,
    given: Record<string, string | string[]> = {},
): ReportParameterValues {
    return Object.fromEntries(
        parameters.map((parameter) => {
            if (query[parameter.name] === CLEARED) {
                // Explicitly cleared when the URL was bookmarked: restore it cleared too, rather
                // than falling through to the embedding page's value or the configured default,
                // which an absent key would otherwise be indistinguishable from.
                return [parameter.name, toParameterValue(parameter, [])]
            }
            const fromQuery = queryStrings(query[parameter.name])
            const fromGiven = queryStrings(given[parameter.name])
            const fromDefault = parameter.defaultValue === null ? [] : [parameter.defaultValue]
            const first = [fromQuery, fromGiven, fromDefault].find((values) => values.length > 0) ?? []
            return [parameter.name, toParameterValue(parameter, first)]
        }),
    )
}

/** True when every required parameter has a value, so the report can run without the user. */
function hasRequiredValues(parameters: ReportViewerParameter[], values: ReportParameterValues): boolean {
    return parameters.every((parameter) => !parameter.required || !isEmptyValue(values[parameter.name]))
}

/**
 * Every parameter's value as a list, empty for one the form has no value for. Sent for every
 * parameter, not only the filled-in ones: the binder applies a parameter's own default only when
 * its key is missing entirely, so a field the viewer deliberately cleared (sent here as `[]`)
 * stays cleared instead of having that default silently reapplied.
 */
function toRequestValue(value: ReportParameterValue | undefined): string[] {
    if (isEmptyValue(value)) {
        return []
    }
    return Array.isArray(value) ? value : [String(value)]
}

function toRequestParameters(
    parameters: ReportViewerParameter[],
    values: ReportParameterValues,
): Record<string, string[]> {
    return Object.fromEntries(parameters.map((parameter) => [parameter.name, toRequestValue(values[parameter.name])]))
}

/**
 * The filled-in values as query parameters; lists repeat the key. A parameter with nothing to
 * show is left out, unless it has a configured default: there, an explicit marker records that
 * the viewer cleared it, or a bookmarked reload would put that default back (initialValues()).
 */
function toQuery(parameters: ReportViewerParameter[], values: ReportParameterValues): LocationQueryRaw {
    const requestValues = toRequestParameters(parameters, values)
    return Object.fromEntries(
        parameters.flatMap((parameter): [string, QueryValue][] => {
            const list = requestValues[parameter.name]
            if (list.length > 0) {
                return [[parameter.name, list.length === 1 ? list[0] : list]]
            }
            return parameter.defaultValue === null ? [] : [[parameter.name, CLEARED]]
        }),
    )
}

export { hasRequiredValues, initialValues, isEmptyValue, toQuery, toRequestParameters }
