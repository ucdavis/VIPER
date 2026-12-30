import { inflect } from "inflection"
import type { CoreService, CoreServiceSave, ServiceSummary } from "../types/management-types"

/** Names, orders and services that look wrong next to the emphasis's other cores */
function identityWarnings(form: CoreServiceSave, others: CoreService[], chosen: ServiceSummary[]) {
    const found: string[] = []
    const name = form.coreName.trim().toLowerCase()
    if (name && others.some((c) => c.coreName.trim().toLowerCase() === name)) {
        found.push("Another core service has this name.")
    }
    const sameOrder = others.filter((c) => c.coreOrder === form.coreOrder).map((c) => c.coreName)
    if (sameOrder.length > 0) {
        found.push(`Order ${form.coreOrder} is also used by ${sameOrder.join(", ")}.`)
    }
    if (name && form.serviceIds.length === 0) {
        found.push("No service is selected, so students cannot meet this core.")
    }
    const inactive = chosen.filter((s) => !s.active).map((s) => s.serviceName)
    if (inactive.length > 0) {
        found.push(`Inactive: ${inactive.join(", ")}.`)
    }
    return found
}

const weekRange = (low: number, high: number) =>
    low === high ? `${low} ${inflect("week", low)}` : `${low} to ${high} weeks`

/** Weeks outside the core's own range, or that none of its services offers */
function weekWarnings({ numWeeks, minWeeks, maxWeeks }: CoreServiceSave, chosen: ServiceSummary[]) {
    // A cleared number input holds "", which the field already shows as an error, as it does a reversed range
    if (typeof numWeeks !== "number") {
        return []
    }
    const low = typeof minWeeks === "number" ? minWeeks : numWeeks
    const high = typeof maxWeeks === "number" ? maxWeeks : numWeeks
    if (low > high) {
        return []
    }
    const found: string[] = []
    if (numWeeks < low || numWeeks > high) {
        found.push(`Weeks (${numWeeks}) is outside ${low} to ${high}.`)
    }
    // A service's blank limit is no limit
    const offered = chosen.some((s) => (s.minWeeks ?? low) <= high && (s.maxWeeks ?? high) >= low)
    if (chosen.length > 0 && !offered) {
        found.push(`No selected service offers ${weekRange(low, high)}.`)
    }
    return found
}

/** Unusual but possible core service settings, so they warn and do not block the save */
function coreServiceWarnings(form: CoreServiceSave, others: CoreService[], services: ServiceSummary[]) {
    const chosen = services.filter((s) => form.serviceIds.includes(s.serviceId))
    return [...identityWarnings(form, others, chosen), ...weekWarnings(form, chosen)]
}

export { coreServiceWarnings }
