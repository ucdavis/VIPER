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

/** The last ASCII code point; every character of value must be at or below it. */
const MAX_ASCII_CODE_POINT = 127

function isAscii(value: string): boolean {
    return Array.from(value).every((ch) => (ch.codePointAt(0) ?? 0) <= MAX_ASCII_CODE_POINT)
}

/**
 * Whether a and b are equal the way .NET's StringComparer.OrdinalIgnoreCase treats them. Limited
 * to ASCII: beyond it, JavaScript's toUpperCase() and .NET's ordinal comparison draw on different
 * Unicode casing data and can disagree (confirmed divergences include the Turkish dotless "ı", the
 * long "ſ", and - on Windows, though not on the Linux runtime this project deploys to - the small
 * Latin letter lambda with stroke "ƛ"). This function only decides which choice the form
 * pre-selects for display; ReportParameterBinder.ChoiceLookup on the server makes the real
 * decision independently, from the value the client actually sends. A token this leaves unmatched
 * is passed through unchanged for the server to resolve, which is always safe. Matching two values
 * the server would keep distinct is not: canonicalChoiceValue would rewrite the token to the
 * wrong choice's exact value, and the server would then accept that wrong value as an exact
 * match, with no way to recover what the token actually asked for. Restricting to ASCII, where the
 * two engines' uppercasing never disagrees, avoids needing to track every such divergence by hand.
 */
function ordinalIgnoreCaseEquals(a: string, b: string): boolean {
    return isAscii(a) && isAscii(b) && a.toUpperCase() === b.toUpperCase()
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
