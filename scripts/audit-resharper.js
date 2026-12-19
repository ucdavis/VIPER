#!/usr/bin/env node

// Whole-solution ReSharper inspectcode scan via the dotnet local tool.
// Reports to ./inspect-report/ (html + sarif).
// Build artifacts isolated under .artifacts-resharper/ so the dev server's
// locked Viper.exe doesn't collide with inspectcode's build step.
// --without-tests leaves the test project out, so code only tests use is
// reported as unused; it writes inspect-no-tests.* instead.
// --commit=<sha> scans that commit in a temporary worktree, with this checkout's
// tools and severities; it adds -base to the report name.
// For CI regression detection see scripts/audit-resharper-regression.js.

import fs from "node:fs"
import os from "node:os"
import path from "node:path"
import { spawnSync } from "node:child_process"
import { parseArgs } from "node:util"
import { runOrExit } from "./lib/run-or-exit.js"

const { env } = process

const PROJECT_ROOT = path.join(import.meta.dirname, "..")
const OUT_DIR = path.join(PROJECT_ROOT, "inspect-report")

// On Windows, jb inspectcode autodetects MSBuild and picks SSMS's MSBuild
// toolset 18.0 over the .NET SDK MSBuild (verified on a machine with SSMS
// 22 installed: workload SDK references like
// Microsoft.NET.SDK.WorkloadAutoImportPropsLocator fail to resolve under
// the SSMS toolset). Force the dotnet SDK MSBuild to avoid this.
function findDotnetSdkMsbuild() {
    const candidateRoots = [
        env.DOTNET_ROOT && path.join(env.DOTNET_ROOT, "sdk"),
        path.join("C:", "Program Files", "dotnet", "sdk"),
        path.join("C:", "Program Files (x86)", "dotnet", "sdk"),
    ].filter(Boolean)
    for (const sdkRoot of candidateRoots) {
        if (fs.existsSync(sdkRoot)) {
            const versions = fs
                .readdirSync(sdkRoot, { withFileTypes: true })
                .filter((d) => d.isDirectory() && /^\d+\.\d+\.\d+/.test(d.name))
                .map((d) => d.name)
                .toSorted((a, b) => b.localeCompare(a, undefined, { numeric: true }))
            for (const version of versions) {
                const dll = path.join(sdkRoot, version, "MSBuild.dll")
                if (fs.existsSync(dll)) {
                    return { dll, version }
                }
            }
        }
    }
    return null
}

// Check out a commit into a temporary worktree that is removed on exit.
function checkOut(commit) {
    const checkout = fs.mkdtempSync(path.join(os.tmpdir(), "viper-base-"))
    let added = false
    // Best effort, without runOrExit: exiting again inside an exit handler would skip later cleanup
    process.on("exit", () => {
        if (added) {
            spawnSync("git", ["worktree", "remove", "--force", checkout], { cwd: PROJECT_ROOT, windowsHide: true })
        }
        fs.rmSync(checkout, { recursive: true, force: true })
    })
    runOrExit("git", ["worktree", "add", "--detach", checkout, commit], { cwd: PROJECT_ROOT })
    added = true
    // Same severities on both sides, or a settings change would look like new findings
    fs.copyFileSync(path.join(PROJECT_ROOT, "Viper.sln.DotSettings"), path.join(checkout, "Viper.sln.DotSettings"))
    runOrExit("dotnet", ["restore", path.join(checkout, "Viper.sln")], { cwd: PROJECT_ROOT, stdio: "inherit" })
    return checkout
}

// A solution copy without the test project. inspectcode reads severities from
// the .DotSettings file named after the solution, so that is copied too.
function createNoTestsSolution(root) {
    const sln = path.join(root, "Viper.NoTests.sln")
    const settings = `${sln}.DotSettings`
    process.on("exit", () => {
        fs.rmSync(sln, { force: true })
        fs.rmSync(settings, { force: true })
    })
    fs.copyFileSync(path.join(root, "Viper.sln"), sln)
    fs.copyFileSync(path.join(root, "Viper.sln.DotSettings"), settings)
    const testProject = path.join(root, "test", "Viper.test.csproj")
    runOrExit("dotnet", ["sln", sln, "remove", testProject], { cwd: PROJECT_ROOT, stdio: "inherit" })
    return sln
}

function runInspectCode(sln, format, outFile) {
    const args = [
        "tool",
        "run",
        "jb",
        "inspectcode",
        sln,
        `--output=${outFile}`,
        `--format=${format}`,
        "--severity=WARNING",
        // Keep build artifacts out of web/bin so the dev server's locked
        // Viper.exe does not break the inspectcode build.
        `--properties:UseArtifactsOutput=true`,
        `--properties:ArtifactsPath=${path.join(path.dirname(sln), ".artifacts-resharper")}`,
    ]

    if (process.platform === "win32") {
        const sdk = findDotnetSdkMsbuild()
        if (sdk) {
            args.push(`--toolset-path=${sdk.dll}`, `--dotnetcoresdk=${sdk.version}`)
        }
    }

    console.log(`\n━━━ inspectcode → ${path.relative(PROJECT_ROOT, outFile)} ━━━`)
    // No shell: passing args directly avoids cmd.exe re-splitting them at
    // spaces inside paths like "C:\Program Files\dotnet\sdk\..\MSBuild.dll".
    runOrExit("dotnet", args, { cwd: PROJECT_ROOT, stdio: "inherit" })
}

const { values } = parseArgs({
    options: {
        // Sarif, html or both. The gates only need SARIF; skipping HTML roughly
        // halves scan time.
        format: { type: "string", default: "both" },
        "without-tests": { type: "boolean", default: false },
        commit: { type: "string" },
    },
})
const reportName = `inspect${values["without-tests"] ? "-no-tests" : ""}${values.commit ? "-base" : ""}`

fs.mkdirSync(OUT_DIR, { recursive: true })

const root = values.commit ? checkOut(values.commit) : PROJECT_ROOT
const solution = values["without-tests"] ? createNoTestsSolution(root) : path.join(root, "Viper.sln")

// SARIF for parseable CI consumption, HTML for human review.
if (values.format !== "html") {
    runInspectCode(solution, "Sarif", path.join(OUT_DIR, `${reportName}.sarif`))
}
if (values.format !== "sarif") {
    runInspectCode(solution, "Html", path.join(OUT_DIR, `${reportName}.html`))
}

console.log(`\n✅ Reports written to ${path.relative(PROJECT_ROOT, OUT_DIR)}/`)
