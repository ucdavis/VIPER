<template>
    <section
        v-if="visibleManagementPages.length > 0"
        class="q-mt-lg"
        aria-labelledby="management-heading"
    >
        <h2
            id="management-heading"
            class="text-grey-8 q-mb-sm"
        >
            Management
        </h2>
        <!-- QList is a list by default, which may not hold links directly -->
        <q-list
            role="none"
            bordered
            separator
        >
            <q-item
                v-for="page in visibleManagementPages"
                :key="page.name"
                :to="{ name: page.name }"
                clickable
            >
                <q-item-section>{{ page.title }}</q-item-section>
            </q-item>
        </q-list>
    </section>
</template>

<script setup lang="ts">
import { computed } from "vue"
import { usePermissionsStore } from "../stores/permissions"
import { managementPages } from "../router/management-pages"

const permissionsStore = usePermissionsStore()
const visibleManagementPages = computed(() => managementPages.filter((page) => permissionsStore.can(page.capability)))
</script>
