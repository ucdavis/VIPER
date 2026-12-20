import { usePermissionsStore } from "../stores/permissions"
import type { RouteLocationNormalized } from "vue-router"
import type { Capability } from "../types"

/** Sends users without the route's meta.capability back to the scheduler home */
async function guardCapability(to: Pick<RouteLocationNormalized, "meta" | "query">) {
    const capability = to.meta.capability as Capability | undefined
    if (!capability) {
        return true
    }
    const permissionsStore = usePermissionsStore()
    if (!permissionsStore.userPermissions) {
        await permissionsStore.initialize()
    }
    return permissionsStore.can(capability) || { name: "ClinicalSchedulerHome", query: to.query }
}

export { guardCapability }
