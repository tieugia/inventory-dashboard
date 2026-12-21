import { SimpleTooltip } from '@/shared/ui/tooltip';

interface ModelYearBadgeProps {
    year: number;
    isPriorModelYear: boolean;
}

/** The model year; marked when a newer model year is already on sale, because such a unit loses value faster. */
export function ModelYearBadge({ year, isPriorModelYear }: ModelYearBadgeProps) {
    if (!isPriorModelYear) {
        return (
            <span className="rounded-md bg-surface-muted px-1.5 py-0.5 font-mono text-[10px] font-medium text-muted-foreground">
                {year}
            </span>
        );
    }

    return (
        <SimpleTooltip content="Older model year: a newer model year is on sale, so this unit loses value faster.">
            <span className="rounded-md border border-warning-border bg-warning-soft px-1.5 py-0.5 font-mono text-[10px] font-semibold text-warning">
                MY {year} · older
            </span>
        </SimpleTooltip>
    );
}
