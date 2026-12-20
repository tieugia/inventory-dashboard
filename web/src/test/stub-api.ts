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
    );

    return { vehicleSearches };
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
