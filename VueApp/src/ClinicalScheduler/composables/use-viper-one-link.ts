import { inject } from "vue"
import type { Ref } from "vue"

/** Links to VIPER 1 Clinical Scheduler pages. They show its session's grad year, so the link sets that first. */
function useViperOneLink(gradYear: Ref<number | null>) {
    const viperOneUrl = inject<string>("viperOneUrl", "/")
    return (section: string, query: string) => {
        const page = `/clinicalscheduler/${section}/default.cfm?${query}`
        return `${viperOneUrl}clinicalscheduler/default.cfm?page=gradYear&GradYear=${gradYear.value}&returnUrl=${encodeURIComponent(page)}`
    }
}

export { useViperOneLink }
