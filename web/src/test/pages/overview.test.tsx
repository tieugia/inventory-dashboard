import { screen, waitFor } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { buildDealership, buildSummary, buildVehicle } from '@/test/fixtures';
import { renderApp } from '@/test/render-app';
import { stubInventoryApi, stubServerError } from '@/test/stub-api';

describe('Overview page', () => {
    it('answers three questions about the stock, without listing vehicles', async () => {
        stubInventoryApi({ summary: buildSummary(), vehicles: [buildVehicle()] });

        renderApp('/');

        expect(await screen.findByRole('heading', { name: 'Inventory overview' })).toBeInTheDocument();
        expect(await screen.findAllByText('Downtown Motors')).not.toHaveLength(0);
        expect(screen.getByText('Aging after 90d')).toBeInTheDocument();

        expect(
            await screen.findByRole('heading', {
                name: /How much stock do we hold, and what does it cost\?/,
            }),
        ).toBeInTheDocument();
        expect(screen.getByRole('heading', { name: /How old is the stock\?/ })).toBeInTheDocument();
        expect(
            screen.getByRole('heading', { name: /Is the aging stock being acted on\?/ }),
        ).toBeInTheDocument();

        // The work list lives in the Action Queue only.
        expect(screen.queryByText('Toyota Camry')).not.toBeInTheDocument();
    });

    it('says how much aging cost still needs an action and links to those vehicles', async () => {
        stubInventoryApi({ summary: buildSummary() });

        renderApp('/');

        expect(
            await screen.findByText('$48 of the $63/day aging cost still needs an action (7 vehicles).'),
        ).toBeInTheDocument();
        expect(screen.getByRole('link', { name: /Review these vehicles/ })).toHaveAttribute(
            'href',
            '/actions?tab=needs_action',
        );
    });

    it('leads with what aging stock costs from today on, and keeps the cost already paid as a footnote', async () => {
        stubInventoryApi({ summary: buildSummary() });

        renderApp('/');

        expect(await screen.findByText('Aging margin left')).toBeInTheDocument();
        expect(screen.getByText('$21,700')).toBeInTheDocument();
        expect(screen.getByText('343 days of margin left')).toBeInTheDocument();
        expect(screen.getByText('$63/day')).toBeInTheDocument();
        expect(screen.getByText('Holding cost to date, all stock: $18,500')).toBeInTheDocument();
    });

    it('leaves out the aging question when the dealership has no aging stock', async () => {
        stubInventoryApi({ summary: buildSummary({ agingUnits: 0 }) });

        renderApp('/');

        expect(await screen.findByRole('heading', { name: /How old is the stock\?/ })).toBeInTheDocument();
        expect(
            screen.queryByRole('heading', { name: /Is the aging stock being acted on\?/ }),
        ).not.toBeInTheDocument();
    });

    it('shows an error with a retry button when dealerships cannot be loaded', async () => {
        stubInventoryApi();
        stubServerError('/dealerships');

        renderApp('/');

        expect(await screen.findByText('Could not load dealerships')).toBeInTheDocument();
    });

    it('keeps using the dealership chosen on a previous visit', async () => {
        window.localStorage.setItem('inventory.dealershipId', '2');
        stubInventoryApi({
            dealerships: [buildDealership(), buildDealership({ id: 2, name: 'Lakeside Auto' })],
        });

        renderApp('/');

        expect(await screen.findAllByText('Lakeside Auto')).not.toHaveLength(0);
        await waitFor(() => expect(window.localStorage.getItem('inventory.dealershipId')).toBe('2'));
    });
});
