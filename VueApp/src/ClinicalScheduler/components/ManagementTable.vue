<template>
    <!-- Every row on one page, so nothing is hidden behind paging. Below 1024px each row becomes a card. -->
    <q-table
        :rows="rows"
        :columns="columns"
        :grid="$q.screen.lt.md"
        :pagination="{ rowsPerPage: 0 }"
        hide-pagination
        wrap-cells
        dense
        flat
        bordered
        class="management-table"
    >
        <template #body-cell="cell">
            <q-td :props="cell">
                <slot
                    :name="`cell-${cell.col.name}`"
                    :row="cell.row"
                    :value="cell.value"
                >
                    <q-icon
                        v-if="cell.value === true"
                        name="check"
                        size="1.25rem"
                        color="positive"
                        role="img"
                        aria-label="Yes"
                    />
                    <template v-else-if="cell.value !== false">{{ cell.value }}</template>
                </slot>
            </q-td>
        </template>
        <template #item="item">
            <div class="col-12 q-mb-sm">
                <q-card
                    flat
                    bordered
                    class="q-pa-sm"
                >
                    <div class="text-weight-bold q-mb-xs">
                        <slot
                            :name="`cell-${titleName}`"
                            :row="item.row"
                            :value="titleValue(item.cols)"
                        >
                            {{ titleValue(item.cols) }}
                        </slot>
                    </div>
                    <!-- Blank values are left out, so a card is only as tall as what it has to say -->
                    <div
                        v-for="col in item.cols.filter((c: Column) => c.name !== titleName && !isBlank(c.value))"
                        :key="col.name"
                        class="list-card-field"
                    >
                        <span class="list-card-label">{{ col.label }}</span>
                        <span class="list-card-value">
                            <slot
                                :name="`cell-${col.name}`"
                                :row="item.row"
                                :value="col.value"
                            >
                                {{ col.value === true ? "Yes" : col.value }}
                            </slot>
                        </span>
                    </div>
                </q-card>
            </div>
        </template>
    </q-table>
</template>

<script setup lang="ts" generic="Row extends Record<string, any>">
import { computed } from "vue"
import type { QTableColumn } from "quasar"

/**
 * The table of a management page. A `cell-<column name>` slot fills that column in the table and on the cards;
 * without one, `true` shows as a check mark. Other attributes, such as `loading`, go to the QTable.
 */
const props = defineProps<{
    rows: Row[]
    columns: QTableColumn<Row>[]
    /** The column that heads each card; the first one when not set */
    titleColumn?: string
}>()

defineSlots<{ [name: `cell-${string}`]: (props: { row: Row; value: unknown }) => unknown }>()

type Column = { name: string; label: string; value: unknown }

const titleName = computed(() => props.titleColumn ?? props.columns[0]?.name)
const titleValue = (cols: Column[]) => cols.find((c) => c.name === titleName.value)?.value
const isBlank = (value: unknown) => value === null || value === undefined || value === "" || value === false
</script>

<style scoped>
/* The global header style keeps labels on one line, which pushes wide tables off the screen */
.management-table :deep(thead tr:first-child th) {
    white-space: normal;
}
</style>
