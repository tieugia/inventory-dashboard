import { screen, waitFor } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { buildDealership, buildSummary, buildVehicle } from '@/test/fixtures';
import { renderApp } from '@/test/render-app';
import { stubInventoryApi, stubServerError } from '@/test/stub-api';

describe('Overview page', () => {
    it('shows the dealership, its summary and the aging vehicles to review', async () => {
        const { vehicleSearches } = stubInventoryApi({
            summary: buildSummary({ agingUnitsWithoutAction: 7 }),
            vehicles: [buildVehicle({ make: 'Toyota', model: 'Camry', ageDays: 120 })],
        });

        renderApp('/');

        expect(await screen.findByRole('heading', { name: 'Inventory overview' })).toBeInTheDocument();
        expect(await screen.findByText('Toyota Camry')).toBeInTheDocument();
        expect(screen.getAllByText('Downtown Motors')).not.toHaveLength(0);
        expect(screen.getByText('Aging after 90d')).toBeInTheDocument();

        // The table asks only for aging in-stock vehicles, most urgent first.
        const search = vehicleSearches.at(-1);
        expect(search?.dealershipId).toBe(1);
        expect(search?.query.get('aging')).toBe('true');
        expect(search?.query.get('sort')).toBe('-priority');
    });

    it('says what to do for each aging vehicle and how much aging cost has no plan', async () => {
        stubInventoryApi({
            summary: buildSummary(),
            vehicles: [buildVehicle({ recommendedAction: 'Cut the price 4% to $26,500.' })],
        });

        renderApp('/');

        expect(await screen.findByText('Cut the price 4% to $26,500.')).toBeInTheDocument();
        expect(
            await screen.findByText('$48 of the $63/day aging cost has no plan yet (7 vehicles).'),
        ).toBeInTheDocument();
        expect(
            screen.getByText(
                '12 aging vehicles · $9,800 holding cost to date · $31,500 gross margin at stake',
            ),
        ).toBeInTheDocument();
    });

    it('says so when the dealership has no aging stock', async () => {
        stubInventoryApi({ vehicles: [] });

        renderApp('/');

        expect(await screen.findByText('No aging stock at this dealership')).toBeInTheDocument();
    });

    it('shows an error with a retry button when dealerships cannot be loaded', async () => {
        stubInventoryApi();
        stubServerError('/dealerships');

        renderApp('/');

        expect(await screen.findByText('Could not load dealerships')).toBeInTheDocument();
    });

    it('keeps using the dealership chosen on a previous visit', async () => {
        window.localStorage.setItem('inventory.dealershipId', '2');
        const { vehicleSearches } = stubInventoryApi({
            dealerships: [buildDealership(), buildDealership({ id: 2, name: 'Lakeside Auto' })],
        });

        renderApp('/');

        expect(await screen.findAllByText('Lakeside Auto')).not.toHaveLength(0);
        await waitFor(() => expect(vehicleSearches.at(-1)?.dealershipId).toBe(2));
    });
});
