import { useState } from 'react';
import { Check, CheckCircle2, XCircle } from 'lucide-react';
import { useUpdateActionStatusMutation } from '@/features/actions/api/action.queries';
import { isTransitionStatus, TRANSITION_META } from '@/features/actions/model/action.constants';
import {
    MAX_ACTION_NOTE_LENGTH,
    type ActionStatus,
    type TransitionStatus,
} from '@/features/actions/model/action.schemas';
import { cn } from '@/shared/lib/cn';
import { Button } from '@/shared/ui/button';
import { Popover, PopoverContent, PopoverTrigger } from '@/shared/ui/popover';
import { Textarea } from '@/shared/ui/textarea';

interface ActionTransitionControlsProps {
    actionId: number;
    vehicleId?: number;
    version: number;
    allowedNextStatuses: readonly ActionStatus[];
    compact?: boolean;
    showVersion?: boolean;
    withNotePopover?: boolean;
    className?: string;
}

function getTransitionIcon(status: TransitionStatus) {
    switch (status) {
        case 'approved':
            return Check;
        case 'done':
            return CheckCircle2;
        case 'cancelled':
            return XCircle;
    }
}

export function ActionTransitionControls({
    actionId,
    vehicleId,
    version,
    allowedNextStatuses,
    compact = false,
    showVersion = false,
    withNotePopover = true,
    className,
}: ActionTransitionControlsProps) {
    const mutation = useUpdateActionStatusMutation();
    const [openStatus, setOpenStatus] = useState<TransitionStatus | null>(null);
    const [note, setNote] = useState('');
    const [pendingStatus, setPendingStatus] = useState<TransitionStatus | null>(null);

    const transitions = allowedNextStatuses.filter(isTransitionStatus);
    if (transitions.length === 0) return null;

    const submitTransition = (status: TransitionStatus, transitionNote?: string) => {
        setPendingStatus(status);
        mutation.mutate(
            {
                actionId,
                vehicleId,
                version,
                request: {
                    status,
                    note: transitionNote?.trim() || undefined,
                },
            },
            {
                onSettled: () => {
                    setPendingStatus(null);
                    setOpenStatus(null);
                    setNote('');
                },
            },
        );
    };

    return (
        <div className={cn('flex flex-wrap items-center gap-1.5', className)}>
            {showVersion && (
                <span
                    className="tabular mr-1 rounded border border-border bg-surface-muted px-1.5 py-0.5 font-mono text-[10px] font-medium text-muted-foreground"
                    title="Optimistic concurrency version (ETag)"
                >
                    v{version}
                </span>
            )}
            {transitions.map((nextStatus) => {
                const meta = TRANSITION_META[nextStatus];
                const Icon = getTransitionIcon(nextStatus);
                const isLoading = mutation.isPending && pendingStatus === nextStatus;

                if (!withNotePopover) {
                    return (
                        <Button
                            key={nextStatus}
                            variant={meta.buttonVariant}
                            size={compact ? 'xs' : 'sm'}
                            loading={isLoading}
                            disabled={mutation.isPending && !isLoading}
                            onClick={(event) => {
                                event.stopPropagation();
                                submitTransition(nextStatus);
                            }}
                        >
                            {!isLoading && <Icon className="size-3.5" aria-hidden="true" />}
                            {meta.label}
                        </Button>
                    );
                }

                return (
                    <Popover
                        key={nextStatus}
                        open={openStatus === nextStatus}
                        onOpenChange={(isOpen) => {
                            setOpenStatus(isOpen ? nextStatus : null);
                            if (!isOpen) setNote('');
                        }}
                    >
                        <PopoverTrigger asChild>
                            <Button
                                variant={meta.buttonVariant}
                                size={compact ? 'xs' : 'sm'}
                                loading={isLoading}
                                disabled={mutation.isPending && !isLoading}
                                onClick={(event) => event.stopPropagation()}
                            >
                                {!isLoading && <Icon className="size-3.5" aria-hidden="true" />}
                                {meta.label}
                            </Button>
                        </PopoverTrigger>
                        <PopoverContent
                            className="w-80 space-y-3"
                            onClick={(event) => event.stopPropagation()}
                        >
                            <div className="space-y-0.5">
                                <p className="text-sm font-semibold text-foreground">{meta.confirmLabel}</p>
                                <p className="text-xs text-muted-foreground">{meta.description}</p>
                            </div>
                            <div className="space-y-1.5">
                                <label className="text-[11px] font-medium text-muted-foreground">
                                    Audit note (optional)
                                </label>
                                <Textarea
                                    value={note}
                                    onChange={(event) => setNote(event.target.value)}
                                    maxLength={MAX_ACTION_NOTE_LENGTH}
                                    placeholder="Add context for the audit trail..."
                                    className="min-h-16 text-xs"
                                />
                                <p className="tabular text-right font-mono text-[10px] text-muted-foreground">
                                    {note.length}/{MAX_ACTION_NOTE_LENGTH}
                                </p>
                            </div>
                            <div className="flex items-center justify-end gap-2">
                                <Button variant="ghost" size="xs" onClick={() => setOpenStatus(null)}>
                                    Close
                                </Button>
                                <Button
                                    variant={meta.buttonVariant}
                                    size="xs"
                                    loading={isLoading}
                                    onClick={() => submitTransition(nextStatus, note)}
                                >
                                    {meta.confirmLabel}
                                </Button>
                            </div>
                        </PopoverContent>
                    </Popover>
                );
            })}
        </div>
    );
}
