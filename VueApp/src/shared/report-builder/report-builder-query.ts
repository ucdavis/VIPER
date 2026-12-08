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
 * Case pairs outside Latin-1 that have been checked, character by character, against a real .NET
 * runtime's StringComparer.OrdinalIgnoreCase, each mapped to one representative member. Unicode's
 * own uppercase mapping (which JavaScript's toUpperCase() follows) isn't a safe guide here: it
 * disagrees with .NET's ordinal comparison for some characters (the Turkish dotless "ı" and the
 * long "ſ" below are confirmed examples) with no general rule predicting which, so a character
 * missing from this map is simply left unfolded by canonicalFold rather than guessed at. The
 * micro sign "µ", the Greek capital "Μ" and the Greek lowercase "μ" are confirmed to all three be
 * mutually equal under .NET's comparison, so a token built from any one of them can still turn
 * out ambiguous between choices spelled with the other two.
 */
const VERIFIED_NON_LATIN_1_FOLDS = new Map<string, string>([
    ["µ", "Μ"],
    ["Μ", "Μ"],
    ["μ", "Μ"],
])

/**
 * Checked against .NET 10's actual casing table (OrdinalCasing.Icu.cs): within Latin-1 (ASCII and
 * the Latin-1 Supplement, U+0000-U+00FF) its mapping agrees with JavaScript's toUpperCase(), with
 * "ß" as the sole exception, already caught below by the single-character check. Past U+00FF,
 * .NET loads its casing table per Unicode block from ICU, and it sometimes deliberately doesn't
 * fold a character that JavaScript's toUpperCase() does, with no rule that predicts which; only
 * VERIFIED_NON_LATIN_1_FOLDS's confirmed pairs are folded there, and anything else past U+00FF is
 * left as is. The same restriction applies to a Latin-1 character whose own fold target lands
 * past U+00FF ("µ" uppercases to the Greek letter "Μ"): unless that pair is itself verified, it's
 * left unfolded too, so it can't exactly match a choice spelled with the Greek capital while
 * missing that a choice spelled with the Greek lowercase form was just as ambiguous a match.
 */
const LATIN_1_MAX_CODE_POINT = 0xff

function canonicalFold(ch: string): string {
    const verified = VERIFIED_NON_LATIN_1_FOLDS.get(ch)
    if (verified) {
        return verified
    }
    if (ch.codePointAt(0)! > LATIN_1_MAX_CODE_POINT) {
        return ch
    }
    const upper = ch.toUpperCase()
    const upperChars = Array.from(upper)
    return upperChars.length === 1 && upperChars[0].codePointAt(0)! <= LATIN_1_MAX_CODE_POINT ? upper : ch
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
