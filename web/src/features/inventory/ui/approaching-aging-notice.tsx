import { Link } from '@tanstack/react-router';
import { ArrowRight, Hourglass } from 'lucide-react';
import type { InventorySummaryDto } from '@/features/inventory/model/inventory.schemas';
import { formatCurrency } from '@/shared/lib/format';

/** Vehicles that are not aging yet but will be soon: the ones a manager can still act on in time. */
export function ApproachingAgingNotice({ summary }: { summary: InventorySummaryDto }) {
    const { units, windowDays, minAgeDays, maxAgeDays, dailyHoldingCost } = summary.approachingAging;

    if (units === 0) {
        return (
            <p className="rounded-2xl border border-border bg-surface px-5 py-3.5 text-sm text-muted-foreground shadow-card">
                No vehicle crosses the {summary.agingThresholdDays}-day line in the next {windowDays} days.
            </p>
        );
    }

    return (
        <Link
            to="/inventory"
            search={{
                status: 'in_stock',
                minAge: minAgeDays,
                maxAge: maxAgeDays,
                sort: '-age',
                page: 1,
                pageSize: 25,
            }}
            aria-label={`Aging soon: show the ${units} vehicles`}
            className="group flex items-center justify-between gap-3 rounded-2xl border border-warning-border bg-warning-soft/50 px-5 py-3.5 shadow-card transition-colors hover:bg-warning-soft"
        >
            <span className="flex items-start gap-3">
                <span className="mt-0.5 flex size-8 shrink-0 items-center justify-center rounded-xl bg-warning-soft text-warning">
                    <Hourglass className="size-4" aria-hidden />
                </span>
                <span className="text-sm text-foreground">
                    <span className="mr-2 text-[11px] font-semibold tracking-wider text-warning uppercase">
                        Aging soon
                    </span>
                    <strong>
                        {units === 1 ? '1 vehicle crosses' : `${units} vehicles cross`} the{' '}
                        {summary.agingThresholdDays}-day line in the next {windowDays} days
                    </strong>
                    , adding {formatCurrency(dailyHoldingCost)}/day to the aging cost unless they sell first.
                </span>
            </span>
            <ArrowRight
                className="size-4 shrink-0 text-warning transition-transform group-hover:translate-x-0.5"
                aria-hidden
            />
        </Link>
    );
}
