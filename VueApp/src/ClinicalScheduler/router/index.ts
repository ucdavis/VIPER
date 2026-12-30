import { createSpaRouter } from "@/shared/create-spa-router"
import { clinicalSchedulerRoutes as routes } from "./routes"
import { useRequireLogin } from "@/composables/RequireLogin"
import { carryYearContext } from "../composables/use-year-context"
import { guardCapability } from "./guard-capability"

const router = createSpaRouter(routes)

router.beforeEach(async (to, from) => {
    const { requireLogin } = useRequireLogin(to)
    if (!(await requireLogin(true, "SVMSecure.ClnSched"))) {
        return false
    }
    return carryYearContext(to, from) ?? guardCapability(to)
})

// The home and schedule pages set their own title
router.afterEach((to, _from, failure) => {
    if (!failure && typeof to.meta.title === "string") {
        document.title = `VIPER - ${to.meta.title}`
    }
})

export { router as clinicalSchedulerRouter }
