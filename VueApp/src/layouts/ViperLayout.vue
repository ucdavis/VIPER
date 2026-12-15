<template>
    <div id="pageTop"></div>
    <!-- Skip links stay raw <a> fragment links on purpose: WCAG "bypass blocks" (2.4.1) needs the
         native in-page anchor jump, which Quasar's routed components don't provide. -->
    <a
        href="#main-content"
        class="skip-to-content"
        >Skip to main content</a
    >
    <!-- gt-sm: the drawer is hidden below QDrawer's show-if-above breakpoint,
         so the skip link would target an invisible element on small screens -->
    <a
        v-if="navarea"
        href="#leftNavMenu"
        class="skip-to-content gt-sm"
        >Skip to section menu</a
    >
    <q-layout view="hHh lpR fFf">
        <q-header
            ref="header"
            elevated
            id="mainLayoutHeader"
            height-hint="98"
            class="no-print"
        >
            <div
                v-show="false"
                id="headerPlaceholder"
            >
                <div
                    id="topPlaceholder"
                    class="row items-center"
                >
                    <a
                        class="q-btn q-btn-item non-selectable no-outline q-btn--flat q-btn--rectangle q-btn--actionable q-focusable q-hoverable q-btn--no-uppercase q-btn--dense gt-sm text-white"
                        tabindex="0"
                        :href="viperHome"
                    >
                        <span class="q-focus-helper"></span>
                        <span class="q-btn__content text-center col items-center q-anchor--skip justify-center row">
                            <i
                                class="q-icon notranslate material-icons"
                                aria-hidden="true"
                                role="img"
                                >home</i
                            >
                            <span class="mainLayoutViper">VIPER 2.0</span>
                            <span
                                v-if="environment == 'DEVELOPMENT'"
                                class="mainLayoutViperMode"
                                >Development</span
                            >
                            <span
                                v-if="environment == 'TEST'"
                                class="mainLayoutViperMode"
                                >Test</span
                            >
                        </span>
                    </a>
                </div>
            </div>
            <q-toolbar class="items-end">
                <img
                    src="@/assets/UCDSVMLogo.png"
                    height="50"
                    alt="UC Davis School of Veterinary Medicine Logo"
                />

                <!--Mini navigation for small screens-->
                <q-btn
                    flat
                    dense
                    icon="menu"
                    aria-label="Navigation menu"
                    class="q-mr-xs lt-md"
                >
                    <MiniNav v-if="userStore.isLoggedIn"></MiniNav>
                </q-btn>
                <q-btn
                    v-if="showLeftNav"
                    flat
                    dense
                    icon="list"
                    aria-label="Toggle sidebar"
                    class="q-mr-xs lt-md"
                    @click="mainLeftDrawer = !mainLeftDrawer"
                ></q-btn>
                <q-btn
                    flat
                    dense
                    label="Viper 2.0"
                    class="lt-md"
                    :href="viperHome"
                >
                    <q-badge
                        v-if="environment == 'DEVELOPMENT'"
                        color="negative"
                        role="presentation"
                        class="mainLayoutViperMode"
                        >Dev</q-badge
                    >
                    <q-badge
                        v-if="environment == 'TEST'"
                        color="negative"
                        role="presentation"
                        class="mainLayoutViperMode"
                        >Test</q-badge
                    >
                </q-btn>

                <!--For medium+ screens-->
                <ViperBrandButton />

                <EmulationBanner />

                <q-space></q-space>

                <!--
                @*Don't show the search until it does something*@
                @if (HttpHelper.Environment?.EnvironmentName == "Development")
                {
                <q-input rounded dense standout dark v-model="searchText" label="Search" bg-color="white" label-color="black" class="q-pa-xs">
                    <template v-slot:append>
                        <q-icon name="search" color="black"></q-icon>
                    </template>
                </q-input>
                }
                    -->
                <ProfilePic></ProfilePic>
            </q-toolbar>

            <MainNav :highlighted-top-nav="highlightedTopNav"></MainNav>
        </q-header>

        <slot
            v-if="showLeftNav"
            name="left-nav"
            :drawer-open="mainLeftDrawer"
            :on-drawer-change="handleDrawerChange"
        >
            <LeftNav
                :nav="nav"
                :navarea="navarea"
                :main-left-drawer="mainLeftDrawer"
                @drawer-change="handleDrawerChange"
            ></LeftNav>
        </slot>

        <q-page-container id="mainLayoutBody">
            <main
                id="main-content"
                tabindex="-1"
            >
                <div
                    class="q-pa-md"
                    v-show="userStore.isLoggedIn || showViewWhenNotLoggedIn"
                >
                    <router-view></router-view>
                </div>
                <div
                    v-show="!userStore.isLoggedIn"
                    class="q-pa-xl flex flex-center"
                >
                    <q-card
                        class="text-center"
                        style="max-width: 400px"
                    >
                        <q-card-section>
                            <div class="text-h6">Welcome to VIPER</div>
                            <div class="text-body1 q-mt-sm text-grey-7">Please log in to access this application.</div>
                        </q-card-section>
                        <q-card-actions
                            align="center"
                            class="q-pb-md"
                        >
                            <LoginButton />
                        </q-card-actions>
                    </q-card>
                </div>
            </main>
        </q-page-container>

        <q-footer
            elevated
            class="bg-white no-print"
        >
            <div
                class="q-py-sm q-px-md q-gutter-xs text-caption row"
                id="footerNavLinks"
            >
                <div class="col-12 col-md q-pl-md">
                    <FooterLinks />
                </div>
                <div class="col-12 col-md-auto gt-sm text-black">
                    &copy; {{ currentYear }} School of Veterinary Medicine
                </div>
            </div>
        </q-footer>
        <SessionTimeout />
    </q-layout>
</template>

<script setup lang="ts">
import { ref, useTemplateRef, watchEffect } from "vue"
import { useElementSize } from "@vueuse/core"
import { useUserStore } from "@/store/UserStore"
import LoginButton from "@/components/LoginButton.vue"
import LeftNav from "@/layouts/LeftNav.vue"
import MainNav from "@/layouts/MainNav.vue"
import MiniNav from "@/layouts/MiniNav.vue"
import ProfilePic from "@/layouts/ProfilePic.vue"
import EmulationBanner from "@/layouts/EmulationBanner.vue"
import FooterLinks from "@/layouts/FooterLinks.vue"
import ViperBrandButton from "@/layouts/ViperBrandButton.vue"
import SessionTimeout from "@/components/SessionTimeout.vue"

type BreadCrumb = {
    url: string
    name: string
}

withDefaults(
    defineProps<{
        nav?: string
        navarea?: boolean
        highlightedTopNav?: string
        // App.vue binds breadcrumbs to whichever layout the route picks; only
        // ViperLayoutSimple renders them, declaring it here stops attr fallthrough.
        // fallow-ignore-next-line unused-component-prop
        breadcrumbs?: BreadCrumb[]
        showViewWhenNotLoggedIn?: boolean
        /** Off for an app with no section menu of its own (Reports): an empty #left-nav override
         *  doesn't suppress LeftNav's own fallback, since Vue treats a slot with no actual content
         *  the same as none provided. */
        showLeftNav?: boolean
    }>(),
    {
        nav: undefined,
        navarea: undefined,
        highlightedTopNav: undefined,
        breadcrumbs: undefined,
        showViewWhenNotLoggedIn: undefined,
        showLeftNav: true,
    },
)

const userStore = useUserStore()
const mainLeftDrawer = ref(false)

/*
 * The header is fixed, so anything else that pins itself to the top of the page has to start
 * below it, and anything the browser scrolls into view has to clear it. Neither can be a constant:
 * #mainLayoutHeader is only given its 86px minimum at 768px and up, and below that its height is
 * whatever its content comes to. Measured and published once here, by the layout that owns it.
 */
const headerRef = useTemplateRef<HTMLElement>("header")
const { height: headerHeight } = useElementSize(headerRef)
watchEffect(() => {
    document.documentElement.style.setProperty("--viper-header-height", `${Math.round(headerHeight.value)}px`)
})
const environment = import.meta.env.VITE_ENVIRONMENT
const viperHome = import.meta.env.VITE_VIPER_HOME
const currentYear = new Date().getFullYear()

function handleDrawerChange(newDrawerValue: boolean): void {
    mainLeftDrawer.value = newDrawerValue
}
</script>
