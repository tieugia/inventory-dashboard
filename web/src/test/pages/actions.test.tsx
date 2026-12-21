import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { buildSummary, buildVehicle } from '@/test/fixtures';
import { renderApp } from '@/test/render-app';
import { stubInventoryApi } from '@/test/stub-api';

const unworked = buildVehicle({ id: 1, model: 'Camry', openAction: null });
const proposed = buildVehicle({
    id: 2,
    model: 'Corolla',
    openAction: { id: 10, type: 'promotion', status: 'proposed', version: 1, createdBy: 'minh.tran' },
});
const approved = buildVehicle({
    id: 3,
    model: 'RAV4',
    openAction: { id: 11, type: 'transfer', status: 'approved', version: 2, createdBy: 'minh.tran' },
});

describe('Action Queue page', () => {
    it('groups aging vehicles into the three workflow stages', async () => {
        stubInventoryApi({
            vehicles: [unworked, { ...unworked, id: 4, model: 'Prius' }, proposed, approved],
        });

        renderApp('/actions');

        expect(await screen.findByText('Toyota Camry')).toBeInTheDocument();
        const tabs = screen.getByRole('tablist');
        expect(within(tabs).getByRole('tab', { name: /all aging\s*4/i })).toBeInTheDocument();
        expect(within(tabs).getByRole('tab', { name: /needs action\s*2/i })).toBeInTheDocument();
        expect(within(tabs).getByRole('tab', { name: /proposed\s*1/i })).toBeInTheDocument();
        expect(within(tabs).getByRole('tab', { name: /approved\s*1/i })).toBeInTheDocument();
    });

    it('says what to do for a vehicle that has no action yet, and what is at stake', async () => {
        stubInventoryApi({
            summary: buildSummary(),
            vehicles: [{ ...unworked, recommendedAction: 'Cut the price 4% to $26,500.' }, proposed],
        });

        renderApp('/actions');

        expect(await screen.findByText('Cut the price 4% to $26,500.')).toBeInTheDocument();
        expect(screen.getAllByText('Do this:')).toHaveLength(1);
        // What is at stake looks forward: the daily burn and the margin that is left.
        expect(await screen.findByText('$63/day')).toBeInTheDocument();
        expect(screen.getByText('$21,700')).toBeInTheDocument();
        expect(screen.getByText(/343 days of margin left/)).toBeInTheDocument();
        expect(screen.getByText(/Already paid: \$9,800 of floorplan interest/)).toBeInTheDocument();
        expect(screen.getAllByText('$5.26/day')).toHaveLength(2);
        expect(screen.getAllByText(/545 days of margin left/)).toHaveLength(2);
    });

    it('does not let the person who proposed an action approve it from the list', async () => {
        const ownProposal = buildVehicle({
            id: 5,
            model: 'Yaris',
            openAction: {
                id: 12,
                type: 'promotion',
                status: 'proposed',
                version: 1,
                createdBy: 'lan.nguyen',
            },
        });
        stubInventoryApi({ vehicles: [proposed, ownProposal] });

        renderApp('/actions?tab=proposed');

        await screen.findByText('Toyota Yaris');
        const [someoneElses, mine] = screen.getAllByRole('button', { name: 'Approve' });
        expect(someoneElses).toBeEnabled();
        expect(mine).toBeDisabled();
    });

    it('shows only the vehicles of the stage named in the URL', async () => {
        stubInventoryApi({ vehicles: [unworked, proposed, approved] });

        renderApp('/actions?tab=proposed');

        expect(await screen.findByText('Toyota Corolla')).toBeInTheDocument();
        expect(screen.queryByText('Toyota Camry')).not.toBeInTheDocument();
        expect(screen.queryByText('Toyota RAV4')).not.toBeInTheDocument();
        // A proposed action can be approved or cancelled straight from the queue.
        expect(screen.getByRole('button', { name: /^approve$/i })).toBeInTheDocument();
    });

    it('switches stage when a tab is clicked and keeps it in the URL', async () => {
        stubInventoryApi({ vehicles: [unworked, proposed, approved] });

        const { router } = renderApp('/actions');
        await screen.findByText('Toyota Camry');

        await userEvent.setup().click(screen.getByRole('tab', { name: /approved/i }));

        expect(await screen.findByText('Toyota RAV4')).toBeInTheDocument();
        expect(screen.queryByText('Toyota Camry')).not.toBeInTheDocument();
        expect(router.state.location.search).toEqual({ tab: 'approved' });
    });

    it('celebrates when every aging vehicle already has an action', async () => {
        stubInventoryApi({ vehicles: [proposed] });

        renderApp('/actions?tab=needs_action');

        expect(await screen.findByText('Every aging unit has an open action')).toBeInTheDocument();
    });
});
