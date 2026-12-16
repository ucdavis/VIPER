import { mount } from "@vue/test-utils"
import { Quasar } from "quasar"
import AlertGroup from "../components/AlertGroup.vue"
import type { EffortChangeAlertDto } from "../types"

const active: EffortChangeAlertDto = {
    alertType: "CrossListChildEffort",
    title: "Effort on Cross-Listed Child Course",
    description: "Review the remaining effort",
    entityType: "Course",
    entityId: "1",
    entityName: "NPB 123-A01",
    departmentCode: "NPB",
    recordCount: 1,
    severity: "High",
    status: "Active",
    isResolved: false,
    isIgnored: false,
    reviewedDate: null,
    reviewedBy: null,
}

const ignored: EffortChangeAlertDto = {
    ...active,
    entityId: "2",
    entityName: "NPB 123-A02",
    recordCount: 2,
    status: "Ignored",
    isIgnored: true,
    reviewedBy: "Effort Staff",
}

function mountAlertGroup() {
    return mount(AlertGroup, {
        props: {
            alerts: [active, ignored],
            modelValue: true,
            title: "Cross-List Review: Effort on Child Courses",
            icon: "call_split",
            color: "negative",
            showRecordCount: true,
        },
        attrs: { id: "cross-list-alerts" },
        global: { plugins: [Quasar] },
    })
}

describe("dashboard alert group", () => {
    it("shows record counts and the reviewer for ignored alerts", () => {
        expect.assertions(5)
        const wrapper = mountAlertGroup()
        try {
            expect(wrapper.attributes("id")).toBe("cross-list-alerts")
            expect(wrapper.text()).toContain("Cross-List Review: Effort on Child Courses (2)")
            expect(wrapper.text()).toContain("(1 record)")
            expect(wrapper.text()).toContain("(2 records)")
            expect(wrapper.text()).toContain("Ignored by Effort Staff")
        } finally {
            wrapper.unmount()
        }
    })

    it("only allows edit and ignore on active alerts", async () => {
        expect.assertions(3)
        const wrapper = mountAlertGroup()
        try {
            const buttons = wrapper.findAll("button")
            expect(buttons.map((button) => button.text())).toStrictEqual(["Edit/Review", "Ignore"])
            await buttons[0]!.trigger("click")
            await buttons[1]!.trigger("click")
            expect(wrapper.emitted("edit")).toStrictEqual([[active]])
            expect(wrapper.emitted("ignore")).toStrictEqual([[active]])
        } finally {
            wrapper.unmount()
        }
    })
})
