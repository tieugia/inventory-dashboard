import { cva, type VariantProps } from 'class-variance-authority';
import type { ComponentPropsWithoutRef } from 'react';
import { cn } from '@/shared/lib/cn';

const badgeVariants = cva(
    'inline-flex items-center gap-1 rounded-full border px-2 py-0.5 text-[11px] font-medium whitespace-nowrap transition-colors',
    {
        variants: {
            variant: {
                neutral: 'border-border bg-surface-muted text-muted-foreground',
                primary: 'border-primary/25 bg-primary-soft text-primary',
                critical: 'border-critical-border bg-critical-soft text-critical',
                warning: 'border-warning-border bg-warning-soft text-warning',
                healthy: 'border-healthy-border bg-healthy-soft text-healthy',
                info: 'border-info-border bg-info-soft text-info',
                outline: 'border-border-strong bg-transparent text-foreground',
            },
        },
        defaultVariants: {
            variant: 'neutral',
        },
    },
);

export interface BadgeProps extends ComponentPropsWithoutRef<'span'>, VariantProps<typeof badgeVariants> {}

export function Badge({ className, variant, ...props }: BadgeProps) {
    return <span className={cn(badgeVariants({ variant }), className)} {...props} />;
}

export { badgeVariants };
