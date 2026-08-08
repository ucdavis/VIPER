<script setup lang="ts">
import { onBeforeUnmount, ref } from "vue"
import { useDateFunctions } from "@/composables/DateFunctions"
import { useUserStore } from "@/store/UserStore"
import LoginButton from "@/components/LoginButton.vue"
import StatusBanner from "@/components/StatusBanner.vue"

const userStore = useUserStore()
const { formatDateTime } = useDateFunctions()
const viperHome = import.meta.env.VITE_VIPER_HOME
const sessionTimeoutUrl = `${import.meta.env.VITE_API_URL}sessionTimeout`
const showSessionTimeoutWarning = ref(false)
const sessionExpireTime = ref("")
const sessionExpired = ref(false)
let sessionTimeoutCheckEventId = 0
let sessionPollId = 0
let sessionDeadline = 0
let unmounted = false
let expiredDismissed = false
const sessionReloaded = ref(false)
const sessionExtendFailed = ref(false)
const sessionExtending = ref(false)

function formatExpireTime(sessionTimeoutDateTime: string) {
    return formatDateTime(sessionTimeoutDateTime, { hour: "numeric", minute: "2-digit" })
}

// Plain fetch, not useFetch: that reports every failure to the global error store and fires the
// auth handler, which would spam a silent poll and fight our own dialog's Log in.
async function fetchJson(url: string) {
    // Timeout so a request that hangs rather than fails still reaches the caller's catch.
    const r = await fetch(url, { signal: AbortSignal.timeout(10000) })
    if (!r.ok) {
        throw new Error(`${url} returned ${r.status}`)
    }
    return r.json()
}

async function checkSessionTimeout() {
    // One live timer only: a refresh that overlaps an in-flight poll must not leave two chains running.
    clearTimeout(sessionTimeoutCheckEventId)
    if (!userStore.userInfo.loginId) {
        return //don't check the session if the user is not logged in
    }
    // Only the newest poll may act: a renewal or a later poll makes this response stale.
    const pollId = ++sessionPollId
    fetchJson(sessionTimeoutUrl)
        .then((r) => {
            if (pollId !== sessionPollId) {
                return
            }
            let nextCheck = 300
            const secondsLeft = r.secondsUntilTimeout
            if (secondsLeft !== undefined) {
                sessionDeadline = Date.now() + secondsLeft * 1000
                // Warn at five minutes or less. "<=" so an exact 300 still warns: otherwise the next poll lands at expiry.
                if (secondsLeft <= 300) {
                    sessionExpired.value = secondsLeft < 15 //consider session timing out in 15 seconds to be timed out already
                    expiredDismissed = expiredDismissed && sessionExpired.value
                    showSessionTimeoutWarning.value = !expiredDismissed
                    sessionExpireTime.value = formatExpireTime(r.sessionTimeoutDateTime)
                    // Keep checking after expiry, so signing in or refreshing in another tab clears this.
                    nextCheck = sessionExpired.value ? 60 : Math.max(secondsLeft - 15, 5)
                } else {
                    // Extended elsewhere, in another tab or by an API call, so stand the warning down.
                    hideSessionTimeoutWarning()
                    expiredDismissed = false
                    // Aim the next poll at the five-minute mark, so one poll cannot jump from 5:01 left to 0:01 and skip the warning.
                    nextCheck = Math.min(300, Math.max(secondsLeft - 300, 5))
                }
            }
            sessionTimeoutCheckEventId = window.setTimeout(checkSessionTimeout, nextCheck * 1000)
        })
        // Silent, but reschedule: one failed poll must not stop the checks for the life of the page.
        // Retry quickly once the warning is up, since expiry is minutes away.
        .catch(() => {
            if (pollId !== sessionPollId) {
                return
            }
            // Without the warning up, still cap the wait by the last known expiry so a failed poll cannot sleep through the five-minute mark.
            const untilWarning = (sessionDeadline - Date.now()) / 1000 - 300
            const idleRetry = sessionDeadline ? Math.min(300, Math.max(untilWarning, 15)) : 300
            const liveRetry = showSessionTimeoutWarning.value ? 15 : idleRetry
            const retry = sessionExpired.value ? 60 : liveRetry
            sessionTimeoutCheckEventId = window.setTimeout(checkSessionTimeout, retry * 1000)
        })
}

async function extendSession() {
    sessionExtendFailed.value = false
    sessionExtending.value = true
    fetchJson(viperHome + "RefreshSession")
        .then((r) => {
            // A layout switch removed this dialog mid-request: the new one runs its own polls.
            if (unmounted) {
                return
            }
            sessionPollId++
            clearTimeout(sessionTimeoutCheckEventId)
            sessionDeadline = Date.now() + r.secondsUntilTimeout * 1000
            sessionExpireTime.value = formatExpireTime(r.sessionTimeoutDateTime)
            // A poll that overlapped the renewal may have just marked the session expired.
            sessionExpired.value = false
            sessionReloaded.value = true
            sessionTimeoutCheckEventId = window.setTimeout(checkSessionTimeout, 5000)

            window.setTimeout(hideSessionTimeoutWarning, 1000)
        })
        // Leave the dialog up so the user can retry or log in, and say so: the session was not extended.
        // Only while it is up: a banner set on a closed dialog would greet the next warning.
        .catch(() => {
            sessionExtendFailed.value = showSessionTimeoutWarning.value
        })
        .finally(() => {
            sessionExtending.value = false
        })
}

function closeDialog() {
    // Closed after expiry: keep checking for a new sign-in, but do not reopen for this same expiry.
    if (sessionExpired.value) {
        expiredDismissed = true
        showSessionTimeoutWarning.value = false
        return
    }
    hideSessionTimeoutWarning()
}

function hideSessionTimeoutWarning() {
    showSessionTimeoutWarning.value = false
    sessionExpired.value = false
    sessionReloaded.value = false
    sessionExtendFailed.value = false
}

sessionTimeoutCheckEventId = window.setTimeout(checkSessionTimeout, 60000)

// Bumping the id drops a poll still in flight, which would otherwise schedule another one.
onBeforeUnmount(() => {
    unmounted = true
    clearTimeout(sessionTimeoutCheckEventId)
    sessionPollId++
})
</script>

<template>
    <q-dialog
        position="top"
        full-width
        v-model="showSessionTimeoutWarning"
        seamless
        aria-label="Session timeout warning"
    >
        <q-card :class="'q-mx-lg ' + (sessionExpired ? 'error-surface' : 'bg-grey-2')">
            <q-card-section class="row items-center no-wrap">
                <q-icon
                    size="md"
                    :name="sessionExpired ? 'error' : 'warning'"
                    :color="sessionExpired ? 'negative' : 'warning'"
                ></q-icon>
                <q-space></q-space>
                <div v-if="sessionExpired">Your session has expired. Please log in again.</div>
                <div v-else-if="!sessionExpired && !sessionReloaded">
                    Your session will expire at {{ sessionExpireTime }}. Click Refresh Session to continue working.
                </div>
                <div v-else-if="!sessionExpired">Your session has been extended to {{ sessionExpireTime }}.</div>
                <q-space></q-space>
                <LoginButton
                    v-if="sessionExpired || sessionExtendFailed"
                    dense
                    class="q-px-md"
                />
                <q-btn
                    dense
                    no-caps
                    color="secondary"
                    class="q-px-md"
                    label="Refresh Session"
                    :loading="sessionExtending"
                    v-if="!sessionExpired && !sessionReloaded"
                    @click="extendSession"
                ></q-btn>
                <q-btn
                    flat
                    round
                    dense
                    icon="close"
                    aria-label="Close"
                    class="q-ml-sm"
                    @click="closeDialog"
                ></q-btn>
            </q-card-section>
            <q-card-section
                v-if="sessionExtendFailed && !sessionExpired"
                class="q-pt-none"
            >
                <StatusBanner type="error"> Could not extend your session. Please try again. </StatusBanner>
            </q-card-section>
        </q-card>
    </q-dialog>
</template>
