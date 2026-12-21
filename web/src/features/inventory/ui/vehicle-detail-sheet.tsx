import { useState } from 'react';
import { Plus } from 'lucide-react';
import { useCreateActionMutation, useVehicleActionsQuery } from '@/features/actions/api/action.queries';
import { MAX_ACTION_NOTE_LENGTH, type ActionType } from '@/features/actions/model/action.schemas';
import { ActionAuditTimeline } from '@/features/actions/ui/action-audit-timeline';
import { CreateActionDialog } from '@/features/actions/ui/create-action-dialog';
import { OpenActionCard } from '@/features/actions/ui/open-action-card';
import { RecommendationCard } from '@/features/actions/ui/recommendation-card';
import { useVehicleDetailQuery } from '@/features/inventory/api/inventory.queries';
import { ModelYearBadge } from '@/features/inventory/ui/model-year-badge';
import { PriorityBadge } from '@/features/inventory/ui/priority-badge';
import { PriorityBreakdown } from '@/features/inventory/ui/priority-breakdown';
import { VehicleMetricTiles } from '@/features/inventory/ui/vehicle-metric-tiles';
import { formatDate, formatDays } from '@/shared/lib/format';
import { Badge } from '@/shared/ui/badge';
import { Button } from '@/shared/ui/button';
import { ErrorBanner } from '@/shared/ui/error-banner';
import { Sheet, SheetContent, SheetDescription, SheetHeader, SheetTitle } from '@/shared/ui/sheet';
import { Skeleton } from '@/shared/ui/skeleton';

interface VehicleDetailSheetProps {
    vehicleId: number | null;
    onClose: () => void;
}

export function VehicleDetailSheet({ vehicleId, onClose }: VehicleDetailSheetProps) {
    const detailQuery = useVehicleDetailQuery(vehicleId);
    const actionsQuery = useVehicleActionsQuery(vehicleId);
    const createMutation = useCreateActionMutation();

    const [dialogOpen, setDialogOpen] = useState(false);
    const [dialogInitialValues, setDialogInitialValues] = useState<{
        type?: ActionType;
        targetPrice?: number | null;
        targetDealershipId?: number | null;
        note?: string;
    }>();

    const detail = detailQuery.data;
    const openActionRecord = actionsQuery.data?.find(
        (action) => action.status === 'proposed' || action.status === 'approved',
    );

    const handleProposeRecommendation = () => {
        if (!detail?.recommendation) return;
        const rec = detail.recommendation;
        createMutation.mutate({
            vehicleId: detail.vehicle.id,
            request: {
                type: rec.type,
                note: rec.rationale.slice(0, MAX_ACTION_NOTE_LENGTH),
                targetPrice: rec.targetPrice,
                targetDealershipId: rec.targetDealershipId,
            },
        });
    };

    const openCustomDialog = (prefillRecommendation: boolean) => {
        if (prefillRecommendation && detail?.recommendation) {
            const rec = detail.recommendation;
            setDialogInitialValues({
                type: rec.type,
                targetPrice: rec.targetPrice,
                targetDealershipId: rec.targetDealershipId,
                note: rec.rationale.slice(0, MAX_ACTION_NOTE_LENGTH),
            });
        } else {
            setDialogInitialValues(undefined);
        }
        setDialogOpen(true);
    };

    return (
        <>
            <Sheet open={vehicleId !== null} onOpenChange={(open) => !open && onClose()}>
                <SheetContent>
                    {detailQuery.isLoading ? (
                        <div className="space-y-5 p-6">
                            <Skeleton className="h-7 w-64" />
                            <Skeleton className="h-4 w-48" />
                            <div className="grid grid-cols-2 gap-3 sm:grid-cols-4">
                                {Array.from({ length: 4 }).map((_, idx) => (
                                    <Skeleton key={idx} className="h-20 w-full rounded-xl" />
                                ))}
                            </div>
                            <Skeleton className="h-36 w-full rounded-xl" />
                            <Skeleton className="h-40 w-full rounded-xl" />
                        </div>
                    ) : detailQuery.error ? (
                        <div className="p-6">
                            <ErrorBanner error={detailQuery.error} onRetry={() => detailQuery.refetch()} />
                        </div>
                    ) : detail ? (
                        <>
                            <SheetHeader className="bg-surface">
                                <div className="flex items-start gap-3.5">
                                    <PriorityBadge score={detail.vehicle.priorityScore} size="lg" />
                                    <div className="min-w-0 flex-1">
                                        <SheetTitle className="truncate">
                                            {detail.vehicle.make} {detail.vehicle.model}{' '}
                                            {detail.vehicle.trim && (
                                                <span className="font-normal text-muted-foreground">
                                                    {detail.vehicle.trim}
                                                </span>
                                            )}
                                        </SheetTitle>
                                        <SheetDescription className="mt-1.5 flex flex-wrap items-center gap-2">
                                            <span className="rounded bg-surface-muted px-1.5 py-0.5 font-mono text-[11px] text-foreground">
                                                {detail.vehicle.vin}
                                            </span>
                                            <ModelYearBadge
                                                year={detail.vehicle.year}
                                                isPriorModelYear={detail.vehicle.isPriorModelYear}
                                            />
                                            {detail.vehicle.status === 'sold' ? (
                                                <Badge variant="healthy">
                                                    Sold {formatDate(detail.vehicle.soldOn)}
                                                </Badge>
                                            ) : detail.vehicle.status === 'wholesaled' ? (
                                                <Badge variant="neutral">
                                                    Wholesaled {formatDate(detail.vehicle.soldOn)}
                                                </Badge>
                                            ) : detail.vehicle.isAging ? (
                                                <Badge variant="critical">
                                                    Aging · {formatDays(detail.vehicle.ageDays)}
                                                </Badge>
                                            ) : (
                                                <Badge variant="info">
                                                    {formatDays(detail.vehicle.ageDays)} in stock
                                                </Badge>
                                            )}
                                        </SheetDescription>
                                    </div>
                                </div>
                            </SheetHeader>

                            <div className="flex-1 space-y-6 overflow-y-auto px-6 py-5">
                                <VehicleMetricTiles detail={detail} />

                                {openActionRecord ? (
                                    <OpenActionCard action={openActionRecord} vehicleId={detail.vehicle.id} />
                                ) : detail.recommendation ? (
                                    <RecommendationCard
                                        recommendation={detail.recommendation}
                                        onPropose={handleProposeRecommendation}
                                        onCustomize={() => openCustomDialog(true)}
                                        isSubmitting={createMutation.isPending}
                                    />
                                ) : detail.vehicle.isAging && detail.vehicle.status === 'in_stock' ? (
                                    <div className="flex items-center justify-between rounded-2xl border border-dashed border-border-strong bg-surface-muted/30 p-4">
                                        <div>
                                            <p className="text-sm font-semibold text-foreground">
                                                No open plan yet
                                            </p>
                                            <p className="mt-0.5 text-xs text-muted-foreground">
                                                This vehicle is aging. Log a price drop, transfer, or promo.
                                            </p>
                                        </div>
                                        <Button
                                            variant="primary"
                                            size="sm"
                                            onClick={() => openCustomDialog(false)}
                                        >
                                            <Plus className="size-3.5" />
                                            Log action
                                        </Button>
                                    </div>
                                ) : null}

                                <PriorityBreakdown
                                    score={detail.vehicle.priorityScore}
                                    reasons={detail.priorityReasons}
                                />

                                <section className="space-y-3">
                                    <div className="flex items-center justify-between">
                                        <div>
                                            <h4 className="text-xs font-semibold tracking-wider text-muted-foreground uppercase">
                                                Action history &amp; audit trail
                                            </h4>
                                            <p className="mt-0.5 text-[11px] text-muted-foreground">
                                                Every proposal, approval, and completion is logged here.
                                            </p>
                                        </div>
                                        {!openActionRecord &&
                                            detail.vehicle.isAging &&
                                            detail.vehicle.status === 'in_stock' && (
                                                <Button
                                                    variant="ghost"
                                                    size="xs"
                                                    onClick={() => openCustomDialog(false)}
                                                >
                                                    <Plus className="size-3.5" />
                                                    Custom action
                                                </Button>
                                            )}
                                    </div>
                                    <ActionAuditTimeline vehicleId={detail.vehicle.id} />
                                </section>
                            </div>
                        </>
                    ) : null}
                </SheetContent>
            </Sheet>

            {detail && (
                <CreateActionDialog
                    open={dialogOpen}
                    onOpenChange={setDialogOpen}
                    vehicle={{
                        id: detail.vehicle.id,
                        dealershipId: detail.vehicle.dealershipId,
                        label: `${detail.vehicle.year} ${detail.vehicle.make} ${detail.vehicle.model}`,
                        costPrice: detail.vehicle.costPrice,
                        listPrice: detail.vehicle.listPrice,
                    }}
                    initialValues={dialogInitialValues}
                />
            )}
        </>
    );
}
