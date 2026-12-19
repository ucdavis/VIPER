<template>
    <div class="q-pa-md home-width">
        <div class="row items-center q-mb-md">
            <h1 class="text-primary q-my-none">Clinical Scheduler</h1>
        </div>

        <!-- Loading state -->
        <div
            v-if="permissionsStore.isLoading"
            class="text-center q-my-lg"
            role="status"
        >
            <q-spinner-dots
                :size="LOADING_SPINNER_SIZE"
                color="primary"
            />
            <div class="q-mt-md text-body1">Loading permissions...</div>
        </div>

        <StatusBanner
            v-else-if="permissionsStore.error"
            type="error"
        >
            Your permissions could not be loaded. Reload the page to try again.
        </StatusBanner>

        <!-- Access denied for users without any edit permissions -->
        <AccessDeniedCard
            v-else-if="!permissionsStore.hasAnyEditPermission"
            :message="ACCESS_DENIED_MESSAGES.CLINICAL_SCHEDULER"
            :subtitle="ACCESS_DENIED_SUBTITLES.CLINICAL_SCHEDULER"
        />

        <!-- Main content for users with permissions -->
        <div v-else>
            <div>
                <h2 class="text-grey-8 q-mb-md">Select Scheduling View:</h2>

                <div class="row q-col-gutter-md">
                    <!-- Schedule by Rotation - available to rotation-specific and full access users -->
                    <div
                        v-if="canAccessRotationView"
                        class="col-12 col-sm-6"
                    >
                        <q-card
                            flat
                            bordered
                            class="view-card-custom"
                        >
                            <q-card-section>
                                <div class="row items-center justify-between q-mb-sm">
                                    <h3 class="q-my-none">
                                        <router-link
                                            to="/ClinicalScheduler/rotation"
                                            class="card-link"
                                            >Schedule by Rotation</router-link
                                        >
                                    </h3>
                                    <q-icon
                                        name="assignment"
                                        size="24px"
                                        color="primary"
                                        class="opacity-70"
                                    />
                                </div>
                                <p class="text-grey-8 q-mb-sm">Schedule clinicians for a specific rotation</p>
                            </q-card-section>
                        </q-card>
                    </div>

                    <!-- Schedule by Clinician - not available to rotation-specific only users -->
                    <div
                        v-if="canAccessClinicianView"
                        class="col-12 col-sm-6"
                    >
                        <q-card
                            flat
                            bordered
                            class="view-card-custom"
                        >
                            <q-card-section>
                                <div class="row items-center justify-between q-mb-sm">
                                    <h3 class="q-my-none">
                                        <router-link
                                            to="/ClinicalScheduler/clinician"
                                            class="card-link"
                                            >{{ permissionsStore.clinicianViewLabel }}</router-link
                                        >
                                    </h3>
                                    <q-icon
                                        name="person"
                                        size="24px"
                                        color="primary"
                                        class="opacity-70"
                                    />
                                </div>
                                <p class="text-grey-8 q-mb-sm">{{ clinicianViewDescription }}</p>
                                <q-banner
                                    v-if="isPersonalClinicianView"
                                    dense
                                    inline-actions
                                    class="text-primary bg-primary-1 rounded-borders"
                                    role="status"
                                >
                                    <template #avatar>
                                        <q-icon
                                            name="info"
                                            size="14px"
                                            aria-hidden="true"
                                        />
                                    </template>
                                    <span class="text-caption">Your schedule only</span>
                                </q-banner>
                            </q-card-section>
                        </q-card>
                    </div>
                </div>
            </div>

            <ManagementPageList />
        </div>
    </div>
</template>

<script setup lang="ts">
import { computed, onMounted } from "vue"
import { usePermissionsStore } from "../stores/permissions"
import StatusBanner from "@/components/StatusBanner.vue"
import AccessDeniedCard from "../components/AccessDeniedCard.vue"
import ManagementPageList from "../components/ManagementPageList.vue"
import { ACCESS_DENIED_MESSAGES, ACCESS_DENIED_SUBTITLES } from "../constants/permission-messages"

const LOADING_SPINNER_SIZE = "3rem"

// Composables
const permissionsStore = usePermissionsStore()

// Computed
const canAccessRotationView = computed(() => {
    // Use the store's canAccessRotationView for consistency
    return permissionsStore.canAccessRotationView
})

const canAccessClinicianView = computed(() => {
    // Available to full access users and own schedule users, but NOT rotation-specific only users
    return permissionsStore.canAccessClinicianView
})

// True when the clinician view is the personal "Edit My Schedule" variant. This covers both
// pure own-schedule users (hasOnlyOwnSchedulePermission) and hybrid users who also manage a
// service but still only edit their own schedule here (hasClinicianViewReadOnly). Together these
// equal "EditOwnSchedule without full access", the same condition behind clinicianViewLabel, so
// the card's heading, description, and "your schedule only" banner stay consistent.
const isPersonalClinicianView = computed(
    () => permissionsStore.hasOnlyOwnSchedulePermission || permissionsStore.hasClinicianViewReadOnly,
)

// Card description for the clinician view. The personal edit-my-schedule variant gets clearer
// copy than the generic "for a clinician" wording.
const clinicianViewDescription = computed(() =>
    isPersonalClinicianView.value ? "Schedule your own rotations" : "Schedule rotations for a clinician",
)

// Lifecycle
async function initPage() {
    // Set page title
    document.title = "VIPER - Clinical Scheduler"

    // Initialize permissions if not already loaded
    if (!permissionsStore.userPermissions) {
        try {
            await permissionsStore.initialize()
        } catch {
            // Handle initialization errors gracefully - component will fall back to default state
        }
    }
}

onMounted(() => initPage())
</script>

<style scoped>
/* Custom card styling to work with Quasar */
.home-width {
    max-width: 50rem;
}

.view-card-custom {
    background-color: var(--surface-tint);
    transition: border-color 0.2s ease;
}

.view-card-custom:hover,
.view-card-custom:focus-within {
    border-color: var(--q-primary);
}

/* The heading's link covers the card, so the whole card is clickable and the heading stays a heading */
.card-link {
    color: var(--q-primary);
    text-decoration: none;
}

.card-link::after {
    content: "";
    position: absolute;
    inset: 0;
}

.opacity-70 {
    opacity: 0.7;
}

/* Reduced motion support */
@media screen and (prefers-reduced-motion: reduce) {
    .view-card-custom {
        transition: none;
    }
}
</style>
