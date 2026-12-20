import { Link } from '@tanstack/react-router';
import { ArrowUpRight, CalendarClock, CarFront, Coins, Wallet } from 'lucide-react';
import type { InventorySummaryDto } from '@/features/inventory/model/inventory.schemas';
import { formatCompactCurrency, formatCurrency, formatNumber, formatPercent } from '@/shared/lib/format';
import { HelpTip } from '@/shared/ui/help-tip';
import { Skeleton } from '@/shared/ui/skeleton';

export function KpiStrip({ summary, isLoading }: { summary?: InventorySummaryDto; isLoading: boolean }) {
    if (!summary) {
        if (!isLoading) return null;
        return (
            <div className="grid grid-cols-2 gap-3 md:grid-cols-4 lg:gap-5">
                {Array.from({ length: 4 }).map((_, i) => (
                    <Skeleton key={i} className="h-32 w-full rounded-2xl" />
                ))}
            </div>
        );
    }

    const agingPercent = Math.min(100, Math.round(summary.agingShare * 100));

    return (
        <dl className="grid grid-cols-2 gap-3 md:grid-cols-4 lg:gap-5">
            {/* In stock */}
            <Link
                to="/inventory"
                search={{ status: 'in_stock', sort: '-age', page: 1, pageSize: 25 }}
                className="group relative flex flex-col justify-between rounded-2xl border border-border bg-surface p-4 shadow-card transition-all hover:-translate-y-0.5 hover:border-border-strong hover:shadow-elevated sm:p-5"
            >
                <dt className="flex items-center justify-between gap-2 text-[13px] font-medium text-muted-foreground sm:text-sm">
                    <span className="flex items-center gap-1.5">
                        In stock
                        <HelpTip
                            label="About in stock"
                            text="Total vehicles currently unsold and available on this dealership's lot."
                        />
                    </span>
                    <span className="flex size-9 shrink-0 items-center justify-center rounded-xl bg-primary-soft text-primary transition-transform group-hover:scale-105">
                        <CarFront className="size-4 sm:size-5" aria-hidden />
                    </span>
                </dt>
                <div className="mt-2">
                    <dd className="text-2xl font-bold tracking-tight text-foreground tabular-nums sm:text-3xl">
                        {formatNumber(summary.unitsInStock)}
                    </dd>
                    <dd className="mt-1 flex items-center justify-between text-xs text-muted-foreground">
                        <span>Browse all vehicles</span>
                        <ArrowUpRight className="size-3.5 text-muted-foreground/70 transition-transform group-hover:translate-x-0.5 group-hover:-translate-y-0.5 group-hover:text-primary" />
                    </dd>
                </div>
            </Link>

            {/* Aging stock */}
            <Link
                to="/inventory"
                search={{ status: 'in_stock', aging: true, sort: '-priority', page: 1, pageSize: 25 }}
                className="group relative flex flex-col justify-between rounded-2xl border border-border bg-surface p-4 shadow-card transition-all hover:-translate-y-0.5 hover:border-warning-border hover:shadow-elevated sm:p-5"
            >
                <dt className="flex items-center justify-between gap-2 text-[13px] font-medium text-muted-foreground sm:text-sm">
                    <span className="flex items-center gap-1.5">
                        Aging stock
                        <HelpTip
                            label="About aging stock"
                            text={`Vehicles held for more than ${summary.agingThresholdDays} days. These need a pricing, promo, or transfer plan.`}
                        />
                    </span>
                    <span className="flex size-9 shrink-0 items-center justify-center rounded-xl bg-warning-soft text-warning transition-transform group-hover:scale-105">
                        <CalendarClock className="size-4 sm:size-5" aria-hidden />
                    </span>
                </dt>
                <div className="mt-2">
                    <dd className="flex items-baseline gap-2">
                        <span className="text-2xl font-bold tracking-tight text-foreground tabular-nums sm:text-3xl">
                            {formatNumber(summary.agingUnits)}
                        </span>
                        <span className="rounded-full bg-warning-soft px-2 py-0.5 text-[11px] font-semibold text-warning tabular-nums">
                            {formatPercent(summary.agingShare)}
                        </span>
                    </dd>
                    <dd className="mt-2 space-y-1.5">
                        <div className="h-1.5 w-full overflow-hidden rounded-full bg-surface-muted">
                            <div
                                className="h-full rounded-full bg-amber-500 transition-all duration-500"
                                style={{ width: `${agingPercent}%` }}
                            />
                        </div>
                        <div className="flex items-center justify-between text-xs text-muted-foreground">
                            <span>Over {summary.agingThresholdDays} days</span>
                            <ArrowUpRight className="size-3.5 text-muted-foreground/70 transition-transform group-hover:translate-x-0.5 group-hover:-translate-y-0.5 group-hover:text-warning" />
                        </div>
                    </dd>
                </div>
            </Link>

            {/* Stock value */}
            <div className="relative flex flex-col justify-between rounded-2xl border border-border bg-surface p-4 shadow-card sm:p-5">
                <dt className="flex items-center justify-between gap-2 text-[13px] font-medium text-muted-foreground sm:text-sm">
                    <span className="flex items-center gap-1.5">
                        Stock value
                        <HelpTip
                            label="About stock value"
                            text="Total purchase cost invested across all vehicles currently in stock."
                        />
                    </span>
                    <span className="flex size-9 shrink-0 items-center justify-center rounded-xl bg-info-soft text-info">
                        <Wallet className="size-4 sm:size-5" aria-hidden />
                    </span>
                </dt>
                <div className="mt-2">
                    <dd className="text-2xl font-bold tracking-tight text-foreground tabular-nums sm:text-3xl">
                        {formatCompactCurrency(summary.stockValueAtCost)}
                    </dd>
                    <dd className="mt-1 text-xs text-muted-foreground">
                        {formatCurrency(summary.holdingCostToDate)} holding cost to date
                    </dd>
                </div>
            </div>

            {/* Daily holding cost */}
            <div className="relative flex flex-col justify-between rounded-2xl border border-border bg-surface p-4 shadow-card sm:p-5">
                <dt className="flex items-center justify-between gap-2 text-[13px] font-medium text-muted-foreground sm:text-sm">
                    <span className="flex items-center gap-1.5">
                        Daily holding cost
                        <HelpTip
                            label="About daily holding cost"
                            text="Estimated floorplan financing interest charged every day across your current inventory."
                        />
                    </span>
                    <span className="flex size-9 shrink-0 items-center justify-center rounded-xl bg-critical-soft text-critical">
                        <Coins className="size-4 sm:size-5" aria-hidden />
                    </span>
                </dt>
                <div className="mt-2">
                    <dd className="text-2xl font-bold tracking-tight text-foreground tabular-nums sm:text-3xl">
                        {formatCurrency(summary.dailyHoldingCost)}
                        <span className="text-sm font-medium text-muted-foreground">/day</span>
                    </dd>
                    <dd className="mt-1 text-xs text-muted-foreground">
                        <strong className="font-semibold text-critical">
                            {formatCurrency(summary.agingDailyHoldingCost)}/day
                        </strong>{' '}
                        on aging units
                    </dd>
                </div>
            </div>
        </dl>
    );
}
