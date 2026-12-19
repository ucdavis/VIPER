// Shared by the ReSharper gates: reading and printing inspectcode findings.

import fs from "node:fs"

// Cap how many findings we print per rule before summarising the rest.
const MAX_FINDINGS_PER_RULE = 5

// SARIF artifactLocation URIs use forward slashes and are repo-relative; git
// diff emits forward slashes too, so a direct case-sensitive compare suffices
// on Linux/macOS. On Windows match case-insensitively.
function normalizeUri(uri) {
    let s = uri.replaceAll("\\", "/")
    if (s.startsWith("./")) {
        s = s.slice(2)
    }
    if (process.platform === "win32") {
        s = s.toLowerCase()
    }
    return s
}

// SARIF URIs are percent-encoded (a space is %20); git paths are not.
function decodeUri(uri) {
    try {
        return decodeURIComponent(uri)
    } catch {
        return uri
    }
}

function readFindings(sarifPath) {
    const sarif = JSON.parse(fs.readFileSync(sarifPath, "utf8"))
    return (sarif.runs?.[0]?.results ?? []).flatMap((result) =>
        (result.locations ?? [])
            .map(({ physicalLocation }) => ({
                file: physicalLocation?.artifactLocation?.uri && decodeUri(physicalLocation.artifactLocation.uri),
                line: physicalLocation?.region?.startLine,
                ruleId: result.ruleId ?? "?",
                message: result.message?.text ?? "",
            }))
            .filter(({ file, line }) => file && line),
    )
}

function printFindings(findings, limit = MAX_FINDINGS_PER_RULE) {
    for (const [ruleId, items] of Map.groupBy(findings, (finding) => finding.ruleId)) {
        console.error(`  ${ruleId} (${items.length})`)
        for (const { file, line, message } of items.slice(0, limit)) {
            console.error(`    ${file}:${line}  ${message}`)
        }
        if (items.length > limit) {
            console.error(`    ... and ${items.length - limit} more`)
        }
    }
}

export { normalizeUri, printFindings, readFindings }
