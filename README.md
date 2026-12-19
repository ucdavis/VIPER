# VIPER2

[![Tests](https://github.com/ucdavis/VIPER/actions/workflows/tests.yml/badge.svg)](https://github.com/ucdavis/VIPER/actions/workflows/tests.yml)
[![Code Quality](https://github.com/ucdavis/VIPER/actions/workflows/code-quality.yml/badge.svg)](https://github.com/ucdavis/VIPER/actions/workflows/code-quality.yml)
[![CodeQL](https://github.com/ucdavis/VIPER/actions/workflows/codeql.yml/badge.svg)](https://github.com/ucdavis/VIPER/actions/workflows/codeql.yml)
[![codecov](https://codecov.io/github/ucdavis/VIPER/graph/badge.svg?token=4Q8KQ3HHUF)](https://codecov.io/github/ucdavis/VIPER)

Clinical, curriculum, and student management application for UC Davis School of Veterinary Medicine.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- [Volta](https://volta.sh/) - Node.js version manager
- [Visual Studio 2026](https://visualstudio.microsoft.com/) or [VS Code](https://code.visualstudio.com/)

### Node.js Setup with Volta (Recommended)

This project uses Node.js 24 LTS. We recommend using [Volta](https://volta.sh/) to manage Node.js versions:

**Install Volta on Windows:**
```sh
winget install Volta.Volta

# After installation, restart your terminal and install Node.js.
volta install node@24
```

## Quick Start

### 1. Setup
```sh
npm install  # Installs Husky hooks and frontend dependencies
```

### 2. Database Setup
Place `awscredentials.xml` in the `web` folder. The app will configure AWS credentials automatically on first run and delete the file.

### 3. Start Application

#### Option 1: Full Development (Recommended)
Start both frontend and backend with hot reload enabled, plus Chrome in debug mode:

```sh
npm run dev
```

- **Frontend**: Vue.js with Vite dev server (https://localhost:5173) + Hot Module Replacement (HMR)
- **Backend**: ASP.NET Core with dotnet watch (https://localhost:7157) + hot reload
- **Browser**: Chrome launches automatically in debug mode on port 9222
- **Proxy**: Backend automatically proxies Vue asset requests to Vite for seamless development
- **Access**: https://localhost:7157 (all apps work through the backend)
- **Debugging**: Chrome can be attached to from VS Code for frontend debugging
- **Best for**: Active development with instant updates and debugging capabilities

`npm run dev` doesn't type-check as you edit, to save memory. Your editor's Vue extension flags type errors in open files, and the pre-commit hook runs a full `vue-tsc` check on every commit. For live type errors across the whole app in a terminal, run `npm run --prefix VueApp type-check:watch` alongside it (it can use close to 1 GB of memory).

Vue Inspector (Ctrl+Shift in the browser, then click a component to open it in your editor) is off by default to save memory. Turn it on with `VITE_INSPECTOR=1` in `.env.local`, then restart `npm run dev` (Vite does not pick up root `.env.local` changes while running).

#### Option 2: Static File Development
For testing production-like behavior or when Vite dev server isn't needed:

```sh
npm run dev:build
```

- **Frontend**: Pre-built Vue.js files served as static assets
- **Backend**: Published to `dist/dev` and run without hot reload
- **Best for**: Testing production builds, debugging static file serving, or CI/CD validation

Use `npm run dev:backend` to start only the .NET backend (https://localhost:7157), after `npm install --prefix VueApp` on a fresh clone so Razor pages have their Vue and Quasar files. Use `npm run dev:stop` to stop services.

### Running Multiple Instances

To run multiple instances of the application simultaneously on the same computer:

1. **Copy the environment template:**
   ```bash
   # Unix/Linux/macOS or Git Bash on Windows
   cp .env.local.example .env.local

   # Windows PowerShell/Command Prompt
   Copy-Item .env.local.example .env.local
   ```

2. **Configure ports for the second instance:**
   Edit `.env.local` and uncomment one of the instance blocks:
   ```env
   # Instance 2
   VITE_PORT=5174
   VITE_HMR_PORT=24679
   ASPNETCORE_HTTPS_PORT=7158
   ASPNETCORE_URLS=https://localhost:7158;http://localhost:5001
   VITE_SERVER_URL=https://localhost:5174
   ```

3. **Start the second instance:**
   Use the commands you would normally use to start the frontend and backend and use one of the urls defined in ASPNETCORE_URLS to access the new instance.

## Development Architecture

### Hot Reload Setup
VIPER2 features a sophisticated development setup with hot reload for both frontend and backend:

**Frontend Hot Reload (Vite HMR)**:
- Changes to `.vue`, `.ts`, `.js` files trigger instant updates without page refresh
- Component state is preserved during updates when possible
- CSS changes are applied instantly

**Backend Hot Reload (.NET Watch)**:
- C# code changes trigger automatic recompilation and server restart
- Most changes apply instantly without restart (hot reload)
- "Rude edits" (method signature changes, new classes) trigger automatic restart
- Configuration optimized to ignore build artifacts and frontend files

**Intelligent Proxying**:
- Backend automatically detects Vue asset requests (`.js`, `.ts`, `.css`, etc.) and proxies them to Vite dev server
- Fallback to static files when Vite server is unavailable
- All requests use `/2/vue/` base path for consistency between development and production
- Vite server URL configurable via `VITE_SERVER_URL` environment variable (default: https://localhost:5173)

### File Watching & Building
- **Frontend**: the Vite dev server hot-reloads changes
- **Backend**: `dotnet watch` skips Roslyn and SonarAnalyzer analyzers (`RunAnalyzersDuringBuild=false`), which cuts a web build from about 25 s to 10 s. Your editor still shows analyzer warnings in open files, and the pre-commit hook and CI run the analyzers in full.

### Path Configuration
- All Vue applications use `/2/vue/` as the base path
- Development and production use identical URL structure
- Vite configuration: `base: '/2/vue/'`
- Backend configuration: Routes rewrite to `/2/vue/src/{app}/index.html`

## Project Structure

- `web/` - ASP.NET Core backend (C#)
  - `Areas/` - Feature-based organization (CTS, Students, etc.)
  - `Program.cs` - Application configuration with Vue.js integration
- `VueApp/` - Vue 3 + TypeScript frontend
  - `src/` - Multi-SPA architecture (one SPA per functional area)
  - `vite.config.ts` - Vite configuration with backend proxy
- `test/` - Unit tests

## AI Agent Tooling (Claude Code)

This repo includes guidance files for AI coding assistants. Read these before
pointing an agent at the codebase:

- `CLAUDE.md` - Primary project instructions: environment rules, architecture,
  database/EF Core conventions, C# and Vue standards, security, and the
  git/branch workflow. This is the source of truth.
- `AGENTS.md` - Entry point for non-Claude agents; defers to `CLAUDE.md`.
- `DESIGN.md` - The VIPER2 design system (UC Davis brand tokens, typography,
  components, accessibility rules). Read before building or changing UI.
- `PRODUCT.md` - Product context: who uses VIPER2 and the design principles.

Per-developer Claude config lives under `.claude/` and is gitignored, so install
the shared plugins yourself via the Claude Code `/plugin` command. The team uses:

- **csharp-lsp** - C# language server, official marketplace (`anthropics/claude-plugins-official`)
- **vue** - Vue 3 skill (`github.com/harlan-zw/vue-ecosystem-skills`)
- **impeccable** - design and UI skill (`github.com/pbakaus/impeccable`)

UI and API testing is driven through the Playwright MCP server (`@playwright/mcp`).
It is not committed to the repo, so add it to your own Claude Code MCP config.

## IDE Setup

### Oxfmt Formatting (Automatic code formatting)

**VS Code:**
1. Install the "oxc" extension (recommended in `.vscode/extensions.json`)
2. Configuration is automatic (uses `.oxfmtrc.json`)

Files auto-format on save with consistent 4-space indentation and project style.

## Debugging

### VS Code Debugging Support

The project includes VS Code launch configurations for debugging both frontend and backend code:

**Frontend Debugging (Chrome):**
1. Start the application with Chrome debugging: `npm run dev`
2. In VS Code, go to Run and Debug (Ctrl+Shift+D)
3. Select "Attach to Chrome" and press F5
4. Chrome will launch automatically in debug mode, and VS Code will attach to it
5. Set breakpoints in your TypeScript/Vue files and debug in VS Code

**Backend Debugging (.NET):**
1. Use "`Attach to .NET Core`" configuration to attach to a running VIPER2 process
2. Use "`.NET Tests (Debug)`" to debug unit tests
3. The debugger will automatically find and attach to the running VIPER2 backend
4. **Note**: "Attach to .NET Core" may fail on the first attempt due to timing - simply try again and it will work

## Common Commands

### Code Quality

- `npm run lint` - Check code style for specified files or directories
- `npm run lint:staged` - Lint only git-staged files
- `npm run precommit` - Run full pre-commit checks manually (lint, test, build verify)

### Auditing (regression detection)

Heavier whole-project scanners that surface dead code, duplication, and C# inspection findings that the per-file linter doesn't catch. Outputs land in gitignored report directories (`.fallow/`, `jscpd-report/`, `inspect-report/`).

**Whole-project scans** — run locally for human review:

- `npm run audit` - Run all whole-project audits (fallow + jscpd + ReSharper); takes several minutes due to the ReSharper scan
- `npm run audit:fallow` - Vue/TS dead code, unused exports, complexity, duplication (`VueApp/`)
- `npm run audit:dupes` - jscpd duplicate-code report across `VueApp/src/` and `web/Areas/`
- `npm run audit:resharper` - ReSharper `inspectcode` whole-solution scan (writes SARIF + HTML to `inspect-report/`); takes several minutes

**Diff-scoped gates** — fail only on *new* findings at touched lines, so pre-existing issues never block:

- `npm run audit:resharper:pr` - C# inspection gate vs `origin/main`. Same gate the `Code Quality` GitHub Actions workflow runs on PRs.
- `npm run audit:dead-code` - Fails on C# types and members that production code no longer uses but did on `main`, including code only tests use, and test code nothing uses. Scans both versions with and without tests, so it runs four scans. Also runs on PRs.
- `npm run audit:resharper-staged` - C# inspection gate vs the git index (`git diff --cached`). Useful as a manual pre-commit check. For fast iteration after one full scan, append `-- --skip-scan` to reuse the existing SARIF: `npm run audit:resharper-staged -- --skip-scan`.

**CI integration** — `.github/workflows/code-quality.yml` runs five gates on PRs, skipping those for a stack the PR does not touch: `fallow-regression` (Vue), `jscpd-regression-csharp`, `jscpd-regression-vue`, `resharper-pr-gate` (C# inspections), and `resharper-dead-code-gate` (newly unused C# code). All five are diff-scoped so existing technical debt doesn't block merges.

### Build Cache

The linter, test, and build verification scripts use caching to avoid redundant rebuilds. If you encounter stale cache issues (e.g., linter showing warnings for already-fixed code), clear the cache:

```sh
npm run clear-cache                        # Clear all build caches
npm run clear-cache && npm run test:backend  # Clear cache and run tests
npm run clear-cache && npm run verify:build  # Clear cache and verify build
```

## Troubleshooting

### Hot Reload Issues

**Frontend not updating**:
- Ensure Vite dev server is running (you should see "vite connected" in browser console)
- Check that you're accessing https://localhost:7157 (not the Vite server directly)
- Try refreshing the browser or restarting `npm run dev`
- Verify Vite server URL matches configuration (default: https://localhost:5173)

**Backend not restarting**:
- Check that `dotnet watch` is running (console shows "dotnet watch" messages)
- Verify no compilation errors in the backend
- Try stopping and restarting `npm run dev:backend`

**Assets not loading (404 errors)**:
- **Option 1 (Vite dev server)**: Check that Vite dev server is running on https://localhost:5173
- **Option 2 (Static files)**: Ensure `npm run dev:build` has been run to build files
- **Path issues**: All Vue apps use `/2/vue/` base path - verify this matches your configuration
- **Mixed mode issues**: Stop all services and restart with your chosen development mode

### Certificate Issues

**Certificate errors**:
- Vue dev server: Delete certs in `%APPDATA%/ASP.NET/https`, run `npm run dev` again
- .NET HTTPS: Run `dotnet dev-certs https --clean` then `dotnet dev-certs https --trust`

**Database errors**: Ensure `awscredentials.xml` is in `web` folder when doing initial application startup.

### Pre-commit Hook Setup

The project uses [Husky](https://typicode.github.io/husky/) for Git hooks that automatically check code style before commits.

The pre-commit hook is automatically installed when you run:
```sh
npm install
```

The hook will:
- Build the .NET projects first (required for tests and linting)
- Then run three checks in parallel, showing output only on failure:
  - **Lint** on your staged files: ESLint/TypeScript on Vue/TS files and `dotnet format` style on `.cs` files
  - **Test**: the full backend and frontend suites (`npm run test`)
  - **Build verify**: `npm run verify:build`
- Block the commit if any check fails (bypass with `git commit --no-verify` if needed)

Merge commits skip linting but still build, test, and verify. A rebase in
progress skips the pre-commit checks entirely.

### Pre-push Hook (Jenkins Build Trigger)

A Husky pre-push hook can trigger a Jenkins build automatically. It is installed
alongside the pre-commit hook when you run `npm install`, and it only fires when
you push to the `Development` branch. Pushes to any other branch are unaffected.

The hook is opt-in. If no Jenkins credentials are configured it prints a warning
and exits cleanly, so it never blocks a push.

**Setup:**

1. Copy the environment template if you have not already:
   ```sh
   # Windows PowerShell
   Copy-Item .env.local.example .env.local

   # Git Bash on Windows
   cp .env.local.example .env.local
   ```
2. In `.env.local`, uncomment and fill the Jenkins block. Get your API token
   from Jenkins under User menu > Configure > API Token:
   ```env
   JENKINS_USER=your-username
   JENKINS_API_TOKEN=your-api-token
   JENKINS_JOB_TOKEN=your-job-token
   JENKINS_URL=https://your-jenkins-server/job/YourJob/buildWithParameters
   ```

When you next push to `Development`, the hook waits about 10 seconds so the push
lands first, then triggers the parameterized Jenkins job in the background.
Credentials stay in `.env.local`, which is not tracked by git.

**Checking build status:**

The same Jenkins credentials power a build status checker:

- `npm run jenkins:status` - one-shot status of the deploy job's latest build
- `npm run jenkins:watch` - poll an in-progress build until it finishes

Both report the build number, result, and live progress. The internal Jenkins
uses a self-signed cert, which these tools (and the pre-push trigger) currently
skip verifying, pending a trusted certificate.

## Email Testing with Mailpit

Mailpit captures emails sent by the application during development without sending real emails.

### How to Run

Mailpit starts automatically:
```bash
npm run dev:backend        # Starts backend + Mailpit
npm run dev      # Starts full stack + Mailpit
```

Manual control:
```bash
npm run mailpit:start      # Start Mailpit
npm run mailpit:stop       # Stop Mailpit  
npm run mailpit:status     # Check status and send test email
```

### How to View Emails

- **Web Interface**: http://localhost:8025 (primary method)
- **If Mailpit is unavailable**: Email sending will be skipped in Development (check console logs for warnings). Use `npm run mailpit:status` to verify Mailpit is running and send a test email.
