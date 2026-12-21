import { z } from 'zod';
import { ActionStatusSchema, ActionTypeSchema } from '@/features/actions/model/action.schemas';

export const AgeBucketSchema = z.enum(['0-30', '31-60', '61-90', '90+']);
export type AgeBucket = z.infer<typeof AgeBucketSchema>;

export const VehicleStatusSchema = z.enum(['in_stock', 'sold', 'wholesaled']);
export type VehicleStatus = z.infer<typeof VehicleStatusSchema>;

export const VehicleStatusFilterSchema = z.enum(['in_stock', 'sold', 'wholesaled', 'all']);
export type VehicleStatusFilter = z.infer<typeof VehicleStatusFilterSchema>;

export const VehicleSortSchema = z.enum([
    '-priority',
    'priority',
    '-age',
    'age',
    '-holdingCost',
    'holdingCost',
    '-listPrice',
    'listPrice',
    '-costPrice',
    'costPrice',
    '-stockedOn',
    'stockedOn',
    '-year',
    'year',
    'make',
    '-make',
]);
export type VehicleSort = z.infer<typeof VehicleSortSchema>;

export const AgeBucketSummarySchema = z.object({
    bucket: AgeBucketSchema,
    units: z.number().int(),
    stockValueAtCost: z.number(),
    holdingCost: z.number(),
});
export type AgeBucketSummaryDto = z.infer<typeof AgeBucketSummarySchema>;

export const AgingPlanStageSchema = z.object({
    stage: z.enum(['no_plan', 'proposed', 'approved']),
    units: z.number().int(),
    dailyCost: z.number(),
});
export type AgingPlanStageDto = z.infer<typeof AgingPlanStageSchema>;

export const ApproachingAgingSchema = z.object({
    windowDays: z.number().int(),
    units: z.number().int(),
    minAgeDays: z.number().int(),
    maxAgeDays: z.number().int(),
    dailyCost: z.number(),
});
export type ApproachingAgingDto = z.infer<typeof ApproachingAgingSchema>;

export const ModelStockSchema = z.object({
    make: z.string(),
    model: z.string(),
    unitsInStock: z.number().int(),
    agingUnits: z.number().int(),
    agingDailyCost: z.number(),
    daysSupply: z.number().nullable(),
    soldLast90Days: z.number().int(),
    holdOrdering: z.boolean(),
});
export type ModelStockDto = z.infer<typeof ModelStockSchema>;

export const InventorySummarySchema = z.object({
    dealershipId: z.number().int(),
    asOf: z.string(),
    agingThresholdDays: z.number().int(),
    unitsInStock: z.number().int(),
    agingUnits: z.number().int(),
    agingShare: z.number(),
    stockValueAtCost: z.number(),
    holdingCostToDate: z.number(),
    dailyCost: z.number(),
    agingDailyCost: z.number(),
    dailyInterest: z.number(),
    agingDailyInterest: z.number(),
    agingUnitsWithoutAction: z.number().int(),
    longestAgingWithoutActionDays: z.number().int().nullable(),
    agingHoldingCostToDate: z.number(),
    agingGrossMargin: z.number(),
    agingNetMargin: z.number(),
    agingDaysUntilMarginGone: z.number().int().nullable(),
    agingPlanCoverage: z.array(AgingPlanStageSchema),
    approachingAging: ApproachingAgingSchema,
    stockByModel: z.array(ModelStockSchema),
    buckets: z.array(AgeBucketSummarySchema),
});
export type InventorySummaryDto = z.infer<typeof InventorySummarySchema>;

export const OpenActionSchema = z.object({
    id: z.number().int(),
    type: ActionTypeSchema,
    status: ActionStatusSchema,
    version: z.number().int(),
    createdBy: z.string(),
});
export type OpenActionDto = z.infer<typeof OpenActionSchema>;

export const VehicleSummarySchema = z.object({
    id: z.number().int(),
    vin: z.string(),
    dealershipId: z.number().int(),
    make: z.string(),
    model: z.string(),
    year: z.number().int(),
    trim: z.string().nullable(),
    status: VehicleStatusSchema,
    stockedOn: z.string(),
    soldOn: z.string().nullable(),
    ageDays: z.number().int(),
    ageBucket: AgeBucketSchema,
    isAging: z.boolean(),
    isPriorModelYear: z.boolean(),
    costPrice: z.number(),
    listPrice: z.number(),
    holdingCost: z.number(),
    dailyCost: z.number(),
    dailyInterest: z.number(),
    netMargin: z.number(),
    daysUntilMarginGone: z.number().int().nullable(),
    daysAgingWithoutAction: z.number().int().nullable(),
    priorityScore: z.number().int(),
    recommendedAction: z.string().nullable(),
    openAction: OpenActionSchema.nullable(),
});
export type VehicleSummaryDto = z.infer<typeof VehicleSummarySchema>;

export const PriorityReasonSchema = z.object({
    code: z.string(),
    points: z.number().int(),
    message: z.string(),
});
export type PriorityReasonDto = z.infer<typeof PriorityReasonSchema>;

export const RecommendationSchema = z.object({
    type: ActionTypeSchema,
    instruction: z.string(),
    rationale: z.string(),
    expectedImpact: z.string(),
    targetPrice: z.number().nullable(),
    targetDealershipId: z.number().int().nullable(),
    targetDealershipName: z.string().nullable(),
});
export type RecommendationDto = z.infer<typeof RecommendationSchema>;

export const VehicleDetailSchema = z.object({
    vehicle: VehicleSummarySchema,
    dailyCost: z.number(),
    grossMargin: z.number(),
    modelDaysSupply: z.number().nullable(),
    agingThresholdDays: z.number().int(),
    priorityReasons: z.array(PriorityReasonSchema),
    recommendation: RecommendationSchema.nullable(),
});
export type VehicleDetailDto = z.infer<typeof VehicleDetailSchema>;

export const PagedVehiclesSchema = z.object({
    items: z.array(VehicleSummarySchema),
    page: z.number().int(),
    pageSize: z.number().int(),
    totalItems: z.number().int(),
    totalPages: z.number().int(),
});
export type PagedVehiclesDto = z.infer<typeof PagedVehiclesSchema>;

export const QueueStageSchema = z.enum(['all', 'needs_action', 'proposed', 'approved']);
export type QueueStage = z.infer<typeof QueueStageSchema>;

/** One page of the aging vehicles at a stage, most urgent first, with the count at every stage. */
export const ActionQueueSchema = z.object({
    stage: QueueStageSchema,
    vehicles: PagedVehiclesSchema,
    counts: z.object({
        all: z.number().int(),
        needsAction: z.number().int(),
        proposed: z.number().int(),
        approved: z.number().int(),
    }),
});
export type ActionQueueDto = z.infer<typeof ActionQueueSchema>;

export const VehicleSearchParamsSchema = z.object({
    make: z.string().optional(),
    model: z.string().optional(),
    minAge: z.coerce.number().int().min(0).optional(),
    maxAge: z.coerce.number().int().min(0).optional(),
    ageBucket: AgeBucketSchema.optional(),
    aging: z
        .union([z.boolean(), z.enum(['true', 'false'])])
        .transform((value) => (value === 'true' ? true : value === 'false' ? false : value))
        .optional(),
    status: VehicleStatusFilterSchema.optional().default('in_stock'),
    sort: VehicleSortSchema.optional().default('-age'),
    page: z.coerce.number().int().min(1).optional().default(1),
    pageSize: z.coerce.number().int().min(1).max(100).optional().default(25),
});
export type VehicleSearchParams = z.input<typeof VehicleSearchParamsSchema>;
export type NormalizedVehicleSearchParams = z.output<typeof VehicleSearchParamsSchema>;

/**
 * Strips age filters when status !== 'in_stock' so the backend never rejects
 * requests with 400 validation errors.
 */
export function toApiVehicleQuery(params: NormalizedVehicleSearchParams) {
    const isInStock = (params.status ?? 'in_stock') === 'in_stock';
    return {
        make: params.make || undefined,
        model: params.model || undefined,
        status: params.status ?? 'in_stock',
        sort: params.sort ?? '-age',
        page: params.page ?? 1,
        pageSize: params.pageSize ?? 25,
        minAge: isInStock ? params.minAge : undefined,
        maxAge: isInStock ? params.maxAge : undefined,
        ageBucket: isInStock ? params.ageBucket : undefined,
        aging: isInStock ? params.aging : undefined,
    };
}
