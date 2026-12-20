import type { ReactNode } from 'react';
import { cn } from '@/shared/lib/cn';

interface EmptyStateProps {
    icon?: ReactNode;
    title: string;
    description?: string;
    action?: ReactNode;
    className?: string;
}

export function EmptyState({ icon, title, description, action, className }: EmptyStateProps) {
    return (
        <div
            className={cn(
                'flex flex-col items-center justify-center rounded-2xl border border-dashed border-border-strong bg-surface/50 px-6 py-12 text-center',
                className,
            )}
        >
            {icon && (
                <div className="mb-3 flex size-11 items-center justify-center rounded-xl border border-border bg-surface-muted text-muted-foreground">
                    {icon}
                </div>
            )}
            <h4 className="text-sm font-semibold text-foreground">{title}</h4>
            {description && (
                <p className="mt-1 max-w-sm text-xs leading-relaxed text-muted-foreground">{description}</p>
            )}
            {action && <div className="mt-4">{action}</div>}
        </div>
    );
}
