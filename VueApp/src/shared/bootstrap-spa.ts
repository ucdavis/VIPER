import { createApp } from "vue"
import type { Component } from "vue"
import { createPinia } from "pinia"
import type { Router } from "vue-router"
import { initializeQuasar } from "@/composables/QuasarConfig"
import { applicationBase } from "./application-base"
import { installClientErrorReporting } from "./client-error-reporting"
import { reloadOnStaleChunk } from "./reload-on-stale-chunk"

/* oxlint-disable import/no-unassigned-import -- CSS imports for side effects */
import "quasar/dist/quasar.css"
import "@/styles/index.css"
/* oxlint-enable import/no-unassigned-import */

type BootstrapSpaOptions = {
    areaPath: string
    appComponent: Component
    router: Router
    provides?: Record<string, string | undefined>
}

export function bootstrapSpa({ areaPath, appComponent, router, provides }: BootstrapSpaOptions): void {
    const base = applicationBase()
    if (!globalThis.location.pathname.toLowerCase().startsWith(`${base}${areaPath}`.toLowerCase())) {
        return
    }

    reloadOnStaleChunk(router)

    const pinia = createPinia()
    const app = createApp(appComponent)

    if (provides) {
        for (const [key, value] of Object.entries(provides)) {
            app.provide(key, value)
        }
    }

    app.use(pinia)
    // After Pinia: reporting goes through useFetch, which reads the user store.
    installClientErrorReporting(app)
    app.use(router)
    initializeQuasar(app)
    app.mount("#myApp")
}
