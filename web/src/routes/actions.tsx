import { useState } from 'react';
import { createFileRoute } from '@tanstack/react-router';
import { AlertCircle, CheckCircle2, ClipboardCheck, ClipboardList, Clock, Sparkles } from 'lucide-react';
import { ACTION_TYPE_META, ALLOWED_TRANSITIONS } from '@/features/actions/model/action.constants';
import { ActionStatusBadge } from '@/features/actions/ui/action-status-badge';
import { ActionTransitionControls } from '@/features/actions/ui/action-transition-controls';
import { useActiveDealership } from '@/features/dealerships/api/dealership.queries';
import { useActionQueueQuery, useInventorySummaryQuery } from '@/features/inventory/api/inventory.queries';
import type { QueueStage } from '@/features/inventory/model/inventory.schemas';
import { ModelYearBadge } from '@/features/inventory/ui/model-year-badge';
import { VehicleTablePagination } from '@/features/inventory/ui/vehicle-table-pagination';
import { PriorityBadge } from '@/features/inventory/ui/priority-badge';
import { cn } from '@/shared/lib/cn';
import { useActor } from '@/shared/state/actor-context';
import { formatCurrency, formatDays, formatMarginRunway } from '@/shared/lib/format';
import { Badge } from '@/shared/ui/badge';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/empty-state';
import { ErrorBanner } from '@/shared/ui/error-banner';
import { Skeleton } from '@/shared/ui/skeleton';
import { VehicleDetailSheet } from '@/features/inventory/ui/vehicle-detail-sheet';

export const Route = createFileRoute('/actions')({
    validateSearch: (search: Record<string, unknown>): { tab?: QueueTab; page?: number } => {
        const tab = search.tab;
        const page = Number(search.page);
        return {
            ...(tab === 'needs_action' || tab === 'proposed' || tab === 'approved' ? { tab } : {}),
            ...(Number.isInteger(page) && page > 1 ? { page } : {}),
        };
    },
    component: ActionsQueuePage,
});

type QueueTab = QueueStage;

function ActionsQueuePage() {
    const { tab: activeTab = 'all', page = 1 } = Route.useSearch();
    const navigate = Route.useNavigate();
    const [selectedVehicleId, setSelectedVehicleId] = useState<number | null>(null);
    // Separation of duties: the API refuses an approval by the person who proposed the action.
    const { actor } = useActor();

    const { activeDealership, isLoading: dealersLoading } = useActiveDealership();
    const queue = useActionQueueQuery(activeDealership?.id ?? null, activeTab, page);
    const summary = useInventorySummaryQuery(activeDealership?.id ?? null).data;
    const filteredItems = queue.data?.vehicles.items ?? [];
    const counts = queue.data?.counts;

    const selectTab = (nextTab: QueueTab) => {
        void navigate({ search: nextTab === 'all' ? {} : { tab: nextTab }, replace: true });
    };

    const selectPage = (nextPage: number) => {
        void navigate({
            search: (previous) => ({ ...previous, page: nextPage > 1 ? nextPage : undefined }),
            replace: true,
        });
    };

    const stages = [
        {
            key: 'all' as const,
            step: null,
            title: 'All aging',
            hint: 'Every vehicle past the aging threshold',
            count: counts?.all ?? 0,
            icon: ClipboardList,
            activeBorder: 'border-primary/30 bg-primary-soft/60 ring-1 ring-primary/30',
            iconColor: 'bg-primary-soft text-primary',
        },
        {
            key: 'needs_action' as const,
            step: 'Step 1',
            title: 'Needs action',
            hint: 'Pick a car and propose a next step',
            count: counts?.needsAction ?? 0,
            icon: AlertCircle,
            activeBorder: 'border-critical-border bg-critical-soft/45 ring-1 ring-critical/30',
            iconColor: 'bg-critical-soft text-critical',
        },
        {
            key: 'proposed' as const,
            step: 'Step 2',
            title: 'Proposed',
            hint: 'Review proposal, then approve or cancel',
            count: counts?.proposed ?? 0,
            icon: Clock,
            activeBorder: 'border-warning-border bg-warning-soft/50 ring-1 ring-warning/30',
            iconColor: 'bg-warning-soft text-warning',
        },
        {
            key: 'approved' as const,
            step: 'Step 3',
            title: 'Approved',
            hint: 'Complete the work and mark it done',
            count: counts?.approved ?? 0,
            icon: ClipboardCheck,
            activeBorder: 'border-info-border bg-info-soft/50 ring-1 ring-info/30',
            iconColor: 'bg-info-soft text-info',
        },
    ];

    return (
        <div className="space-y-6">
            <div className="flex flex-col gap-2 sm:flex-row sm:items-end sm:justify-between">
                <div>
                    <h1 className="text-[28px] leading-tight font-bold tracking-tight text-foreground">
                        Action Queue
                    </h1>
                    <p className="mt-1 text-sm text-muted-foreground">
                        {activeTab === 'needs_action'
                            ? 'Step 1: Open any aging vehicle below to review our suggestion and propose a plan.'
                            : activeTab === 'proposed'
                              ? 'Step 2: Review each proposed action and approve it so your team can execute.'
                              : activeTab === 'approved'
                                ? 'Step 3: Once the price drop, transfer, or promo is live, mark the action done.'
                                : 'Every aging vehicle moves through three steps: propose an action, approve it, then mark it done.'}
                    </p>
                </div>
                {summary && summary.agingUnits > 0 && (
                    <p className="tabular text-sm text-muted-foreground">
                        Burning{' '}
                        <strong className="text-critical">
                            {formatCurrency(summary.agingDailyCost)}/day
                        </strong>{' '}
                        on aging stock ·{' '}
                        <strong className="text-foreground">{formatCurrency(summary.agingNetMargin)}</strong>{' '}
                        net margin left ({formatMarginRunway(summary.agingDaysUntilMarginGone)})
                        <span className="block text-[11px] sm:text-right">
                            Already paid: {formatCurrency(summary.agingHoldingCostToDate)} of floorplan
                            interest
                        </span>
                    </p>
                )}
            </div>

            {/* One switcher: the three workflow stages, plus "All" */}
            <div
                className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4"
                role="tablist"
                aria-label="Workflow stages"
            >
                {stages.map((stage) => {
                    const Icon = stage.icon;
                    const isActive = activeTab === stage.key;
                    return (
                        <button
                            key={stage.key}
                            type="button"
                            role="tab"
                            aria-selected={isActive}
                            aria-label={`${stage.title} ${stage.count}`}
                            onClick={() => selectTab(stage.key)}
                            className={cn(
                                'flex items-center justify-between gap-3 rounded-2xl border p-4 text-left shadow-card transition-all hover:-translate-y-0.5',
                                isActive
                                    ? stage.activeBorder
                                    : 'border-border bg-surface hover:border-border-strong',
                            )}
                        >
                            <div className="flex min-w-0 items-start gap-3">
                                <span
                                    className={cn(
                                        'mt-0.5 flex size-9 shrink-0 items-center justify-center rounded-xl',
                                        stage.iconColor,
                                    )}
                                >
                                    <Icon className="size-4" aria-hidden="true" />
                                </span>
                                <div className="min-w-0">
                                    {stage.step && (
                                        <span className="font-mono text-[10px] font-semibold tracking-wide text-muted-foreground uppercase">
                                            {stage.step}
                                        </span>
                                    )}
                                    <p className="text-sm font-semibold text-foreground">{stage.title}</p>
                                    <p className="mt-0.5 text-xs text-muted-foreground">{stage.hint}</p>
                                </div>
                            </div>
                            <span className="tabular shrink-0 text-2xl font-[var(--font-display)] font-bold text-foreground">
                                {stage.count}
                            </span>
                        </button>
                    );
                })}
            </div>

            {queue.error ? (
                <ErrorBanner error={queue.error} onRetry={() => queue.refetch()} />
            ) : dealersLoading || queue.isLoading ? (
                <div className="space-y-3">
                    {Array.from({ length: 6 }).map((_, index) => (
                        <Skeleton key={index} className="h-24 w-full rounded-2xl" />
                    ))}
                </div>
            ) : filteredItems.length === 0 ? (
                <EmptyState
                    icon={
                        activeTab === 'needs_action' ? (
                            <CheckCircle2 className="size-5 text-healthy" />
                        ) : (
                            <ClipboardList className="size-5" />
                        )
                    }
                    title={
                        activeTab === 'needs_action'
                            ? 'Every aging unit has an open action'
                            : 'No vehicles in this stage'
                    }
                    description={
                        activeTab === 'needs_action'
                            ? 'Great work — nothing in aging stock is sitting unworked right now.'
                            : 'Switch stages above or inspect another dealership to see more items.'
                    }
                    action={
                        activeTab !== 'all' && (counts?.all ?? 0) > 0 ? (
                            <Button variant="secondary" size="sm" onClick={() => selectTab('all')}>
                                View all aging vehicles
                            </Button>
                        ) : undefined
                    }
                />
            ) : (
                <div className="grid grid-cols-1 gap-3">
                    {filteredItems.map((vehicle) => {
                        const openAction = vehicle.openAction;
                        const nextStatuses = openAction ? ALLOWED_TRANSITIONS[openAction.status] : [];
                        const stageAccent = !openAction
                            ? 'border-l-critical'
                            : openAction.status === 'proposed'
                              ? 'border-l-warning'
                              : 'border-l-info';

                        return (
                            <div
                                key={vehicle.id}
                                onClick={() => setSelectedVehicleId(vehicle.id)}
                                className={cn(
                                    'group flex cursor-pointer flex-col gap-4 rounded-2xl border border-l-4 border-border bg-surface p-4 shadow-card transition-all hover:border-border-strong hover:shadow-elevated sm:flex-row sm:items-center sm:justify-between sm:p-5',
                                    stageAccent,
                                )}
                            >
                                <div className="flex min-w-0 items-start gap-3.5">
                                    <PriorityBadge
                                        score={vehicle.priorityScore}
                                        showTier
                                        className="shrink-0"
                                    />
                                    <div className="min-w-0 space-y-1.5">
                                        <div className="flex flex-wrap items-center gap-2">
                                            <span className="truncate text-[15px] font-semibold text-foreground transition-colors group-hover:text-primary">
                                                {vehicle.make} {vehicle.model}
                                            </span>
                                            {vehicle.trim && (
                                                <span className="text-xs text-muted-foreground">
                                                    {vehicle.trim}
                                                </span>
                                            )}
                                            <ModelYearBadge
                                                year={vehicle.year}
                                                isPriorModelYear={vehicle.isPriorModelYear}
                                            />
                                            <Badge
                                                variant="critical"
                                                className="tabular px-2 py-0 text-[10px]"
                                            >
                                                {formatDays(vehicle.ageDays)} in stock
                                            </Badge>
                                        </div>
                                        <div className="tabular flex flex-wrap items-center gap-x-4 gap-y-1 text-xs text-muted-foreground">
                                            <span className="font-mono text-[11px]">{vehicle.vin}</span>
                                            <span>
                                                Burning{' '}
                                                <strong className="text-foreground">
                                                    {formatCurrency(vehicle.dailyCost, {
                                                        decimals: 2,
                                                    })}
                                                    /day
                                                </strong>
                                            </span>
                                            <span>
                                                Net margin left:{' '}
                                                <strong
                                                    className={
                                                        vehicle.netMargin <= 0
                                                            ? 'text-critical'
                                                            : 'text-foreground'
                                                    }
                                                >
                                                    {formatCurrency(vehicle.netMargin)}
                                                </strong>{' '}
                                                ({formatMarginRunway(vehicle.daysUntilMarginGone)})
                                            </span>
                                            <span>
                                                List price:{' '}
                                                <strong className="text-foreground">
                                                    {formatCurrency(vehicle.listPrice)}
                                                </strong>
                                            </span>
                                            {vehicle.daysAgingWithoutAction !== null && (
                                                <span className="text-critical">
                                                    Aging {vehicle.daysAgingWithoutAction}{' '}
                                                    {vehicle.daysAgingWithoutAction === 1 ? 'day' : 'days'}{' '}
                                                    with no action
                                                </span>
                                            )}
                                        </div>
                                        {!openAction && vehicle.recommendedAction && (
                                            <p className="text-sm text-foreground">
                                                <span className="font-semibold text-primary">Do this:</span>{' '}
                                                {vehicle.recommendedAction}
                                            </p>
                                        )}
                                    </div>
                                </div>

                                <div className="flex shrink-0 flex-wrap items-center gap-2.5 sm:justify-end">
                                    {openAction ? (
                                        <>
                                            <div className="flex items-center gap-2">
                                                <Badge variant="outline" className="text-[11px]">
                                                    {ACTION_TYPE_META[openAction.type].label}
                                                </Badge>
                                                <ActionStatusBadge status={openAction.status} />
                                            </div>
                                            <ActionTransitionControls
                                                actionId={openAction.id}
                                                vehicleId={vehicle.id}
                                                version={openAction.version}
                                                allowedNextStatuses={nextStatuses}
                                                approvalBlocked={
                                                    openAction.status === 'proposed' &&
                                                    openAction.createdBy.toLowerCase() === actor.toLowerCase()
                                                }
                                                compact
                                            />
                                        </>
                                    ) : (
                                        <Button
                                            variant="primary"
                                            size="sm"
                                            onClick={(event) => {
                                                event.stopPropagation();
                                                setSelectedVehicleId(vehicle.id);
                                            }}
                                        >
                                            <Sparkles className="size-3.5" aria-hidden="true" />
                                            Review &amp; propose
                                        </Button>
                                    )}
                                </div>
                            </div>
                        );
                    })}
                </div>
            )}

            {queue.data && queue.data.vehicles.totalPages > 1 && (
                <div className="overflow-hidden rounded-2xl border border-border bg-surface">
                    <VehicleTablePagination
                        page={queue.data.vehicles.page}
                        pageSize={queue.data.vehicles.pageSize}
                        totalItems={queue.data.vehicles.totalItems}
                        totalPages={queue.data.vehicles.totalPages}
                        onPageChange={selectPage}
                    />
                </div>
            )}

            <VehicleDetailSheet vehicleId={selectedVehicleId} onClose={() => setSelectedVehicleId(null)} />
        </div>
    );
}
