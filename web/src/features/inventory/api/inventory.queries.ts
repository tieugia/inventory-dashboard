import { keepPreviousData, useQuery } from '@tanstack/react-query';
import {
    getActionQueue,
    getInventorySummary,
    getVehicleDetail,
    searchVehicles,
} from '@/features/inventory/api/inventory.api';
import {
    toApiVehicleQuery,
    type NormalizedVehicleSearchParams,
    type QueueStage,
} from '@/features/inventory/model/inventory.schemas';
import { queryKeys } from '@/shared/api/query-keys';

export function useInventorySummaryQuery(dealershipId: number | null) {
    return useQuery({
        queryKey: queryKeys.inventory.summary(dealershipId ?? -1),
        queryFn: ({ signal }) => getInventorySummary(dealershipId as number, signal),
        enabled: dealershipId !== null,
    });
}

export function useVehiclesQuery(dealershipId: number | null, params: NormalizedVehicleSearchParams) {
    const normalizedQuery = toApiVehicleQuery(params);
    return useQuery({
        queryKey: queryKeys.inventory.vehicles(dealershipId ?? -1, normalizedQuery),
        queryFn: ({ signal }) => searchVehicles(dealershipId as number, params, signal),
        enabled: dealershipId !== null,
        placeholderData: keepPreviousData,
    });
}

export function useVehicleDetailQuery(vehicleId: number | null) {
    return useQuery({
        queryKey: queryKeys.inventory.vehicleDetail(vehicleId ?? -1),
        queryFn: ({ signal }) => getVehicleDetail(vehicleId as number, signal),
        enabled: vehicleId !== null,
    });
}

export function useActionQueueQuery(dealershipId: number | null, stage: QueueStage, page: number) {
    return useQuery({
        queryKey: queryKeys.inventory.actionQueue(dealershipId ?? -1, stage, page),
        queryFn: ({ signal }) => getActionQueue(dealershipId as number, stage, page, signal),
        enabled: dealershipId !== null,
        // Keep the current page on screen while the next one loads.
        placeholderData: keepPreviousData,
    });
}
