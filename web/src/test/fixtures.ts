import type { ActionDto } from '@/features/actions/model/action.schemas';
import type { DealershipDto } from '@/features/dealerships/model/dealership.schemas';
import type {
    InventorySummaryDto,
    PagedVehiclesDto,
    VehicleDetailDto,
    VehicleSummaryDto,
} from '@/features/inventory/model/inventory.schemas';

export function buildDealership(overrides: Partial<DealershipDto> = {}): DealershipDto {
    return {
        id: 1,
        name: 'Downtown Motors',
        timeZone: 'America/New_York',
        agingThresholdDays: 90,
        floorplanRate: 0.08,
        localDate: '2026-12-01',
        ...overrides,
    };
}

export function buildSummary(overrides: Partial<InventorySummaryDto> = {}): InventorySummaryDto {
    return {
        dealershipId: 1,
        asOf: '2026-12-01',
        agingThresholdDays: 90,
        unitsInStock: 40,
        agingUnits: 12,
        agingShare: 0.3,
        stockValueAtCost: 960000,
        holdingCostToDate: 18500,
        dailyCost: 210.41,
        agingDailyCost: 63.12,
        dailyInterest: 54.6,
        agingDailyInterest: 16.4,
        agingUnitsWithoutAction: 7,
        longestAgingWithoutActionDays: 110,
        agingHoldingCostToDate: 9800,
        agingGrossMargin: 31500,
        agingNetMargin: 21700,
        agingDaysUntilMarginGone: 343,
        agingPlanCoverage: [
            { stage: 'no_plan', units: 7, dailyCost: 48 },
            { stage: 'proposed', units: 1, dailyCost: 9 },
            { stage: 'approved', units: 1, dailyCost: 13 },
        ],
        approachingAging: {
            windowDays: 14,
            units: 3,
            minAgeDays: 77,
            maxAgeDays: 90,
            dailyCost: 17.5,
        },
        stockByModel: [
            {
                make: 'Mazda',
                model: 'CX-5',
                unitsInStock: 6,
                agingUnits: 5,
                agingDailyCost: 36.1,
                daysSupply: 180,
                soldLast90Days: 3,
                holdOrdering: true,
            },
            {
                make: 'Honda',
                model: 'Civic',
                unitsInStock: 4,
                agingUnits: 1,
                agingDailyCost: 6.68,
                daysSupply: null,
                soldLast90Days: 0,
                holdOrdering: true,
            },
            {
                make: 'Toyota',
                model: 'Camry',
                unitsInStock: 30,
                agingUnits: 0,
                agingDailyCost: 0,
                daysSupply: 45,
                soldLast90Days: 60,
                holdOrdering: false,
            },
        ],
        buckets: [
            { bucket: '0-30', units: 10, stockValueAtCost: 240000, holdingCost: 800 },
            { bucket: '31-60', units: 10, stockValueAtCost: 240000, holdingCost: 2400 },
            { bucket: '61-90', units: 8, stockValueAtCost: 192000, holdingCost: 3200 },
            { bucket: '90+', units: 12, stockValueAtCost: 288000, holdingCost: 12100 },
        ],
        ...overrides,
    };
}

export function buildPage(
    items: VehicleSummaryDto[],
    overrides: Partial<PagedVehiclesDto> = {},
): PagedVehiclesDto {
    return { items, page: 1, pageSize: 25, totalItems: items.length, totalPages: 1, ...overrides };
}

export function buildVehicle(overrides: Partial<VehicleSummaryDto> = {}): VehicleSummaryDto {
    return {
        id: 1,
        vin: '1HGCM82633A004352',
        dealershipId: 1,
        make: 'Toyota',
        model: 'Camry',
        year: 2025,
        trim: 'XLE',
        status: 'in_stock',
        stockedOn: '2026-08-01',
        soldOn: null,
        ageDays: 120,
        ageBucket: '90+',
        isAging: true,
        isPriorModelYear: false,
        costPrice: 24000,
        listPrice: 27500,
        holdingCost: 630,
        dailyCost: 5.26,
        dailyInterest: 1.4,
        netMargin: 2870,
        daysUntilMarginGone: 545,
        daysAgingWithoutAction: 30,
        priorityScore: 72,
        recommendedAction: 'Cut the price 4% to $26,500.',
        openAction: null,
        ...overrides,
    };
}

export function buildVehicleDetail(vehicle: VehicleSummaryDto = buildVehicle()): VehicleDetailDto {
    return {
        vehicle,
        dailyCost: 5.26,
        grossMargin: vehicle.listPrice - vehicle.costPrice,
        modelDaysSupply: 140,
        agingThresholdDays: 90,
        priorityReasons: [{ code: 'age', points: 30, message: '30 days past the aging threshold.' }],
        recommendation: {
            type: 'price_reduction',
            instruction: 'Cut the price 4% to $26,500.',
            rationale: 'Slow model at this dealership; a price cut is the fastest exit.',
            expectedImpact: 'Gives up $1,000 of margin and leaves $2,500 at the new price.',
            targetPrice: 26500,
            targetDealershipId: null,
            targetDealershipName: null,
        },
    };
}

export function buildAction(overrides: Partial<ActionDto> = {}): ActionDto {
    return {
        id: 1,
        vehicleId: 1,
        type: 'price_reduction',
        status: 'proposed',
        note: null,
        targetPrice: 26500,
        targetDealershipId: null,
        createdBy: 'test.user',
        createdAt: '2026-12-01T08:00:00.000Z',
        updatedAt: '2026-12-01T08:00:00.000Z',
        version: 1,
        allowedNextStatuses: ['approved', 'cancelled'],
        ...overrides,
    };
}
