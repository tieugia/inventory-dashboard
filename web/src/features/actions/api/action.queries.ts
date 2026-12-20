import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import {
    createVehicleAction,
    listActionEvents,
    listVehicleActions,
    updateActionStatus,
} from '@/features/actions/api/action.api';
import { ACTION_STATUS_META, ACTION_TYPE_META } from '@/features/actions/model/action.constants';
import type { CreateActionRequest, UpdateActionRequest } from '@/features/actions/model/action.schemas';
import { getErrorMessage, isApiError } from '@/shared/api/problem-details';
import { queryKeys } from '@/shared/api/query-keys';
import { useActor } from '@/shared/state/actor-context';

export function useVehicleActionsQuery(vehicleId: number | null) {
    return useQuery({
        queryKey: queryKeys.actions.byVehicle(vehicleId ?? -1),
        queryFn: ({ signal }) => listVehicleActions(vehicleId as number, signal),
        enabled: vehicleId !== null,
    });
}

export function useActionEventsQuery(actionId: number | null, enabled = true) {
    return useQuery({
        queryKey: queryKeys.actions.events(actionId ?? -1),
        queryFn: ({ signal }) => listActionEvents(actionId as number, signal),
        enabled: actionId !== null && enabled,
    });
}

export function useCreateActionMutation() {
    const queryClient = useQueryClient();
    const { actor } = useActor();

    return useMutation({
        mutationFn: (vars: { vehicleId: number; request: CreateActionRequest }) =>
            createVehicleAction({ vehicleId: vars.vehicleId, request: vars.request, actor }),
        onSuccess: async (result, vars) => {
            const label = ACTION_TYPE_META[result.data.type].label;
            toast.success(`${label} proposed`, {
                description: `Logged by ${actor} as v${result.data.version}.`,
            });
            await Promise.all([
                queryClient.invalidateQueries({ queryKey: queryKeys.inventory.all }),
                queryClient.invalidateQueries({ queryKey: queryKeys.actions.byVehicle(vars.vehicleId) }),
            ]);
        },
        onError: (error) => {
            toast.error('Could not propose action', { description: getErrorMessage(error) });
        },
    });
}

export function useUpdateActionStatusMutation() {
    const queryClient = useQueryClient();
    const { actor } = useActor();

    return useMutation({
        mutationFn: (vars: {
            actionId: number;
            vehicleId?: number;
            version: number;
            request: UpdateActionRequest;
        }) =>
            updateActionStatus({
                actionId: vars.actionId,
                version: vars.version,
                request: vars.request,
                actor,
            }),
        onSuccess: async (result, vars) => {
            const statusLabel = ACTION_STATUS_META[result.data.status].label;
            toast.success(`Action ${statusLabel.toLowerCase()}`, {
                description: `Updated by ${actor} · ETag v${result.data.version}`,
            });
            const invalidations: Promise<unknown>[] = [
                queryClient.invalidateQueries({ queryKey: queryKeys.inventory.all }),
                queryClient.invalidateQueries({ queryKey: queryKeys.actions.events(vars.actionId) }),
                queryClient.invalidateQueries({
                    queryKey: queryKeys.actions.byVehicle(result.data.vehicleId),
                }),
            ];
            await Promise.all(invalidations);
        },
        onError: async (error, vars) => {
            if (isApiError(error) && error.status === 412) {
                toast.warning('Stale version conflict (412)', {
                    description:
                        'Someone else updated this action first. Refreshed to the latest version — please review and retry.',
                });
            } else {
                toast.error('Action update failed', { description: getErrorMessage(error) });
            }
            const invalidations: Promise<unknown>[] = [
                queryClient.invalidateQueries({ queryKey: queryKeys.inventory.all }),
                queryClient.invalidateQueries({ queryKey: queryKeys.actions.events(vars.actionId) }),
            ];
            if (vars.vehicleId !== undefined) {
                invalidations.push(
                    queryClient.invalidateQueries({ queryKey: queryKeys.actions.byVehicle(vars.vehicleId) }),
                );
            }
            await Promise.all(invalidations);
        },
    });
}
