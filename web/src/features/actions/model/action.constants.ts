import {
    ArrowLeftRight,
    Gavel,
    Megaphone,
    MoreHorizontal,
    TrendingDown,
    type LucideIcon,
} from 'lucide-react';
import type { ActionStatus, ActionType, TransitionStatus } from '@/features/actions/model/action.schemas';

export const ALLOWED_TRANSITIONS: Record<ActionStatus, readonly ActionStatus[]> = {
    proposed: ['approved', 'cancelled'],
    approved: ['done', 'cancelled'],
    done: [],
    cancelled: [],
};

export interface ActionTypeMeta {
    value: ActionType;
    label: string;
    description: string;
    icon: LucideIcon;
}

export const ACTION_TYPE_META: Record<ActionType, ActionTypeMeta> = {
    price_reduction: {
        value: 'price_reduction',
        label: 'Price Reduction',
        description: 'Drop retail list price to spark fresh demand.',
        icon: TrendingDown,
    },
    transfer: {
        value: 'transfer',
        label: 'Dealer Transfer',
        description: 'Move stock to a store with faster turn rate.',
        icon: ArrowLeftRight,
    },
    wholesale: {
        value: 'wholesale',
        label: 'Wholesale',
        description: 'Liquidate via auction to cap holding losses.',
        icon: Gavel,
    },
    promotion: {
        value: 'promotion',
        label: 'Promotion',
        description: 'Add marketing spend, incentive, or service pack.',
        icon: Megaphone,
    },
    other: {
        value: 'other',
        label: 'Other',
        description: 'Log a custom operational plan.',
        icon: MoreHorizontal,
    },
};

export const ACTION_TYPES: readonly ActionTypeMeta[] = Object.values(ACTION_TYPE_META);

export interface ActionStatusMeta {
    label: string;
    badgeVariant: 'warning' | 'info' | 'healthy' | 'neutral';
    dotClass: string;
}

export const ACTION_STATUS_META: Record<ActionStatus, ActionStatusMeta> = {
    proposed: {
        label: 'Proposed',
        badgeVariant: 'warning',
        dotClass: 'bg-warning',
    },
    approved: {
        label: 'Approved',
        badgeVariant: 'info',
        dotClass: 'bg-info',
    },
    done: {
        label: 'Done',
        badgeVariant: 'healthy',
        dotClass: 'bg-healthy',
    },
    cancelled: {
        label: 'Cancelled',
        badgeVariant: 'neutral',
        dotClass: 'bg-muted-foreground',
    },
};

export interface TransitionMeta {
    label: string;
    confirmLabel: string;
    buttonVariant: 'primary' | 'secondary' | 'destructive';
    description: string;
}

export const TRANSITION_META: Record<TransitionStatus, TransitionMeta> = {
    approved: {
        label: 'Approve',
        confirmLabel: 'Confirm approval',
        buttonVariant: 'primary',
        description: 'Authorize this action for execution.',
    },
    done: {
        label: 'Mark done',
        confirmLabel: 'Confirm completion',
        buttonVariant: 'primary',
        description: 'Record that this action has been completed.',
    },
    cancelled: {
        label: 'Cancel',
        confirmLabel: 'Cancel action',
        buttonVariant: 'destructive',
        description: 'Close this action without completing it.',
    },
};

export function isTransitionStatus(status: ActionStatus): status is TransitionStatus {
    return status === 'approved' || status === 'done' || status === 'cancelled';
}
