import { z } from 'zod';
import { httpClient } from '@/shared/api/http-client';
import { DealershipSchema, type DealershipDto } from '@/features/dealerships/model/dealership.schemas';

const DealershipListSchema = z.array(DealershipSchema);

export async function listDealerships(signal?: AbortSignal): Promise<DealershipDto[]> {
    const { data } = await httpClient.request({
        path: '/dealerships',
        signal,
        schema: DealershipListSchema,
    });
    return data;
}
