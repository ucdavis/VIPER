#!/usr/bin/env node

// Whole-solution ReSharper inspectcode scan via the dotnet local tool.
// Reports to ./inspect-report/ (html + sarif).
// Build artifacts isolated under .artifacts-resharper/ so the dev server's
// locked Viper.exe doesn't collide with inspectcode's build step.
// --without-tests leaves the test project out, so code only tests use is
// reported as unused; it writes inspect-no-tests.* instead.
// For CI regression detection see scripts/audit-resharper-regression.js.

import fs from "node:fs"
import path from "node:path"
import { spawnSync } from "node:child_process"

const { env } = process

const PROJECT_ROOT = path.join(import.meta.dirname, "..")
const OUT_DIR = path.join(PROJECT_ROOT, "inspect-report")
const ARTIFACTS_DIR = path.join(PROJECT_ROOT, ".artifacts-resharper")
const SLN = path.join(PROJECT_ROOT, "Viper.sln")
const NO_TESTS_SLN = path.join(PROJECT_ROOT, "Viper.NoTests.sln")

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

// A solution copy without the test project. inspectcode reads severities from
// the .DotSettings file named after the solution, so that is copied too.
function createNoTestsSolution() {
    const settings = `${NO_TESTS_SLN}.DotSettings`
    process.on("exit", () => {
        fs.rmSync(NO_TESTS_SLN, { force: true })
        fs.rmSync(settings, { force: true })
    })
    fs.copyFileSync(SLN, NO_TESTS_SLN)
    fs.copyFileSync(`${SLN}.DotSettings`, settings)
    const result = spawnSync("dotnet", ["sln", NO_TESTS_SLN, "remove", path.join("test", "Viper.test.csproj")], {
        cwd: PROJECT_ROOT,
        stdio: "inherit",
        windowsHide: true,
    })
    if (result.error || result.status !== 0) {
        const reason = result.error?.message ?? `exit ${result.status}`
        console.error(`❌ Could not remove the test project: ${reason}`)
        process.exit(1)
    }
    return NO_TESTS_SLN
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
        `--properties:ArtifactsPath=${ARTIFACTS_DIR}`,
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
    const result = spawnSync("dotnet", args, {
        cwd: PROJECT_ROOT,
        stdio: "inherit",
        windowsHide: true,
    })
    if (result.error || result.status !== 0) {
        const reason = result.error?.message ?? `exit ${result.status}`
        console.error(`❌ inspectcode failed: ${reason}`)
        process.exit(1)
    }
}

// --format=sarif|html|both (default: both). The regression gate only needs
// SARIF; skipping HTML roughly halves CI scan time.
function parseFormat(argv) {
    for (const arg of argv) {
        const m = arg.match(/^--format=(?<value>sarif|html|both)$/i)
        if (m?.groups) {
            return m.groups.value.toLowerCase()
        }
    }
    return "both"
}

const format = parseFormat(process.argv.slice(2))
const withoutTests = process.argv.includes("--without-tests")
const reportName = withoutTests ? "inspect-no-tests" : "inspect"

fs.mkdirSync(OUT_DIR, { recursive: true })

const sln = withoutTests ? createNoTestsSolution() : SLN

// SARIF for parseable CI consumption, HTML for human review.
if (format === "sarif" || format === "both") {
    runInspectCode(sln, "Sarif", path.join(OUT_DIR, `${reportName}.sarif`))
}
if (format === "html" || format === "both") {
    runInspectCode(sln, "Html", path.join(OUT_DIR, `${reportName}.html`))
}

console.log(`\n✅ Reports written to ${path.relative(PROJECT_ROOT, OUT_DIR)}/`)
