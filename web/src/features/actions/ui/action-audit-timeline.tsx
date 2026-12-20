import { ArrowRight, ChevronDown, ChevronUp, History } from 'lucide-react';
import { useState } from 'react';
import { useActionEventsQuery, useVehicleActionsQuery } from '@/features/actions/api/action.queries';
import { ACTION_STATUS_META, ACTION_TYPE_META } from '@/features/actions/model/action.constants';
import type { ActionDto } from '@/features/actions/model/action.schemas';
import { ActionStatusBadge } from '@/features/actions/ui/action-status-badge';
import { ActionTransitionControls } from '@/features/actions/ui/action-transition-controls';
import { cn } from '@/shared/lib/cn';
import { formatCurrency, formatDateTime, formatRelativeTime, getInitials } from '@/shared/lib/format';
import { ErrorBanner } from '@/shared/ui/error-banner';
import { Skeleton } from '@/shared/ui/skeleton';

function ActionEventsList({ actionId }: { actionId: number }) {
    const { data: events, isLoading, error, refetch } = useActionEventsQuery(actionId, true);

    if (isLoading) {
        return (
            <div className="space-y-2 pt-2 pl-4">
                <Skeleton className="h-9 w-full" />
                <Skeleton className="h-9 w-full" />
            </div>
        );
    }

    if (error) {
        return <ErrorBanner error={error} onRetry={() => refetch()} className="mt-2 p-3" />;
    }

    if (!events || events.length === 0) {
        return <p className="pt-2 pl-4 text-xs text-muted-foreground">No audit events recorded.</p>;
    }

    return (
        <ol className="relative mt-3 ml-3 space-y-3 border-l border-border pl-5">
            {events.map((event) => {
                const toMeta = ACTION_STATUS_META[event.toStatus];
                const fromMeta = event.fromStatus ? ACTION_STATUS_META[event.fromStatus] : null;
                return (
                    <li key={event.id} className="relative">
                        <span
                            className={cn(
                                'absolute top-1.5 -left-[25px] size-2.5 rounded-full ring-4 ring-surface',
                                toMeta.dotClass,
                            )}
                            aria-hidden="true"
                        />
                        <div className="flex flex-wrap items-center justify-between gap-2 text-xs">
                            <div className="flex flex-wrap items-center gap-1.5">
                                <span className="inline-flex size-5 items-center justify-center rounded-full bg-primary-soft text-[9px] font-semibold text-primary">
                                    {getInitials(event.actor)}
                                </span>
                                <span className="font-medium text-foreground">{event.actor}</span>
                                {fromMeta ? (
                                    <span className="inline-flex items-center gap-1 text-muted-foreground">
                                        {fromMeta.label}
                                        <ArrowRight className="size-3" aria-hidden="true" />
                                        <strong className="text-foreground">{toMeta.label}</strong>
                                    </span>
                                ) : (
                                    <span className="text-muted-foreground">
                                        created as <strong className="text-foreground">{toMeta.label}</strong>
                                    </span>
                                )}
                            </div>
                            <time
                                dateTime={event.at}
                                title={formatDateTime(event.at)}
                                className="text-[11px] text-muted-foreground"
                            >
                                {formatRelativeTime(event.at)}
                            </time>
                        </div>
                        {event.note && (
                            <p className="mt-1 rounded-lg bg-surface-muted/70 px-2.5 py-1.5 text-xs text-muted-foreground">
                                {event.note}
                            </p>
                        )}
                    </li>
                );
            })}
        </ol>
    );
}

function ActionHistoryItem({ action, defaultExpanded }: { action: ActionDto; defaultExpanded: boolean }) {
    const [expanded, setExpanded] = useState(defaultExpanded);
    const typeMeta = ACTION_TYPE_META[action.type];
    const Icon = typeMeta.icon;

    return (
        <div className="rounded-xl border border-border bg-surface p-3.5 transition-colors hover:border-border-strong">
            <div className="flex flex-wrap items-start justify-between gap-2">
                <div className="flex items-start gap-2.5">
                    <div className="mt-0.5 flex size-7 shrink-0 items-center justify-center rounded-lg bg-surface-muted text-muted-foreground">
                        <Icon className="size-3.5" aria-hidden="true" />
                    </div>
                    <div>
                        <div className="flex flex-wrap items-center gap-2">
                            <span className="text-sm font-semibold text-foreground">{typeMeta.label}</span>
                            <ActionStatusBadge status={action.status} />
                            <span className="tabular font-mono text-[10px] text-muted-foreground">
                                v{action.version}
                            </span>
                        </div>
                        <p className="mt-0.5 text-[11px] text-muted-foreground">
                            By {action.createdBy} · {formatRelativeTime(action.createdAt)}
                            {action.targetPrice !== null && (
                                <>
                                    {' · '}Target{' '}
                                    <strong className="tabular font-mono text-foreground">
                                        {formatCurrency(action.targetPrice)}
                                    </strong>
                                </>
                            )}
                        </p>
                    </div>
                </div>

                <button
                    type="button"
                    onClick={() => setExpanded((prev) => !prev)}
                    className="inline-flex items-center gap-1 rounded-md px-2 py-1 text-[11px] font-medium text-muted-foreground transition-colors hover:bg-surface-muted hover:text-foreground"
                >
                    Audit trail
                    {expanded ? <ChevronUp className="size-3.5" /> : <ChevronDown className="size-3.5" />}
                </button>
            </div>

            {action.note && (
                <p className="mt-2.5 text-xs leading-relaxed text-muted-foreground">{action.note}</p>
            )}

            {action.allowedNextStatuses.length > 0 && (
                <div className="mt-3 border-t border-border pt-3">
                    <ActionTransitionControls
                        actionId={action.id}
                        vehicleId={action.vehicleId}
                        version={action.version}
                        allowedNextStatuses={action.allowedNextStatuses}
                        showVersion
                        compact
                    />
                </div>
            )}

            {expanded && <ActionEventsList actionId={action.id} />}
        </div>
    );
}

export function ActionAuditTimeline({ vehicleId }: { vehicleId: number }) {
    const { data: actions, isLoading, error, refetch } = useVehicleActionsQuery(vehicleId);

    if (isLoading) {
        return (
            <div className="space-y-3">
                <Skeleton className="h-24 w-full rounded-xl" />
                <Skeleton className="h-16 w-full rounded-xl" />
            </div>
        );
    }

    if (error) {
        return <ErrorBanner error={error} onRetry={() => refetch()} />;
    }

    if (!actions || actions.length === 0) {
        return (
            <div className="flex flex-col items-center justify-center rounded-xl border border-dashed border-border-strong px-4 py-8 text-center">
                <History className="mb-2 size-6 text-muted-foreground/70" aria-hidden="true" />
                <p className="text-xs font-medium text-foreground">No actions logged yet</p>
                <p className="mt-0.5 text-[11px] text-muted-foreground">
                    Actions proposed for this vehicle will appear here with a full audit log.
                </p>
            </div>
        );
    }

    return (
        <div className="space-y-3">
            {actions.map((action, index) => (
                <ActionHistoryItem key={action.id} action={action} defaultExpanded={index === 0} />
            ))}
        </div>
    );
}
