import type { ComponentPropsWithoutRef } from 'react';
import { cn } from '@/shared/lib/cn';

export function Skeleton({ className, ...props }: ComponentPropsWithoutRef<'div'>) {
    return (
        <div
            className={cn('animate-pulse rounded-lg bg-surface-muted', className)}
            aria-hidden="true"
            {...props}
        />
    );
}
