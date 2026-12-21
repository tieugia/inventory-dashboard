import { httpClient } from '@/shared/api/http-client';
import {
    ActionQueueSchema,
    InventorySummarySchema,
    PagedVehiclesSchema,
    toApiVehicleQuery,
    VehicleDetailSchema,
    type ActionQueueDto,
    type InventorySummaryDto,
    type NormalizedVehicleSearchParams,
    type PagedVehiclesDto,
    type VehicleDetailDto,
    type QueueStage,
} from '@/features/inventory/model/inventory.schemas';

export async function getInventorySummary(
    dealershipId: number,
    signal?: AbortSignal,
): Promise<InventorySummaryDto> {
    const { data } = await httpClient.request({
        path: `/dealerships/${dealershipId}/inventory-summary`,
        signal,
        schema: InventorySummarySchema,
    });
    return data;
}

export async function searchVehicles(
    dealershipId: number,
    params: NormalizedVehicleSearchParams,
    signal?: AbortSignal,
): Promise<PagedVehiclesDto> {
    const { data } = await httpClient.request({
        path: `/dealerships/${dealershipId}/vehicles`,
        query: toApiVehicleQuery(params),
        signal,
        schema: PagedVehiclesSchema,
    });
    return data;
}

export async function getVehicleDetail(vehicleId: number, signal?: AbortSignal): Promise<VehicleDetailDto> {
    const { data } = await httpClient.request({
        path: `/vehicles/${vehicleId}`,
        signal,
        schema: VehicleDetailSchema,
    });
    return data;
}

/** The server scores, orders and pages the queue; the browser only asks for the stage and page it shows. */
export async function getActionQueue(
    dealershipId: number,
    stage: QueueStage,
    page: number,
    signal?: AbortSignal,
): Promise<ActionQueueDto> {
    const { data } = await httpClient.request({
        path: `/dealerships/${dealershipId}/action-queue`,
        query: { stage, page, pageSize: ACTION_QUEUE_PAGE_SIZE },
        signal,
        schema: ActionQueueSchema,
    });
    return data;
}

export const ACTION_QUEUE_PAGE_SIZE = 25;
