import { screen } from '@testing-library/react';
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
