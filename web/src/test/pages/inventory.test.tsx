import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { buildPage, buildVehicle } from '@/test/fixtures';
import { renderApp } from '@/test/render-app';
import { stubInventoryApi, stubServerError } from '@/test/stub-api';

describe('Inventory page', () => {
    it('lists vehicles using the filters from the URL', async () => {
        const { vehicleSearches } = stubInventoryApi({
            vehicles: [
                buildVehicle({ id: 1, make: 'Toyota', model: 'Camry' }),
                buildVehicle({ id: 2, make: 'Toyota', model: 'Corolla', isAging: false, ageDays: 20 }),
            ],
        });

        renderApp('/inventory?make=Toyota&ageBucket=90%2B');

        expect(await screen.findByText('Toyota Camry')).toBeInTheDocument();
        expect(screen.getByText('Toyota Corolla')).toBeInTheDocument();
        expect(screen.getByText('2 units')).toBeInTheDocument();

        const query = vehicleSearches.at(-1)?.query;
        expect(query?.get('make')).toBe('Toyota');
        expect(query?.get('ageBucket')).toBe('90+');
        expect(query?.get('status')).toBe('in_stock');
    });

    it('asks for the next page when Next is clicked', async () => {
        const { vehicleSearches } = stubInventoryApi({
            vehicles: (query) => {
                const page = Number(query.get('page'));
                return buildPage([buildVehicle({ id: page, model: `Model ${page}` })], {
                    page,
                    totalItems: 50,
                    totalPages: 2,
                });
            },
        });

        const { router } = renderApp('/inventory');
        expect(await screen.findByText('Toyota Model 1')).toBeInTheDocument();

        await userEvent.setup().click(screen.getByRole('button', { name: /next/i }));

        expect(await screen.findByText('Toyota Model 2')).toBeInTheDocument();
        expect(vehicleSearches.at(-1)?.query.get('page')).toBe('2');
        await waitFor(() => expect(router.state.location.search).toMatchObject({ page: 2 }));
    });

    it('offers to clear the filters when nothing matches', async () => {
        stubInventoryApi({ vehicles: [] });

        renderApp('/inventory?make=Nothing');

        expect(await screen.findByText('No vehicles match your filters')).toBeInTheDocument();
        expect(screen.getByRole('button', { name: 'Clear filters' })).toBeInTheDocument();
    });

    it('shows an error when the vehicle search fails', async () => {
        stubInventoryApi();
        stubServerError('/dealerships/1/vehicles');

        renderApp('/inventory');

        expect(await screen.findByText('Unable to load data')).toBeInTheDocument();
    });
});
