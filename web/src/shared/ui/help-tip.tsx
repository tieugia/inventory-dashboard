import { HelpCircle } from 'lucide-react';
import { cn } from '@/shared/lib/cn';
import { SimpleTooltip } from '@/shared/ui/tooltip';

interface HelpTipProps {
    text: string;
    label?: string;
    className?: string;
    side?: 'top' | 'right' | 'bottom' | 'left';
}

export function HelpTip({ text, label = 'More information', className, side = 'top' }: HelpTipProps) {
    return (
        <SimpleTooltip content={text} side={side}>
            <button
                type="button"
                aria-label={label}
                onClick={(event) => event.stopPropagation()}
                className={cn(
                    'inline-flex size-4 shrink-0 items-center justify-center rounded-full text-muted-foreground/75 transition-colors hover:bg-surface-muted hover:text-foreground focus-visible:text-primary',
                    className,
                )}
            >
                <HelpCircle className="size-3.5" aria-hidden="true" />
            </button>
        </SimpleTooltip>
    );
}
