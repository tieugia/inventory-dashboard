import type { AgingPlanStageDto, InventorySummaryDto } from '@/features/inventory/model/inventory.schemas';
import { cn } from '@/shared/lib/cn';
import { formatCurrency } from '@/shared/lib/format';

const STAGE_META: Record<AgingPlanStageDto['stage'], { label: string; hint: string; color: string }> = {
    no_plan: { label: 'No plan yet', hint: 'Nobody has proposed an action', color: 'bg-critical' },
    proposed: { label: 'Proposed', hint: 'Waiting for approval', color: 'bg-warning' },
    approved: { label: 'Approved', hint: 'Being carried out', color: 'bg-healthy' },
};

function describeCoverage(summary: InventorySummaryDto): string {
    const uncovered = summary.agingPlanCoverage.find((stage) => stage.stage === 'no_plan');
    const total = formatCurrency(summary.agingDailyHoldingCost);

    if (!uncovered || uncovered.units === 0) {
        return `Every aging vehicle has a plan: all ${total}/day of aging cost is covered by an open action.`;
    }
    const vehicles = uncovered.units === 1 ? '1 vehicle' : `${uncovered.units} vehicles`;
    return `${formatCurrency(uncovered.dailyHoldingCost)} of the ${total}/day aging cost has no plan yet (${vehicles}).`;
}

export function AgingPlanCoverage({ summary }: { summary: InventorySummaryDto }) {
    if (summary.agingUnits === 0) return null;
    const total = Math.max(summary.agingDailyHoldingCost, 0.01);

    return (
        <section
            aria-label="Aging cost covered by a plan"
            className="rounded-2xl border border-border bg-surface p-5 shadow-card sm:p-6"
        >
            <div className="flex flex-wrap items-baseline justify-between gap-2">
                <h2 className="text-lg font-semibold tracking-tight text-foreground">
                    Is the aging cost covered by a plan?
                </h2>
                <p className="text-xs text-muted-foreground">
                    Daily holding cost of the {summary.agingUnits} aging vehicles, by action stage
                </p>
            </div>

            <p className="mt-3 rounded-xl border-l-4 border-primary bg-primary-soft px-3.5 py-2.5 text-sm text-foreground">
                <span className="mr-2 text-[11px] font-semibold tracking-wider text-primary uppercase">
                    So what
                </span>
                {describeCoverage(summary)}
            </p>

            <div className="mt-4 flex h-3 w-full overflow-hidden rounded-full bg-surface-muted" aria-hidden>
                {summary.agingPlanCoverage.map((stage) => (
                    <div
                        key={stage.stage}
                        className={STAGE_META[stage.stage].color}
                        style={{ width: `${(stage.dailyHoldingCost / total) * 100}%` }}
                    />
                ))}
            </div>

            <dl className="mt-4 grid gap-3 sm:grid-cols-3">
                {summary.agingPlanCoverage.map((stage) => {
                    const meta = STAGE_META[stage.stage];
                    return (
                        <div key={stage.stage} className="flex items-start gap-2.5">
                            <span
                                className={cn('mt-1.5 size-2.5 shrink-0 rounded-full', meta.color)}
                                aria-hidden
                            />
                            <div>
                                <dt className="text-sm font-medium text-foreground">{meta.label}</dt>
                                <dd className="tabular text-sm text-foreground">
                                    <strong>{formatCurrency(stage.dailyHoldingCost)}</strong>/day ·{' '}
                                    {stage.units} {stage.units === 1 ? 'vehicle' : 'vehicles'}
                                </dd>
                                <dd className="text-xs text-muted-foreground">{meta.hint}</dd>
                            </div>
                        </div>
                    );
                })}
            </dl>
        </section>
    );
}
