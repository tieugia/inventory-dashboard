import { createFileRoute, useNavigate } from '@tanstack/react-router';
import { Building2, Calendar, Clock, Percent, RefreshCw } from 'lucide-react';
import { useActiveDealership } from '@/features/dealerships/api/dealership.queries';
import { useInventorySummaryQuery } from '@/features/inventory/api/inventory.queries';
import type { AgeBucket } from '@/features/inventory/model/inventory.schemas';
import { AgeDistributionChart } from '@/features/inventory/ui/age-distribution-chart';
import { AgingByModel } from '@/features/inventory/ui/aging-by-model';
import { AgingPlanCoverage } from '@/features/inventory/ui/aging-plan-coverage';
import { ApproachingAgingNotice } from '@/features/inventory/ui/approaching-aging-notice';
import { KpiStrip } from '@/features/inventory/ui/kpi-strip';
import { formatDate, formatPercent } from '@/shared/lib/format';
import { Button } from '@/shared/ui/button';
import { ErrorBanner } from '@/shared/ui/error-banner';
import { QuestionHeading } from '@/shared/ui/question-heading';

export const Route = createFileRoute('/')({
    component: OverviewPage,
});

function OverviewPage() {
    const navigate = useNavigate();
    const {
        activeDealership,
        isLoading: dealersLoading,
        error: dealersError,
        refetch: refetchDealers,
    } = useActiveDealership();

    const dealershipId = activeDealership?.id ?? null;
    const summaryQuery = useInventorySummaryQuery(dealershipId);
    const handleSelectBucket = (bucket: AgeBucket) => {
        void navigate({
            to: '/inventory',
            search: { ageBucket: bucket, status: 'in_stock', sort: '-age', page: 1, pageSize: 25 },
        });
    };

    const handleRefresh = () => {
        void summaryQuery.refetch();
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

    const isRefreshing = summaryQuery.isFetching;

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
                </div>
            </div>

            {summaryQuery.error && (
                <ErrorBanner error={summaryQuery.error} onRetry={() => summaryQuery.refetch()} />
            )}

            <section className="space-y-3.5">
                <QuestionHeading step={1}>How much stock do we hold, and what does it cost?</QuestionHeading>
                <KpiStrip summary={summaryQuery.data} isLoading={dealersLoading || summaryQuery.isLoading} />
            </section>

            <div className="grid gap-6 lg:grid-cols-2">
                <section className="flex flex-col gap-3.5">
                    <QuestionHeading step={2}>How old is the stock?</QuestionHeading>
                    <AgeDistributionChart
                        buckets={summaryQuery.data?.buckets}
                        isLoading={dealersLoading || summaryQuery.isLoading}
                        onSelectBucket={handleSelectBucket}
                    />
                    {summaryQuery.data && <ApproachingAgingNotice summary={summaryQuery.data} />}
                </section>

                {summaryQuery.data && summaryQuery.data.agingUnits > 0 && (
                    <section className="flex flex-col gap-3.5">
                        <QuestionHeading step={3}>Is the aging stock being acted on?</QuestionHeading>
                        <AgingPlanCoverage summary={summaryQuery.data} />
                    </section>
                )}
            </div>

            {summaryQuery.data && summaryQuery.data.agingUnits > 0 && (
                <section className="space-y-3.5">
                    <QuestionHeading step={4}>Which models hold the aging stock?</QuestionHeading>
                    <AgingByModel summary={summaryQuery.data} />
                </section>
            )}
        </div>
    );
}
