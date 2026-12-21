import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { VehicleFilters } from '@/features/inventory/ui/vehicle-filters';
import { renderWithProviders } from '@/test/render-with-providers';

describe('VehicleFilters', () => {
    it('clears and disables age filters when switching status to Sold', async () => {
        const user = userEvent.setup();
        const onChange = vi.fn();
        const onReset = vi.fn();

        renderWithProviders(
            <VehicleFilters
                params={{
                    status: 'in_stock',
                    sort: '-age',
                    page: 1,
                    pageSize: 25,
                    ageBucket: '90+',
                    aging: true,
                }}
                onChange={onChange}
                onReset={onReset}
            />,
        );

        const soldTab = screen.getByRole('tab', { name: 'Sold' });
        await user.click(soldTab);

        expect(onChange).toHaveBeenCalledWith({
            status: 'sold',
            ageBucket: undefined,
            aging: undefined,
            minAge: undefined,
            maxAge: undefined,
            page: 1,
        });
    });

    it('offers wholesaled vehicles as their own status, apart from retail sales', async () => {
        const user = userEvent.setup();
        const onChange = vi.fn();

        renderWithProviders(
            <VehicleFilters
                params={{ status: 'in_stock', sort: '-age', page: 1, pageSize: 25 }}
                onChange={onChange}
                onReset={vi.fn()}
            />,
        );

        await user.click(screen.getByRole('tab', { name: 'Wholesaled' }));

        expect(onChange).toHaveBeenCalledWith(expect.objectContaining({ status: 'wholesaled', page: 1 }));
    });

    it('disables age bucket buttons and aging switch when status is sold', () => {
        renderWithProviders(
            <VehicleFilters
                params={{
                    status: 'sold',
                    sort: '-age',
                    page: 1,
                    pageSize: 25,
                }}
                onChange={vi.fn()}
                onReset={vi.fn()}
            />,
        );

        expect(screen.getByRole('button', { name: '90+d' })).toBeDisabled();
        expect(screen.getByRole('switch', { name: /aging only/i })).toBeDisabled();
        expect(screen.getByRole('button', { name: 'Custom range' })).toBeDisabled();
    });

    const stockByModel = [
        {
            make: 'Mazda',
            model: 'CX-5',
            unitsInStock: 6,
            agingUnits: 5,
            agingDailyCost: 36,
            daysSupply: 180,
            soldLast90Days: 3,
            holdOrdering: false,
        },
        {
            make: 'Mazda',
            model: 'Mazda3',
            unitsInStock: 2,
            agingUnits: 0,
            agingDailyCost: 0,
            daysSupply: 40,
            soldLast90Days: 5,
            holdOrdering: false,
        },
        {
            make: 'Toyota',
            model: 'Camry',
            unitsInStock: 30,
            agingUnits: 0,
            agingDailyCost: 0,
            daysSupply: 45,
            soldLast90Days: 60,
            holdOrdering: false,
        },
    ];

    it('offers only the makes and models in stock, each with its unit count', async () => {
        const user = userEvent.setup();
        const onChange = vi.fn();

        renderWithProviders(
            <VehicleFilters
                params={{ status: 'in_stock', sort: '-age', page: 1, pageSize: 25 }}
                stockByModel={stockByModel}
                onChange={onChange}
                onReset={vi.fn()}
            />,
        );

        const makeSelect = screen.getByRole('combobox', { name: 'Filter by make' });
        expect(
            within(makeSelect)
                .getAllByRole('option')
                .map((option) => option.textContent),
        ).toEqual(['All makes', 'Mazda (8)', 'Toyota (30)']);

        await user.selectOptions(makeSelect, 'Mazda');
        expect(onChange).toHaveBeenCalledWith({ make: 'Mazda', model: undefined, page: 1 });

        // Picking a model before a make sets both, so the filters cannot contradict each other.
        await user.selectOptions(screen.getByRole('combobox', { name: 'Filter by model' }), 'Camry');
        expect(onChange).toHaveBeenCalledWith({ model: 'Camry', make: 'Toyota', page: 1 });
    });

    it('narrows the model choices to the chosen make and keeps a value from the URL selectable', () => {
        renderWithProviders(
            <VehicleFilters
                params={{ status: 'sold', make: 'Mazda', model: 'MX-5', sort: '-age', page: 1, pageSize: 25 }}
                stockByModel={stockByModel}
                onChange={vi.fn()}
                onReset={vi.fn()}
            />,
        );

        const modelSelect = screen.getByRole('combobox', { name: 'Filter by model' });
        // No counts while the list shows sold vehicles: the counts are units in stock.
        expect(
            within(modelSelect)
                .getAllByRole('option')
                .map((option) => option.textContent),
        ).toEqual(['All models', 'MX-5', 'CX-5', 'Mazda3']);
        expect(modelSelect).toHaveValue('MX-5');
    });

    it('toggles age bucket filter when clicked', async () => {
        const user = userEvent.setup();
        const onChange = vi.fn();

        renderWithProviders(
            <VehicleFilters
                params={{
                    status: 'in_stock',
                    sort: '-age',
                    page: 1,
                    pageSize: 25,
                }}
                onChange={onChange}
                onReset={vi.fn()}
            />,
        );

        await user.click(screen.getByRole('button', { name: '61-90d' }));
        expect(onChange).toHaveBeenCalledWith({ ageBucket: '61-90', page: 1 });
    });

    it('offers the vehicles that become aging soon as a quick filter', async () => {
        const user = userEvent.setup();
        const onChange = vi.fn();

        renderWithProviders(
            <VehicleFilters
                params={{ status: 'in_stock', ageBucket: '61-90', sort: '-age', page: 1, pageSize: 25 }}
                approachingAging={{ windowDays: 14, units: 2, minAgeDays: 77, maxAgeDays: 90, dailyCost: 60 }}
                onChange={onChange}
                onReset={vi.fn()}
            />,
        );

        await user.click(screen.getByRole('button', { name: 'Aging soon (2)' }));
        expect(onChange).toHaveBeenCalledWith({
            ageBucket: undefined,
            aging: undefined,
            minAge: 77,
            maxAge: 90,
            page: 1,
        });
    });

    it('reveals the custom day range only when asked for', async () => {
        const user = userEvent.setup();
        renderWithProviders(
            <VehicleFilters
                params={{ status: 'in_stock', sort: '-age', page: 1, pageSize: 25 }}
                onChange={vi.fn()}
                onReset={vi.fn()}
            />,
        );

        expect(screen.queryByLabelText(/minimum age/i)).not.toBeInTheDocument();
        await user.click(screen.getByRole('button', { name: 'Custom range' }));
        expect(screen.getByLabelText(/minimum age/i)).toBeInTheDocument();
    });
});
