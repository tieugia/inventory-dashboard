import { Check } from 'lucide-react';
import { ACTION_TYPE_META } from '@/features/actions/model/action.constants';
import type { ActionDto, ActionStatus } from '@/features/actions/model/action.schemas';
import { ActionStatusBadge } from '@/features/actions/ui/action-status-badge';
import { ActionTransitionControls } from '@/features/actions/ui/action-transition-controls';
import { cn } from '@/shared/lib/cn';
import { useActor } from '@/shared/state/actor-context';

interface OpenActionCardProps {
    action: ActionDto;
    vehicleId: number;
}

function ActionProgressStepper({ status }: { status: ActionStatus }) {
    const steps: { key: ActionStatus; label: string }[] = [
        { key: 'proposed', label: 'Proposed' },
        { key: 'approved', label: 'Approved' },
        { key: 'done', label: 'Done' },
    ];
    const currentIndex = status === 'proposed' ? 0 : status === 'approved' ? 1 : 2;

    return (
        <div className="mt-3 flex items-center gap-1.5" aria-label="Action progress">
            {steps.map((step, index) => {
                const completed = index < currentIndex;
                const current = index === currentIndex;
                return (
                    <div key={step.key} className="flex flex-1 items-center gap-1.5">
                        <div
                            className={cn(
                                'flex items-center gap-1.5 rounded-full px-2.5 py-1 text-[11px] font-medium transition-colors',
                                completed
                                    ? 'bg-healthy-soft text-healthy'
                                    : current
                                      ? 'bg-primary-soft text-primary ring-1 ring-primary/30'
                                      : 'bg-surface-muted text-muted-foreground',
                            )}
                        >
                            {completed ? (
                                <Check className="size-3" aria-hidden="true" />
                            ) : (
                                <span className="font-mono text-[10px]">{index + 1}</span>
                            )}
                            <span>{step.label}</span>
                        </div>
                        {index < steps.length - 1 && (
                            <div
                                className={cn(
                                    'h-0.5 flex-1 rounded-full',
                                    completed ? 'bg-healthy/50' : 'bg-border',
                                )}
                            />
                        )}
                    </div>
                );
            })}
        </div>
    );
}

export function OpenActionCard({ action, vehicleId }: OpenActionCardProps) {
    const { actor } = useActor();
    // Separation of duties: the API refuses an approval by the person who proposed the action.
    const approvalBlocked =
        action.status === 'proposed' && action.createdBy.toLowerCase() === actor.toLowerCase();
    return (
        <div className="rounded-2xl border border-border-strong bg-surface p-4 shadow-card sm:p-5">
            <div className="flex flex-wrap items-center justify-between gap-2">
                <div>
                    <p className="text-[11px] font-semibold tracking-wider text-primary uppercase">
                        Open action
                    </p>
                    <p className="mt-0.5 text-base font-semibold text-foreground">
                        {ACTION_TYPE_META[action.type].label}
                    </p>
                </div>
                <div className="flex items-center gap-2">
                    <span
                        title="Revision number to prevent conflicting edits"
                        className="tabular rounded border border-border bg-surface-muted px-1.5 py-0.5 font-mono text-[10px] font-medium text-muted-foreground"
                    >
                        v{action.version}
                    </span>
                    <ActionStatusBadge status={action.status} />
                </div>
            </div>

            <ActionProgressStepper status={action.status} />

            {action.note && (
                <p className="mt-3 rounded-xl bg-surface-muted/60 px-3 py-2 text-xs leading-relaxed text-muted-foreground">
                    {action.note}
                </p>
            )}

            <div className="mt-4 flex flex-wrap items-center justify-between gap-2 border-t border-border pt-3">
                <span className="text-xs text-muted-foreground">
                    {approvalBlocked
                        ? 'You proposed this, so someone else must approve it. Switch user at the top right.'
                        : action.status === 'proposed'
                          ? 'Next step: approve to proceed or cancel.'
                          : 'Next step: mark done once complete.'}
                </span>
                <ActionTransitionControls
                    actionId={action.id}
                    vehicleId={vehicleId}
                    version={action.version}
                    allowedNextStatuses={action.allowedNextStatuses}
                    approvalBlocked={approvalBlocked}
                />
            </div>
        </div>
    );
}
