import { z } from 'zod';
import {
    ActionEventSchema,
    ActionSchema,
    type ActionDto,
    type ActionEventDto,
    type CreateActionRequest,
    type UpdateActionRequest,
} from '@/features/actions/model/action.schemas';
import { httpClient, type HttpResponse } from '@/shared/api/http-client';

const ActionListSchema = z.array(ActionSchema);
const ActionEventListSchema = z.array(ActionEventSchema);

export async function listVehicleActions(vehicleId: number, signal?: AbortSignal): Promise<ActionDto[]> {
    const { data } = await httpClient.request({
        path: `/vehicles/${vehicleId}/actions`,
        signal,
        schema: ActionListSchema,
    });
    return data;
}

export async function listActionEvents(actionId: number, signal?: AbortSignal): Promise<ActionEventDto[]> {
    const { data } = await httpClient.request({
        path: `/actions/${actionId}/events`,
        signal,
        schema: ActionEventListSchema,
    });
    return data;
}

export async function createVehicleAction(params: {
    vehicleId: number;
    request: CreateActionRequest;
    actor: string;
}): Promise<HttpResponse<ActionDto>> {
    return httpClient.request({
        method: 'POST',
        path: `/vehicles/${params.vehicleId}/actions`,
        body: params.request,
        actor: params.actor,
        schema: ActionSchema,
    });
}

export async function updateActionStatus(params: {
    actionId: number;
    version: number;
    request: UpdateActionRequest;
    actor: string;
}): Promise<HttpResponse<ActionDto>> {
    return httpClient.request({
        method: 'PATCH',
        path: `/actions/${params.actionId}`,
        body: params.request,
        actor: params.actor,
        etag: `"${params.version}"`,
        schema: ActionSchema,
    });
}
