import { Link } from '@tanstack/react-router';
import { ArrowUpRight, CalendarClock, CarFront, Coins, Wallet } from 'lucide-react';
import type { InventorySummaryDto } from '@/features/inventory/model/inventory.schemas';
import { formatCompactCurrency, formatCurrency, formatMarginRunway, formatNumber } from '@/shared/lib/format';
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
                            text="Vehicles currently unsold on this dealership's lot (one per VIN), and how many different models they are. Click to browse them."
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
                        <span>
                            {summary.unitsInStock === 1 ? 'vehicle' : 'vehicles'} ·{' '}
                            {summary.stockByModel.length}{' '}
                            {summary.stockByModel.length === 1 ? 'model' : 'models'}
                        </span>
                        <ArrowUpRight className="size-3.5 text-muted-foreground/70 transition-transform group-hover:translate-x-0.5 group-hover:-translate-y-0.5 group-hover:text-primary" />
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
                    <dd className="mt-1 text-xs text-muted-foreground">At cost (book value)</dd>
                </div>
            </div>

            {/* Daily holding cost */}
            <div className="relative flex flex-col justify-between rounded-2xl border border-border bg-surface p-4 shadow-card sm:p-5">
                <dt className="flex items-center justify-between gap-2 text-[13px] font-medium text-muted-foreground sm:text-sm">
                    <span className="flex items-center gap-1.5">
                        Daily holding cost
                        <HelpTip
                            label="About daily holding cost"
                            text="What one more day costs across the stock: floorplan interest, which is paid, plus price erosion, which is an estimate read from the system's price ladder (1% of list price every 15 days). Insurance, lot cost and manufacturer floorplan assistance are not counted."
                        />
                    </span>
                    <span className="flex size-9 shrink-0 items-center justify-center rounded-xl bg-critical-soft text-critical">
                        <Coins className="size-4 sm:size-5" aria-hidden />
                    </span>
                </dt>
                <div className="mt-2">
                    <dd className="text-2xl font-bold tracking-tight text-foreground tabular-nums sm:text-3xl">
                        {formatCurrency(summary.dailyCost)}
                        <span className="text-sm font-medium text-muted-foreground">/day</span>
                    </dd>
                    <dd className="mt-1 text-xs text-muted-foreground">
                        {summary.agingUnits > 0 ? (
                            <>
                                <strong className="tabular font-semibold text-critical">
                                    {formatCurrency(summary.agingDailyCost)}/day
                                </strong>{' '}
                                of it on aging stock
                            </>
                        ) : (
                            'No aging stock'
                        )}
                    </dd>
                    <dd className="tabular mt-0.5 text-[11px] text-muted-foreground">
                        = {formatCurrency(summary.dailyInterest)} interest +{' '}
                        {formatCurrency(summary.dailyCost - summary.dailyInterest)} price erosion
                    </dd>
                </div>
            </div>

            {/* Aging margin runway: looks forward; the cost already paid is the footnote */}
            <div className="relative flex flex-col justify-between rounded-2xl border border-border bg-surface p-4 shadow-card sm:p-5">
                <dt className="flex items-center justify-between gap-2 text-[13px] font-medium text-muted-foreground sm:text-sm">
                    <span className="flex items-center gap-1.5">
                        Aging margin left
                        <HelpTip
                            label="About aging margin left"
                            text="Gross margin of the aging vehicles minus the floorplan interest already paid on them, and how many days the daily holding cost (interest plus price erosion) takes to use up the rest. An estimate at list price: the real sale price may be lower."
                        />
                    </span>
                    <span className="flex size-9 shrink-0 items-center justify-center rounded-xl bg-warning-soft text-warning">
                        <CalendarClock className="size-4 sm:size-5" aria-hidden />
                    </span>
                </dt>
                <div className="mt-2">
                    <dd className="text-2xl font-bold tracking-tight text-foreground tabular-nums sm:text-3xl">
                        {summary.agingUnits > 0 ? formatCurrency(summary.agingNetMargin) : '—'}
                    </dd>
                    <dd className="mt-1 text-xs text-muted-foreground">
                        {summary.agingUnits > 0 ? (
                            <>
                                <strong className="font-semibold text-foreground">
                                    {formatMarginRunway(summary.agingDaysUntilMarginGone)}
                                </strong>{' '}
                                at today&apos;s daily cost
                            </>
                        ) : (
                            'No aging stock'
                        )}
                    </dd>
                    <dd className="mt-0.5 text-[11px] text-muted-foreground">
                        Interest paid to date, all stock: {formatCurrency(summary.holdingCostToDate)}
                    </dd>
                </div>
            </div>
        </dl>
    );
}
