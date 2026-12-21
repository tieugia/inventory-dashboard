import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';
import type { ActionDto, ActionStatus } from '@/features/actions/model/action.schemas';
import { VehicleDetailSheet } from '@/features/inventory/ui/vehicle-detail-sheet';
import { buildAction, buildVehicle, buildVehicleDetail } from '@/test/fixtures';
import { renderWithProviders } from '@/test/render-with-providers';
import { server } from '@/test/server';

const API = '/api/v1';
const VEHICLE_ID = 1;

/** Stubs the endpoints the sheet calls. `serverVersion` lets a test simulate another user's edit. */
function stubActionApi() {
    const state: { action: ActionDto | null; serverVersion: number } = { action: null, serverVersion: 1 };
    const etag = () => ({ ETag: `"${state.serverVersion}"` });
    const currentAction = () => (state.action ? { ...state.action, version: state.serverVersion } : null);

    server.use(
        http.get(`${API}/dealerships`, () => HttpResponse.json([])),
        http.get(`${API}/vehicles/${VEHICLE_ID}`, () => {
            const action = currentAction();
            const openAction = action && {
                id: action.id,
                type: action.type,
                status: action.status,
                version: action.version,
                createdBy: action.createdBy,
            };
            const detail = buildVehicleDetail(buildVehicle({ id: VEHICLE_ID, openAction }));
            return HttpResponse.json(action ? { ...detail, recommendation: null } : detail);
        }),
        http.get(`${API}/vehicles/${VEHICLE_ID}/actions`, () => {
            const action = currentAction();
            return HttpResponse.json(action ? [action] : []);
        }),
        http.post(`${API}/vehicles/${VEHICLE_ID}/actions`, () => {
            state.action = buildAction({ vehicleId: VEHICLE_ID });
            return HttpResponse.json(currentAction(), { status: 201, headers: etag() });
        }),
        http.get(`${API}/actions/:actionId/events`, () => HttpResponse.json([])),
        http.patch(`${API}/actions/:actionId`, async ({ request }) => {
            if (!state.action) return new HttpResponse(null, { status: 404 });
            if (request.headers.get('If-Match') !== `"${state.serverVersion}"`) {
                return HttpResponse.json(
                    { status: 412, code: 'version_conflict', title: 'Precondition failed', detail: 'Stale.' },
                    { status: 412 },
                );
            }
            const { status } = (await request.json()) as { status: ActionStatus };
            state.serverVersion += 1;
            state.action = {
                ...state.action,
                status,
                allowedNextStatuses: status === 'approved' ? ['done', 'cancelled'] : [],
            };
            return HttpResponse.json(currentAction(), { headers: etag() });
        }),
    );
    return state;
}

async function proposeThenApprove(user: ReturnType<typeof userEvent.setup>, beforeApprove?: () => void) {
    await user.click(await screen.findByRole('button', { name: /propose recommended/i }));
    expect(await screen.findByText(/open action/i)).toBeInTheDocument();
    expect(await screen.findAllByText('v1')).not.toHaveLength(0);

    beforeApprove?.();

    const [approve] = await screen.findAllByRole('button', { name: /^approve$/i });
    if (!approve) throw new Error('Approve button not found');
    await user.click(approve);
    await user.click(await screen.findByRole('button', { name: /confirm approval/i }));
}

describe('VehicleDetailSheet action workflow', () => {
    it('proposes the recommended action and approves it with the current ETag', async () => {
        const state = stubActionApi();
        renderWithProviders(<VehicleDetailSheet vehicleId={VEHICLE_ID} onClose={() => undefined} />);

        await proposeThenApprove(userEvent.setup());

        expect(await screen.findAllByText('v2')).not.toHaveLength(0);
        expect(await screen.findAllByText('Approved')).not.toHaveLength(0);
        expect(state.action?.status).toBe('approved');
    });

    it('shows what the suggested action is expected to change, next to why it is suggested', async () => {
        stubActionApi();
        renderWithProviders(<VehicleDetailSheet vehicleId={VEHICLE_ID} onClose={() => undefined} />);

        expect(await screen.findByText('Expected impact')).toBeInTheDocument();
        expect(
            screen.getByText('Gives up $1,000 of margin and leaves $2,500 at the new price.'),
        ).toBeInTheDocument();
        expect(screen.getByText('Why we suggest this')).toBeInTheDocument();
    });

    it('does not let the person who proposed an action approve it', async () => {
        const state = stubActionApi();
        // The default user of the app proposes, so the action is theirs.
        state.action = buildAction({ vehicleId: VEHICLE_ID, createdBy: 'lan.nguyen' });
        renderWithProviders(<VehicleDetailSheet vehicleId={VEHICLE_ID} onClose={() => undefined} />);

        expect(
            await screen.findByText(/You proposed this, so someone else must approve it/),
        ).toBeInTheDocument();
        expect(screen.getAllByRole('button', { name: /^approve$/i })[0]).toBeDisabled();
        expect(screen.getAllByRole('button', { name: /^cancel$/i })[0]).toBeEnabled();
    });

    it('refreshes to the latest version after a 412 stale ETag conflict', async () => {
        const state = stubActionApi();
        renderWithProviders(<VehicleDetailSheet vehicleId={VEHICLE_ID} onClose={() => undefined} />);

        await proposeThenApprove(userEvent.setup(), () => {
            state.serverVersion = 5;
        });

        expect(await screen.findAllByText('v5')).not.toHaveLength(0);
        expect(state.action?.status).toBe('proposed');
    });
});
