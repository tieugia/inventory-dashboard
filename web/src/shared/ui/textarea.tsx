import type { ComponentPropsWithoutRef } from 'react';
import { cn } from '@/shared/lib/cn';

export function Textarea({ className, ...props }: ComponentPropsWithoutRef<'textarea'>) {
    return (
        <textarea
            className={cn(
                'flex min-h-20 w-full rounded-lg border border-border bg-surface px-3 py-2 text-sm text-foreground shadow-xs transition-colors placeholder:text-muted-foreground/70 hover:border-border-strong focus-visible:border-primary focus-visible:ring-2 focus-visible:ring-primary/25 focus-visible:outline-none disabled:cursor-not-allowed disabled:opacity-50 aria-[invalid=true]:border-critical aria-[invalid=true]:focus-visible:ring-critical/25',
                className,
            )}
            {...props}
        />
    );
}
