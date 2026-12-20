import { ACTION_STATUS_META, ACTION_TYPE_META } from '@/features/actions/model/action.constants';
import type { ActionStatus, ActionType } from '@/features/actions/model/action.schemas';
import { cn } from '@/shared/lib/cn';
import { Badge } from '@/shared/ui/badge';

export function ActionStatusBadge({ status, className }: { status: ActionStatus; className?: string }) {
    const meta = ACTION_STATUS_META[status];
    return (
        <Badge variant={meta.badgeVariant} className={cn('gap-1.5', className)}>
            <span className={cn('size-1.5 rounded-full', meta.dotClass)} aria-hidden="true" />
            {meta.label}
        </Badge>
    );
}

export function ActionTypeBadge({ type, className }: { type: ActionType; className?: string }) {
    const meta = ACTION_TYPE_META[type];
    const Icon = meta.icon;
    return (
        <Badge variant="outline" className={cn('gap-1', className)}>
            <Icon className="size-3 text-muted-foreground" aria-hidden="true" />
            {meta.label}
        </Badge>
    );
}
