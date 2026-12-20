import { useState } from 'react';
import { createFileRoute, Link, useNavigate } from '@tanstack/react-router';
import { ArrowRight, Building2, Calendar, Clock, Percent, RefreshCw } from 'lucide-react';
import { useActiveDealership } from '@/features/dealerships/api/dealership.queries';
import { useInventorySummaryQuery, useVehiclesQuery } from '@/features/inventory/api/inventory.queries';
import type { AgeBucket, VehicleSummaryDto } from '@/features/inventory/model/inventory.schemas';
import { AgeDistributionChart } from '@/features/inventory/ui/age-distribution-chart';
import { AgingPlanCoverage } from '@/features/inventory/ui/aging-plan-coverage';
import { KpiStrip } from '@/features/inventory/ui/kpi-strip';
import { ReviewCard } from '@/features/inventory/ui/review-card';
import { VehicleDetailSheet } from '@/features/inventory/ui/vehicle-detail-sheet';
import { VehicleTable } from '@/features/inventory/ui/vehicle-table';
import { formatCurrency, formatDate, formatPercent } from '@/shared/lib/format';
import { Button } from '@/shared/ui/button';
import { ErrorBanner } from '@/shared/ui/error-banner';
import { QuestionHeading } from '@/shared/ui/question-heading';

export const Route = createFileRoute('/')({
    component: OverviewPage,
});

function OverviewPage() {
    const navigate = useNavigate();
    const [selectedVehicleId, setSelectedVehicleId] = useState<number | null>(null);
    const {
        activeDealership,
        isLoading: dealersLoading,
        error: dealersError,
        refetch: refetchDealers,
    } = useActiveDealership();

    const dealershipId = activeDealership?.id ?? null;
    const summaryQuery = useInventorySummaryQuery(dealershipId);
    const agingVehiclesQuery = useVehiclesQuery(dealershipId, {
        status: 'in_stock',
        aging: true,
        sort: '-priority',
        page: 1,
        pageSize: 10,
    });

    const handleSelectBucket = (bucket: AgeBucket) => {
        void navigate({
            to: '/inventory',
            search: { ageBucket: bucket, status: 'in_stock', sort: '-age', page: 1, pageSize: 25 },
        });
    };

    const handleRefresh = () => {
        void summaryQuery.refetch();
        void agingVehiclesQuery.refetch();
    };

    if (dealersError) {
        return (
            <ErrorBanner
                title="Could not load dealerships"
                error={dealersError}
                onRetry={() => refetchDealers()}
            />
        );
    }

    const isRefreshing = summaryQuery.isFetching || agingVehiclesQuery.isFetching;

    return (
        <div className="space-y-6">
            <div className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
                <div>
                    <h1 className="text-[28px] leading-tight font-bold tracking-tight text-foreground sm:text-[32px]">
                        Inventory overview
                    </h1>
                    {activeDealership && (
                        <div className="mt-2 flex flex-wrap items-center gap-2 text-xs text-muted-foreground">
                            <span className="inline-flex items-center gap-1.5 rounded-full border border-border bg-surface px-2.5 py-1 font-medium text-foreground shadow-2xs">
                                <Building2 className="size-3.5 text-primary" aria-hidden />
                                {activeDealership.name}
                            </span>
                            <span className="inline-flex items-center gap-1 rounded-full bg-surface-muted px-2.5 py-1">
                                <Calendar className="size-3" aria-hidden />
                                {formatDate(activeDealership.localDate)}
                            </span>
                            <span className="inline-flex items-center gap-1 rounded-full bg-surface-muted px-2.5 py-1">
                                <Clock className="size-3" aria-hidden />
                                Aging after {activeDealership.agingThresholdDays}d
                            </span>
                            <span className="inline-flex items-center gap-1 rounded-full bg-surface-muted px-2.5 py-1">
                                <Percent className="size-3" aria-hidden />
                                {formatPercent(activeDealership.floorplanRate, 1)} APR
                            </span>
                        </div>
                    )}
                </div>

                <div className="flex items-center gap-2">
                    <Button
                        variant="secondary"
                        size="md"
                        onClick={handleRefresh}
                        disabled={isRefreshing || dealershipId === null}
                    >
                        <RefreshCw className={isRefreshing ? 'size-3.5 animate-spin' : 'size-3.5'} />
                        Refresh
                    </Button>
                    <Button asChild variant="primary" size="md">
                        <Link
                            to="/inventory"
                            search={{ status: 'in_stock', sort: '-age', page: 1, pageSize: 25 }}
                        >
                            Browse inventory
                            <ArrowRight className="size-3.5" />
                        </Link>
                    </Button>
                </div>
            </div>

            {summaryQuery.error && (
                <ErrorBanner error={summaryQuery.error} onRetry={() => summaryQuery.refetch()} />
            )}

            <section className="space-y-3.5">
                <QuestionHeading step={1}>How much stock do we hold, and what does it cost?</QuestionHeading>
                <KpiStrip summary={summaryQuery.data} isLoading={dealersLoading || summaryQuery.isLoading} />
            </section>

            <section className="space-y-3.5">
                <QuestionHeading step={2}>How old is the stock, and how much needs a plan?</QuestionHeading>
                <div className="grid gap-5 lg:grid-cols-2">
                    {summaryQuery.data && <ReviewCard summary={summaryQuery.data} />}
                    <AgeDistributionChart
                        buckets={summaryQuery.data?.buckets}
                        isLoading={dealersLoading || summaryQuery.isLoading}
                        onSelectBucket={handleSelectBucket}
                    />
                </div>
            </section>

            {summaryQuery.data && summaryQuery.data.agingUnits > 0 && (
                <section className="space-y-3.5">
                    <QuestionHeading step={3}>Is the aging cost covered by a plan?</QuestionHeading>
                    <AgingPlanCoverage summary={summaryQuery.data} />
                </section>
            )}

            <section className="space-y-3.5">
                <div className="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
                    <div>
                        <QuestionHeading step={4}>Which vehicles should we act on first?</QuestionHeading>
                        <p className="mt-0.5 text-sm text-muted-foreground">
                            Sorted by urgency. Click any vehicle row to see why it is flagged and propose an
                            action.
                        </p>
                        {summaryQuery.data && summaryQuery.data.agingUnits > 0 && (
                            <p className="tabular mt-1 text-sm font-medium text-foreground">
                                {summaryQuery.data.agingUnits} aging vehicles ·{' '}
                                {formatCurrency(summaryQuery.data.agingHoldingCostToDate)} holding cost to
                                date · {formatCurrency(summaryQuery.data.agingGrossMargin)} gross margin at
                                stake
                            </p>
                        )}
                    </div>
                    <div className="flex flex-wrap items-center gap-3">
                        <div className="flex items-center gap-2 rounded-full border border-border bg-surface px-3 py-1 text-[11px] text-muted-foreground">
                            <span className="font-medium text-foreground">Priority:</span>
                            <span className="inline-flex items-center gap-1">
                                <span className="size-2 rounded-full bg-critical" aria-hidden />
                                70+ Urgent
                            </span>
                            <span className="inline-flex items-center gap-1">
                                <span className="size-2 rounded-full bg-warning" aria-hidden />
                                40–69 Watch
                            </span>
                            <span className="inline-flex items-center gap-1">
                                <span className="size-2 rounded-full bg-healthy" aria-hidden />
                                &lt;40 Low
                            </span>
                        </div>
                        <Button asChild variant="ghost" size="sm">
                            <Link
                                to="/inventory"
                                search={{
                                    aging: true,
                                    status: 'in_stock',
                                    sort: '-priority',
                                    page: 1,
                                    pageSize: 25,
                                }}
                            >
                                View all aging
                                <ArrowRight className="size-3.5" />
                            </Link>
                        </Button>
                    </div>
                </div>

                {agingVehiclesQuery.error ? (
                    <ErrorBanner
                        error={agingVehiclesQuery.error}
                        onRetry={() => agingVehiclesQuery.refetch()}
                    />
                ) : (
                    <VehicleTable
                        data={agingVehiclesQuery.data}
                        isLoading={dealersLoading || agingVehiclesQuery.isLoading}
                        isFetching={agingVehiclesQuery.isFetching}
                        showPagination={false}
                        emptyTitle="No aging stock at this dealership"
                        emptyDescription="Every in-stock unit is within the dealership’s aging threshold."
                        onSelectVehicle={(vehicle: VehicleSummaryDto) => setSelectedVehicleId(vehicle.id)}
                    />
                )}
            </section>

            <VehicleDetailSheet vehicleId={selectedVehicleId} onClose={() => setSelectedVehicleId(null)} />
        </div>
    );
}
