import { http, HttpResponse } from 'msw';
import type { DealershipDto } from '@/features/dealerships/model/dealership.schemas';
import type {
    InventorySummaryDto,
    PagedVehiclesDto,
    VehicleSummaryDto,
} from '@/features/inventory/model/inventory.schemas';
import { buildDealership, buildPage, buildSummary } from '@/test/fixtures';
import { server } from '@/test/server';

const API = '/api/v1';

interface StubOptions {
    dealerships?: DealershipDto[];
    summary?: InventorySummaryDto;
    /** Either a fixed list, or a function that builds the page from the request's query string. */
    vehicles?: VehicleSummaryDto[] | ((query: URLSearchParams) => PagedVehiclesDto);
}

/**
 * Registers the read endpoints every page needs and records each vehicle search,
 * so a test can assert which dealership and filters the page asked for.
 */
export function stubInventoryApi({
    dealerships = [buildDealership()],
    summary = buildSummary(),
    vehicles = [],
}: StubOptions = {}) {
    const vehicleSearches: { dealershipId: number; query: URLSearchParams }[] = [];
    const queueRequests: URLSearchParams[] = [];

    server.use(
        http.get(`${API}/dealerships`, () => HttpResponse.json(dealerships)),
        http.get(`${API}/dealerships/:dealershipId/inventory-summary`, ({ params }) =>
            HttpResponse.json({ ...summary, dealershipId: Number(params.dealershipId) }),
        ),
        http.get(`${API}/dealerships/:dealershipId/vehicles`, ({ params, request }) => {
            const query = new URL(request.url).searchParams;
            vehicleSearches.push({ dealershipId: Number(params.dealershipId), query });
            return HttpResponse.json(typeof vehicles === 'function' ? vehicles(query) : buildPage(vehicles));
        }),
        // The queue endpoint does on the server what the list of vehicles implies: stage counts, stage filter, paging.
        http.get(`${API}/dealerships/:dealershipId/action-queue`, ({ request }) => {
            const query = new URL(request.url).searchParams;
            const all = typeof vehicles === 'function' ? vehicles(new URLSearchParams()).items : vehicles;
            const stageOf = (vehicle: VehicleSummaryDto) =>
                vehicle.openAction?.status === 'proposed' || vehicle.openAction?.status === 'approved'
                    ? vehicle.openAction.status
                    : 'needs_action';
            const stage = query.get('stage') ?? 'all';
            const atStage = stage === 'all' ? all : all.filter((vehicle) => stageOf(vehicle) === stage);
            const page = Number(query.get('page') ?? 1);
            const pageSize = Number(query.get('pageSize') ?? 25);
            queueRequests.push(query);
            return HttpResponse.json({
                stage,
                vehicles: {
                    items: atStage.slice((page - 1) * pageSize, page * pageSize),
                    page,
                    pageSize,
                    totalItems: atStage.length,
                    totalPages: Math.ceil(atStage.length / pageSize),
                },
                counts: {
                    all: all.length,
                    needsAction: all.filter((vehicle) => stageOf(vehicle) === 'needs_action').length,
                    proposed: all.filter((vehicle) => stageOf(vehicle) === 'proposed').length,
                    approved: all.filter((vehicle) => stageOf(vehicle) === 'approved').length,
                },
            });
        }),
    );

    return { vehicleSearches, queueRequests };
}

export function stubServerError(path: string) {
    server.use(
        http.get(`${API}${path}`, () =>
            HttpResponse.json(
                { status: 500, code: 'server_error', title: 'Server error', detail: 'Something broke.' },
                { status: 500 },
            ),
        ),
    );
}
