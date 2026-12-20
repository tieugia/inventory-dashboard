import type { ComponentPropsWithoutRef } from 'react';
import { cn } from '@/shared/lib/cn';

export function Card({ className, ...props }: ComponentPropsWithoutRef<'div'>) {
    return (
        <div
            className={cn(
                'rounded-2xl border border-border bg-surface shadow-card transition-colors',
                className,
            )}
            {...props}
        />
    );
}

export function CardHeader({ className, ...props }: ComponentPropsWithoutRef<'div'>) {
    return <div className={cn('flex flex-col gap-1 p-5 pb-3', className)} {...props} />;
}

export function CardTitle({ className, ...props }: ComponentPropsWithoutRef<'h3'>) {
    return (
        <h3 className={cn('text-sm font-semibold tracking-tight text-foreground', className)} {...props} />
    );
}

export function CardDescription({ className, ...props }: ComponentPropsWithoutRef<'p'>) {
    return <p className={cn('text-xs text-muted-foreground', className)} {...props} />;
}

export function CardContent({ className, ...props }: ComponentPropsWithoutRef<'div'>) {
    return <div className={cn('p-5 pt-0', className)} {...props} />;
}

export function CardFooter({ className, ...props }: ComponentPropsWithoutRef<'div'>) {
    return <div className={cn('flex items-center justify-between gap-3 p-5 pt-3', className)} {...props} />;
}
