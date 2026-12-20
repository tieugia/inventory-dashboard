import { useState } from 'react';
import { ChevronRight } from 'lucide-react';
import type { AgeBucket, AgeBucketSummaryDto } from '@/features/inventory/model/inventory.schemas';
import { cn } from '@/shared/lib/cn';
import { formatCurrency, formatNumber } from '@/shared/lib/format';
import { Badge } from '@/shared/ui/badge';
import { HelpTip } from '@/shared/ui/help-tip';
import { Skeleton } from '@/shared/ui/skeleton';

interface AgeDistributionChartProps {
    buckets?: AgeBucketSummaryDto[];
    isLoading: boolean;
    onSelectBucket: (bucket: AgeBucket) => void;
}

const bands = {
    '0-30': {
        label: '0–30 days',
        hint: 'Fresh',
        color: 'bg-[#2fb88c]',
        isAging: false,
    },
    '31-60': {
        label: '31–60 days',
        hint: 'Healthy',
        color: 'bg-[#199684]',
        isAging: false,
    },
    '61-90': {
        label: '61–90 days',
        hint: 'Watch',
        color: 'bg-[#f59e0b]',
        isAging: false,
    },
    '90+': {
        label: 'Over 90 days',
        hint: 'Aging',
        color: 'bg-[#e14965]',
        isAging: true,
    },
} as const;

export function AgeDistributionChart({ buckets, isLoading, onSelectBucket }: AgeDistributionChartProps) {
    const [metric, setMetric] = useState<'units' | 'holdingCost'>('units');

    if (!buckets) return isLoading ? <Skeleton className="h-[272px] rounded-2xl" /> : null;

    const max = Math.max(1, ...buckets.map((b) => b[metric]));
    const total = buckets.reduce((sum, b) => sum + b[metric], 0);

    return (
        <section
            aria-label="Stock by age"
            className="flex flex-col justify-between gap-4 rounded-2xl border border-border bg-surface p-5 shadow-card sm:p-6"
        >
            <div className="flex flex-wrap items-start justify-between gap-2">
                <div>
                    <div className="flex items-center gap-1.5">
                        <h2 className="text-lg font-semibold tracking-tight text-foreground">
                            Time in stock
                        </h2>
                        <HelpTip
                            label="About time in stock"
                            text="Shows how long in-stock vehicles have been on the lot. Click any row to filter Inventory to that age group."
                        />
                    </div>
                    <p className="mt-0.5 text-xs text-muted-foreground">
                        Click any age band to inspect those vehicles.
                    </p>
                </div>

                <div
                    className="flex rounded-xl border border-border bg-surface-muted p-0.5"
                    role="group"
                    aria-label="Chart metric"
                >
                    {(['units', 'holdingCost'] as const).map((key) => (
                        <button
                            key={key}
                            type="button"
                            aria-pressed={metric === key}
                            onClick={() => setMetric(key)}
                            className="rounded-lg px-2.5 py-1 text-xs font-medium text-muted-foreground transition-all aria-pressed:bg-surface aria-pressed:text-foreground aria-pressed:shadow-xs"
                        >
                            {key === 'units' ? 'Vehicles' : 'Interest cost'}
                        </button>
                    ))}
                </div>
            </div>

            <div className="space-y-1.5">
                {buckets.map((b) => {
                    const band = bands[b.bucket];
                    const widthPct = b[metric] === 0 ? 0 : Math.max(4, (100 * b[metric]) / max);
                    const sharePct = total > 0 ? Math.round((b[metric] / total) * 100) : 0;

                    return (
                        <button
                            type="button"
                            key={b.bucket}
                            onClick={() => onSelectBucket(b.bucket)}
                            title={`${formatNumber(b.units)} vehicles · ${formatCurrency(b.stockValueAtCost)} at cost · ${formatCurrency(b.holdingCost)} interest`}
                            className={cn(
                                'group flex min-h-11 w-full items-center gap-2.5 rounded-xl px-2.5 py-1.5 text-left text-[13px] transition-colors hover:bg-surface-muted/80 sm:gap-3',
                                band.isAging &&
                                    b.units > 0 &&
                                    'bg-critical-soft/35 hover:bg-critical-soft/60',
                            )}
                        >
                            <div className="flex w-[112px] shrink-0 items-center gap-1.5">
                                <span
                                    className={cn(
                                        'font-medium transition-colors group-hover:text-primary',
                                        band.isAging ? 'text-foreground' : 'text-muted-foreground',
                                    )}
                                >
                                    {band.label}
                                </span>
                            </div>

                            <div className="h-3 flex-1 overflow-hidden rounded-full bg-surface-muted">
                                <span
                                    className={cn(
                                        'block h-full rounded-full transition-all duration-500',
                                        band.color,
                                    )}
                                    style={{ width: `${widthPct}%` }}
                                />
                            </div>

                            <div className="flex shrink-0 items-center gap-2">
                                {band.isAging && b.units > 0 && (
                                    <Badge
                                        variant="critical"
                                        className="hidden px-1.5 py-0 text-[10px] sm:inline-flex"
                                    >
                                        Aging
                                    </Badge>
                                )}
                                <span
                                    className={cn(
                                        'text-right font-semibold text-foreground tabular-nums',
                                        metric === 'units' ? 'w-14' : 'w-20',
                                    )}
                                >
                                    {metric === 'units' ? (
                                        <>
                                            {formatNumber(b.units)}{' '}
                                            <span className="text-[11px] font-normal text-muted-foreground">
                                                ({sharePct}%)
                                            </span>
                                        </>
                                    ) : (
                                        formatCurrency(b.holdingCost)
                                    )}
                                </span>
                                <ChevronRight
                                    className="size-3.5 text-muted-foreground/70 transition-transform group-hover:translate-x-0.5 group-hover:text-primary"
                                    aria-hidden
                                />
                            </div>
                        </button>
                    );
                })}
            </div>

            <div className="flex flex-wrap items-center justify-between gap-2 border-t border-border/70 pt-3 text-xs text-muted-foreground">
                <span>
                    {metric === 'units'
                        ? `${formatNumber(total)} total vehicles in stock`
                        : `${formatCurrency(total)} total floorplan interest since arrival`}
                </span>
                <span className="flex items-center gap-1.5 text-[11px]">
                    <span className="size-2 rounded-full bg-[#e14965]" aria-hidden />
                    Over 90 days requires action
                </span>
            </div>
        </section>
    );
}
