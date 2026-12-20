import { cva, type VariantProps } from 'class-variance-authority';
import { Loader2 } from 'lucide-react';
import { Slot } from 'radix-ui';
import type { ComponentPropsWithoutRef } from 'react';
import { cn } from '@/shared/lib/cn';

const buttonVariants = cva(
    'inline-flex shrink-0 items-center justify-center gap-2 rounded-lg font-medium whitespace-nowrap transition-all duration-150 focus-visible:ring-2 focus-visible:ring-primary/60 focus-visible:outline-none disabled:pointer-events-none disabled:opacity-50',
    {
        variants: {
            variant: {
                primary:
                    'bg-primary text-primary-foreground shadow-sm hover:bg-primary-hover active:scale-[0.99]',
                secondary:
                    'border border-border bg-surface text-foreground shadow-xs hover:border-border-strong hover:bg-surface-muted',
                outline: 'border border-border-strong bg-transparent text-foreground hover:bg-surface-muted',
                ghost: 'text-muted-foreground hover:bg-surface-muted hover:text-foreground',
                destructive:
                    'border border-critical-border bg-critical-soft text-critical hover:bg-critical hover:text-white',
                subtle: 'bg-primary-soft text-primary hover:bg-primary/20',
            },
            size: {
                xs: 'h-7 px-2.5 text-xs',
                sm: 'h-8 px-3 text-xs',
                md: 'h-9 px-3.5 text-sm',
                lg: 'h-10 px-4 text-sm',
                icon: 'size-9',
                'icon-sm': 'size-7',
            },
        },
        defaultVariants: {
            variant: 'secondary',
            size: 'md',
        },
    },
);

export interface ButtonProps extends ComponentPropsWithoutRef<'button'>, VariantProps<typeof buttonVariants> {
    asChild?: boolean;
    loading?: boolean;
}

export function Button({
    className,
    variant,
    size,
    asChild = false,
    loading = false,
    disabled,
    children,
    type = 'button',
    ...props
}: ButtonProps) {
    if (asChild) {
        return (
            <Slot.Root className={cn(buttonVariants({ variant, size }), className)} {...props}>
                {children}
            </Slot.Root>
        );
    }

    return (
        <button
            type={type}
            className={cn(buttonVariants({ variant, size }), className)}
            disabled={disabled || loading}
            {...props}
        >
            {loading && <Loader2 className="size-3.5 animate-spin" aria-hidden="true" />}
            {children}
        </button>
    );
}

export { buttonVariants };
