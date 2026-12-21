import { http, HttpResponse } from 'msw';
import { expect, it } from 'vitest';
import { buildVehicle } from '@/test/fixtures';
import { server } from '@/test/server';
import { ACTION_QUEUE_PAGE_SIZE, getActionQueue } from './inventory.api';

it('asks the server for one stage and one page of the queue, and takes the stage counts from it', async () => {
    const requests: URLSearchParams[] = [];
    server.use(
        http.get('/api/v1/dealerships/1/action-queue', ({ request }) => {
            const query = new URL(request.url).searchParams;
            requests.push(query);
            return HttpResponse.json({
                stage: query.get('stage'),
                vehicles: {
                    items: [buildVehicle({ id: 101 })],
                    page: Number(query.get('page')),
                    pageSize: Number(query.get('pageSize')),
                    totalItems: 101,
                    totalPages: 5,
                },
                counts: { all: 101, needsAction: 100, proposed: 0, approved: 1 },
            });
        }),
    );

    const queue = await getActionQueue(1, 'needs_action', 5);

    expect(Object.fromEntries(requests[0] ?? [])).toEqual({
        stage: 'needs_action',
        page: '5',
        pageSize: String(ACTION_QUEUE_PAGE_SIZE),
    });
    // No vehicle is fetched just to be counted or sorted in the browser.
    expect(requests).toHaveLength(1);
    expect(queue.counts).toEqual({ all: 101, needsAction: 100, proposed: 0, approved: 1 });
    expect(queue.vehicles.items.map((vehicle) => vehicle.id)).toEqual([101]);
});
