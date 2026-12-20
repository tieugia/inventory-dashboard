import { z } from 'zod';

export const MAX_ACTION_NOTE_LENGTH = 1000;

export const ActionTypeSchema = z.enum(['price_reduction', 'transfer', 'wholesale', 'promotion', 'other']);
export type ActionType = z.infer<typeof ActionTypeSchema>;

export const ActionStatusSchema = z.enum(['proposed', 'approved', 'done', 'cancelled']);
export type ActionStatus = z.infer<typeof ActionStatusSchema>;

export const TransitionStatusSchema = z.enum(['approved', 'done', 'cancelled']);
export type TransitionStatus = z.infer<typeof TransitionStatusSchema>;

export const ActionSchema = z.object({
    id: z.number().int(),
    vehicleId: z.number().int(),
    type: ActionTypeSchema,
    status: ActionStatusSchema,
    note: z.string().nullable(),
    targetPrice: z.number().nullable(),
    targetDealershipId: z.number().int().nullable(),
    createdBy: z.string(),
    createdAt: z.string(),
    updatedAt: z.string(),
    version: z.number().int(),
    allowedNextStatuses: z.array(ActionStatusSchema),
});
export type ActionDto = z.infer<typeof ActionSchema>;

export const ActionEventSchema = z.object({
    id: z.number().int(),
    fromStatus: ActionStatusSchema.nullable(),
    toStatus: ActionStatusSchema,
    actor: z.string(),
    note: z.string().nullable(),
    at: z.string(),
});
export type ActionEventDto = z.infer<typeof ActionEventSchema>;

export interface CreateActionRequest {
    type: ActionType;
    note?: string | null;
    targetPrice?: number | null;
    targetDealershipId?: number | null;
}

export interface UpdateActionRequest {
    status: TransitionStatus;
    note?: string | null;
}

export interface CreateActionFormValues {
    type: ActionType;
    note: string;
    targetPrice: string;
    targetDealershipId: string;
}

export function createActionFormSchema(vehicleListPrice: number, vehicleDealershipId: number) {
    return z
        .object({
            type: ActionTypeSchema,
            note: z
                .string()
                .max(MAX_ACTION_NOTE_LENGTH, `Note must be at most ${MAX_ACTION_NOTE_LENGTH} characters.`),
            targetPrice: z.string(),
            targetDealershipId: z.string(),
        })
        .superRefine((values, ctx) => {
            const trimmedPrice = values.targetPrice.trim();
            const parsedPrice = trimmedPrice === '' ? null : Number(trimmedPrice);

            if (
                trimmedPrice !== '' &&
                (parsedPrice === null || !Number.isFinite(parsedPrice) || parsedPrice <= 0)
            ) {
                ctx.addIssue({
                    code: 'custom',
                    path: ['targetPrice'],
                    message: 'Target price must be a number greater than 0.',
                });
            }

            if (values.type === 'price_reduction') {
                if (parsedPrice === null) {
                    ctx.addIssue({
                        code: 'custom',
                        path: ['targetPrice'],
                        message: 'Target price is required for a price reduction.',
                    });
                } else if (Number.isFinite(parsedPrice) && parsedPrice >= vehicleListPrice) {
                    ctx.addIssue({
                        code: 'custom',
                        path: ['targetPrice'],
                        message: `Must be below the current list price ($${vehicleListPrice.toLocaleString('en-US')}).`,
                    });
                }
            }

            const trimmedDealer = values.targetDealershipId.trim();
            if (trimmedDealer !== '') {
                if (values.type !== 'transfer') {
                    ctx.addIssue({
                        code: 'custom',
                        path: ['targetDealershipId'],
                        message: 'Target dealership is only allowed for a transfer.',
                    });
                } else if (Number(trimmedDealer) === vehicleDealershipId) {
                    ctx.addIssue({
                        code: 'custom',
                        path: ['targetDealershipId'],
                        message: 'Must be a different dealership than the vehicle’s current store.',
                    });
                }
            }
        });
}
