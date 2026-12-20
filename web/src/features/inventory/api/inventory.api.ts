import { httpClient } from '@/shared/api/http-client';
import {
    InventorySummarySchema,
    PagedVehiclesSchema,
    toApiVehicleQuery,
    VehicleDetailSchema,
    type InventorySummaryDto,
    type NormalizedVehicleSearchParams,
    type PagedVehiclesDto,
    type VehicleDetailDto,
    type VehicleSummaryDto,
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

export async function getActionQueue(dealershipId: number, signal?: AbortSignal) {
    // Page by a stored field so the API only scores the vehicles on each page.
    const params = { status: 'in_stock', aging: true, sort: '-age', pageSize: 100 } as const;
    const first = await searchVehicles(dealershipId, { ...params, page: 1 }, signal);
    const all = [...first.items];
    for (let page = 2; page <= first.totalPages; page++) {
        const result = await searchVehicles(dealershipId, { ...params, page }, signal);
        all.push(...result.items);
    }

    all.sort((a, b) => b.priorityScore - a.priorityScore || b.ageDays - a.ageDays || a.id - b.id);
    const queue = {
        all,
        needs_action: [] as VehicleSummaryDto[],
        proposed: [] as VehicleSummaryDto[],
        approved: [] as VehicleSummaryDto[],
    };
    for (const vehicle of all) {
        const status = vehicle.openAction?.status;
        if (status === 'proposed' || status === 'approved') queue[status].push(vehicle);
        else queue.needs_action.push(vehicle);
    }
    return queue;
}
