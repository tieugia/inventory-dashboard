import { http, HttpResponse } from 'msw';
import { expect, it } from 'vitest';
import { buildVehicle } from '@/test/fixtures';
import { server } from '@/test/server';
import { getActionQueue } from './inventory.api';

it('includes the 101st vehicle in both the priority order and the approved tab', async () => {
    const vehicles = Array.from({ length: 101 }, (_, index) =>
        buildVehicle({
            id: index + 1,
            priorityScore: index,
            openAction:
                index === 100
                    ? { id: 1, type: 'promotion', status: 'approved', version: 2, createdBy: 'lan.nguyen' }
                    : null,
        }),
    );
    server.use(
        http.get('/api/v1/dealerships/1/vehicles', ({ request }) => {
            const params = new URL(request.url).searchParams;
            const page = Number(params.get('page'));
            const pageSize = Number(params.get('pageSize'));
            return HttpResponse.json({
                items: vehicles.slice((page - 1) * pageSize, page * pageSize),
                page,
                pageSize,
                totalPages: 2,
                totalItems: vehicles.length,
            });
        }),
    );
    const queue = await getActionQueue(1);
    expect(queue.all).toHaveLength(101);
    expect(queue.all[0]?.id).toBe(101);
    expect(queue.approved.map((v) => v.id)).toEqual([101]);
    expect(queue.needs_action).toHaveLength(100);
});
