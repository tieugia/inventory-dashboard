import { PRIORITY_REASON_LABELS } from '@/features/inventory/model/inventory.constants';
import type { VehicleDetailDto } from '@/features/inventory/model/inventory.schemas';
import { cn } from '@/shared/lib/cn';

interface PriorityBreakdownProps {
    score: number;
    reasons: VehicleDetailDto['priorityReasons'];
}

export function PriorityBreakdown({ score, reasons }: PriorityBreakdownProps) {
    return (
        <section className="space-y-3">
            <div className="flex items-center justify-between">
                <div>
                    <h4 className="text-xs font-semibold tracking-wider text-muted-foreground uppercase">
                        Why this priority
                    </h4>
                    <p className="mt-0.5 text-[11px] text-muted-foreground">
                        Only aging vehicles are scored, up to 100 — higher scores need attention sooner.
                    </p>
                </div>
                <span className="tabular rounded-lg bg-surface-muted px-2.5 py-1 font-mono text-xs font-bold text-foreground">
                    {score} / 100
                </span>
            </div>
            {reasons.length === 0 ? (
                <p className="rounded-xl border border-border bg-surface p-4 text-xs text-muted-foreground">
                    Not scored: this vehicle is not aging, so it needs no action yet.
                </p>
            ) : (
                <div className="space-y-3.5 rounded-xl border border-border bg-surface p-4">
                    {reasons.map((reason) => {
                        const meta = PRIORITY_REASON_LABELS[reason.code] ?? {
                            label: reason.code,
                            maxPoints: 40,
                        };
                        const pct = Math.min(100, Math.round((reason.points / meta.maxPoints) * 100));
                        return (
                            <div key={reason.code} className="space-y-1.5">
                                <div className="flex items-center justify-between gap-2 text-xs">
                                    <span className="font-semibold text-foreground">{meta.label}</span>
                                    <span className="tabular font-mono font-semibold text-primary">
                                        +{reason.points} / {meta.maxPoints} pts
                                    </span>
                                </div>
                                <div className="h-2 w-full overflow-hidden rounded-full bg-surface-muted">
                                    <div
                                        className={cn(
                                            'h-full rounded-full transition-all duration-500',
                                            pct >= 75
                                                ? 'bg-critical'
                                                : pct >= 45
                                                  ? 'bg-warning'
                                                  : 'bg-primary',
                                        )}
                                        style={{ width: `${pct}%` }}
                                    />
                                </div>
                                <p className="text-[11px] text-muted-foreground">{reason.message}</p>
                            </div>
                        );
                    })}
                </div>
            )}
        </section>
    );
}
