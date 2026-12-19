#!/usr/bin/env node

// PR gate for unused C# code.
//
// Scans this checkout and the commit it branched from, both without the test
// project, and fails on unused types and members that only this checkout has.
// Scans both again with the test project to do the same for code under test/.
// Unlike audit-resharper-regression.js it does not look at changed lines, so it
// also catches existing code whose last production use was removed.
//
// Usage:
//   node scripts/audit-dead-code.js [--base origin/main] [--skip-scan]
//
// --skip-scan reuses the four SARIF files in inspect-report/ from an earlier run.

import path from "node:path"
import { spawnSync } from "node:child_process"
import { parseArgs } from "node:util"
import { normalizeUri, printFindings, readFindings } from "./lib/resharper-findings.js"
import { runOrExit } from "./lib/run-or-exit.js"

const PROJECT_ROOT = path.join(import.meta.dirname, "..")
const REPORT_DIR = path.join(PROJECT_ROOT, "inspect-report")
const UNUSED_CODE_RULES = new Set(["UnusedType.Global", "UnusedMember.Global"])

// Unused-code findings on code that is only used at runtime. ReSharper reports
// every kind of member under one rule id, so these match on the message:
// - properties and constructors: JSON serialization, model binding, EF mapping
// - *Service/*Validator classes: registered by the Scrutor scan in Program.cs,
//   so they count as used only if other production code names them
const RUNTIME_USED_MEMBER = /^(?:Property|Accessor|Constructor) /u
const SCANNED_CLASS = /^Class '(?<name>\w+(?:Service|Validator))' /u

// The scan registers Foo as both IFoo and Foo, so either name counts. The files
// declaring them don't: a service nobody injects is dead even though registered.
function isNamedElsewhere(className, declaringFile, ref) {
    const name = ["-e", `I?${className}`]
    const notCommentLine = ["--and", "--not", "-e", "^[[:space:]]*//.*"]
    const result = spawnSync(
        "git",
        ["grep", "-lwE", ...name, ...notCommentLine, ref ?? "--untracked", "--", "web/*.cs", "web/*.cshtml"],
        { cwd: PROJECT_ROOT, encoding: "utf8", windowsHide: true },
    )
    // Exit code 1 from git grep means nothing matched.
    if (result.error || (result.status !== 0 && result.status !== 1)) {
        const reason = result.error?.message ?? `exit ${result.status}`
        console.error(`❌ git grep failed: ${reason}`)
        process.exit(1)
    }
    return (
        result.stdout
            .split("\n")
            .filter(Boolean)
            // With a ref, git prefixes each path with "<ref>:"
            .map((file) => (ref ? file.slice(ref.length + 1) : file))
            .some(
                (file) =>
                    normalizeUri(file) !== normalizeUri(declaringFile) && path.basename(file) !== `I${className}.cs`,
            )
    )
}

// Looks in the working tree, or in the given commit when ref is set.
function isUsedAtRuntime({ ruleId, message, file }, ref = null) {
    if (ruleId === "UnusedMember.Global") {
        return RUNTIME_USED_MEMBER.test(message)
    }
    const className = ruleId === "UnusedType.Global" && message.match(SCANNED_CLASS)?.groups?.name
    return Boolean(className) && isNamedElsewhere(className, file, ref)
}

function scan(...extraArgs) {
    const script = path.join(import.meta.dirname, "audit-resharper.js")
    runOrExit(process.execPath, [script, "--format=sarif", ...extraArgs], { stdio: "inherit" })
}

// Map<new path, old path> for files this checkout renamed.
function getRenames(commit) {
    const diff = runOrExit(
        "git",
        ["-c", "core.quotePath=false", "diff", "-M", "--diff-filter=R", "--name-status", commit],
        {
            cwd: PROJECT_ROOT,
        },
    )
    return new Map(
        diff
            .split("\n")
            .filter(Boolean)
            .map((line) => line.split("\t"))
            .map(([, oldPath, newPath]) => [normalizeUri(newPath), normalizeUri(oldPath)]),
    )
}

function readUnusedCode(report) {
    return readFindings(path.join(REPORT_DIR, report)).filter(({ ruleId }) => UNUSED_CODE_RULES.has(ruleId))
}

// Findings match by file and symbol, not line, so moving code is not a change.
function keyOf({ file, message }, renames = new Map()) {
    const uri = normalizeUri(file)
    return `${renames.get(uri) ?? uri}|${message.replace(" (except inside its declaration)", "")}`
}

// Findings in report that its -base report doesn't have, among those that
// isDead(finding, ref) accepts.
function findNewUnusedCode(report, baseCommit, renames, isDead) {
    const current = Map.groupBy(
        readUnusedCode(`${report}.sarif`).filter((finding) => isDead(finding)),
        (finding) => keyOf(finding, renames),
    )
    const base = Map.groupBy(
        readUnusedCode(`${report}-base.sarif`).filter(
            (finding) => current.has(keyOf(finding)) && isDead(finding, baseCommit),
        ),
        (finding) => keyOf(finding),
    )
    // Overloads share a key, so compare how many there are
    return [...current].flatMap(([key, findings]) => findings.slice(base.get(key)?.length ?? 0))
}

const { values } = parseArgs({
    options: {
        base: { type: "string", default: "origin/main" },
        "skip-scan": { type: "boolean", default: false },
    },
})

const baseCommit = runOrExit("git", ["merge-base", values.base, "HEAD"], { cwd: PROJECT_ROOT }).trim()
if (!values["skip-scan"]) {
    scan("--without-tests")
    scan("--without-tests", `--commit=${baseCommit}`)
    scan()
    scan(`--commit=${baseCommit}`)
}

const renames = getRenames(baseCommit)
const isUnusedInProduction = (finding, ref) => !isUsedAtRuntime(finding, ref)
// The full scan counts uses from tests, so it only decides for code under test/.
// Nothing binds test properties at runtime, so only constructors are skipped there.
const isUnusedTestCode = ({ file, message }) =>
    normalizeUri(file).startsWith("test/") && !message.startsWith("Constructor ")
const added = [
    ...findNewUnusedCode("inspect-no-tests", baseCommit, renames, isUnusedInProduction),
    ...findNewUnusedCode("inspect", baseCommit, renames, isUnusedTestCode),
]
if (added.length === 0) {
    console.log(`✅ No unused C# code that ${values.base} doesn't already have.`)
    process.exit(0)
}

console.error(`\n❌ ${added.length} newly unused C# type(s) or member(s):\n`)
printFindings(added, Infinity)
console.error(
    "\nNothing uses these (outside test/, uses from tests don't count). Remove them, or if they are used at runtime",
)
console.error("in a way ReSharper can't see, mark them with [UsedImplicitly] and say how.")
process.exit(1)
