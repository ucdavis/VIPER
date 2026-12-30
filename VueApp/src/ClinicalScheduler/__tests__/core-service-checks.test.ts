import { coreServiceWarnings } from "../utils/core-service-checks"
import type { CoreService, CoreServiceSave, ManagedService } from "../types/management-types"

const form = (settings: Partial<CoreServiceSave> = {}) =>
    ({
        coreName: "Surgery",
        numWeeks: 2,
        minWeeks: null,
        maxWeeks: null,
        coreOrder: 1,
        serviceIds: [1],
        ...settings,
    }) as CoreServiceSave
const service = (settings: Partial<ManagedService> = {}) =>
    ({ serviceId: 1, serviceName: "Surgery", active: true, minWeeks: 1, maxWeeks: 4, ...settings }) as ManagedService
const other = { coreId: 2, coreName: "surgery ", coreOrder: 1 } as CoreService

describe("core service checks", () => {
    it("accepts usual settings, with a service's blank limits as no limit", () => {
        expect.hasAssertions()
        expect(coreServiceWarnings(form(), [], [service()])).toStrictEqual([])
        expect(coreServiceWarnings(form(), [], [service({ minWeeks: null, maxWeeks: null })])).toStrictEqual([])
    })

    it("compares the name and order with the other cores", () => {
        expect.hasAssertions()
        expect(coreServiceWarnings(form(), [other], [service()])).toStrictEqual([
            "Another core service has this name.",
            "Order 1 is also used by surgery .",
        ])
    })

    it("checks the weeks against the core's range and its services", () => {
        expect.hasAssertions()
        expect(coreServiceWarnings(form({ numWeeks: 5, minWeeks: 1, maxWeeks: 3 }), [], [service()])).toStrictEqual([
            "Weeks (5) is outside 1 to 3.",
        ])
        expect(coreServiceWarnings(form({ numWeeks: 1 }), [], [service({ minWeeks: 2 })])).toStrictEqual([
            "No selected service offers 1 week.",
        ])
        // The fields already show these as errors
        expect(coreServiceWarnings(form({ minWeeks: 3, maxWeeks: 1 }), [], [service()])).toStrictEqual([])
    })
})
