import { getPriorityTier } from '@/features/inventory/model/inventory.constants';
import { cn } from '@/shared/lib/cn';
import { SimpleTooltip } from '@/shared/ui/tooltip';

interface PriorityBadgeProps {
    score: number;
    size?: 'sm' | 'md' | 'lg';
    showTier?: boolean;
    className?: string;
}

export function PriorityBadge({ score, size = 'md', showTier = false, className }: PriorityBadgeProps) {
    const tier = getPriorityTier(score);

    const sizeClass =
        size === 'sm'
            ? 'h-6 min-w-9 text-xs px-1.5 rounded-lg'
            : size === 'lg'
              ? 'size-12 text-lg rounded-2xl'
              : 'h-7 min-w-10 text-xs px-2 rounded-lg';

    const badge = (
        <span
            className={cn(
                'tabular inline-flex items-center justify-center border font-mono font-bold shadow-2xs',
                tier.ringClass,
                sizeClass,
                className,
            )}
        >
            {score}
        </span>
    );

    return (
        <SimpleTooltip
            content={
                score === 0
                    ? 'Priority 0/100 — only aging vehicles are scored. This one needs no action yet.'
                    : `Priority ${score}/100 (${tier.label}) — higher score means more urgent action needed.`
            }
        >
            {showTier ? (
                <span className="inline-flex flex-col items-center gap-0.5">
                    {badge}
                    <span className="text-[10px] font-medium text-muted-foreground">{tier.label}</span>
                </span>
            ) : (
                badge
            )}
        </SimpleTooltip>
    );
}
