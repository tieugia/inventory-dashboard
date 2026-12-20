import type { ComponentPropsWithoutRef, ReactNode } from 'react';
import { cn } from '@/shared/lib/cn';

export interface InputProps extends ComponentPropsWithoutRef<'input'> {
    leftIcon?: ReactNode;
}

export function Input({ className, leftIcon, type = 'text', ...props }: InputProps) {
    if (leftIcon) {
        return (
            <div className="relative flex items-center">
                <span
                    className="pointer-events-none absolute left-3 flex items-center text-muted-foreground"
                    aria-hidden="true"
                >
                    {leftIcon}
                </span>
                <input
                    type={type}
                    className={cn(
                        'flex h-9 w-full rounded-lg border border-border bg-surface py-1.5 pr-3 pl-9 text-sm text-foreground shadow-xs transition-colors placeholder:text-muted-foreground/70 hover:border-border-strong focus-visible:border-primary focus-visible:ring-2 focus-visible:ring-primary/25 focus-visible:outline-none disabled:cursor-not-allowed disabled:opacity-50 aria-[invalid=true]:border-critical aria-[invalid=true]:focus-visible:ring-critical/25',
                        className,
                    )}
                    {...props}
                />
            </div>
        );
    }

    return (
        <input
            type={type}
            className={cn(
                'flex h-9 w-full rounded-lg border border-border bg-surface px-3 py-1.5 text-sm text-foreground shadow-xs transition-colors placeholder:text-muted-foreground/70 hover:border-border-strong focus-visible:border-primary focus-visible:ring-2 focus-visible:ring-primary/25 focus-visible:outline-none disabled:cursor-not-allowed disabled:opacity-50 aria-[invalid=true]:border-critical aria-[invalid=true]:focus-visible:ring-critical/25',
                className,
            )}
            {...props}
        />
    );
}
