import { spawnSync } from "node:child_process"

// Run a command and return its stdout; on failure, report it and exit.
function runOrExit(command, args, options = {}) {
    const result = spawnSync(command, args, { encoding: "utf8", windowsHide: true, ...options })
    if (result.error || result.status !== 0) {
        const reason = result.error?.message ?? (result.stderr || `exit ${result.status}`)
        console.error(`❌ ${command} ${args[0]} failed: ${reason}`)
        process.exit(1)
    }
    return result.stdout
}

export { runOrExit }
