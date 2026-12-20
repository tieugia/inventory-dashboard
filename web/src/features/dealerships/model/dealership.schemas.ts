import { z } from 'zod';

export const DealershipSchema = z.object({
    id: z.number().int(),
    name: z.string(),
    timeZone: z.string(),
    agingThresholdDays: z.number().int(),
    floorplanRate: z.number(),
    localDate: z.string(),
});

export type DealershipDto = z.infer<typeof DealershipSchema>;
