import { Link } from '@tanstack/react-router';
import { ArrowRight } from 'lucide-react';
import type { AgingPlanStageDto, InventorySummaryDto } from '@/features/inventory/model/inventory.schemas';
import { cn } from '@/shared/lib/cn';
import { formatCurrency } from '@/shared/lib/format';

const STAGE_META: Record<AgingPlanStageDto['stage'], { label: string; hint: string; color: string }> = {
    no_plan: { label: 'Needs action', hint: 'Nobody has proposed an action yet', color: 'bg-critical' },
    proposed: { label: 'Proposed', hint: 'Waiting for approval', color: 'bg-warning' },
    approved: { label: 'Approved', hint: 'Being carried out', color: 'bg-healthy' },
};

function describeCoverage(summary: InventorySummaryDto, unworkedUnits: number, unworkedCost: number): string {
    const total = formatCurrency(summary.agingDailyCost);
    if (unworkedUnits === 0) {
        return `All ${total}/day of aging cost is being acted on: every aging vehicle has an open action.`;
    }
    const vehicles = unworkedUnits === 1 ? '1 vehicle' : `${unworkedUnits} vehicles`;
    const longest = summary.longestAgingWithoutActionDays;
    const waiting = longest
        ? ` The longest wait: ${longest} ${longest === 1 ? 'day' : 'days'} past the aging line with no action.`
        : '';
    return `${formatCurrency(unworkedCost)} of the ${total}/day aging cost still needs an action (${vehicles}).${waiting}`;
}

export function AgingPlanCoverage({ summary }: { summary: InventorySummaryDto }) {
    const total = Math.max(summary.agingDailyCost, 0.01);
    const unworked = summary.agingPlanCoverage.find((stage) => stage.stage === 'no_plan');
    const unworkedUnits = unworked?.units ?? 0;

    return (
        <section
            aria-label="Aging cost by action stage"
            className="flex h-full flex-col justify-between gap-4 rounded-2xl border border-border bg-surface p-5 shadow-card sm:p-6"
        >
            <div>
                <p className="text-xs text-muted-foreground">
                    Daily holding cost of vehicles held over {summary.agingThresholdDays} days, by action
                    stage
                </p>

                <p className="mt-3 rounded-xl border-l-4 border-primary bg-primary-soft px-3.5 py-2.5 text-sm text-foreground">
                    <span className="mr-2 text-[11px] font-semibold tracking-wider text-primary uppercase">
                        So what
                    </span>
                    {describeCoverage(summary, unworkedUnits, unworked?.dailyCost ?? 0)}
                </p>

                <div
                    className="mt-4 flex h-3 w-full overflow-hidden rounded-full bg-surface-muted"
                    aria-hidden
                >
                    {summary.agingPlanCoverage.map((stage) => (
                        <div
                            key={stage.stage}
                            className={STAGE_META[stage.stage].color}
                            style={{ width: `${(stage.dailyCost / total) * 100}%` }}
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
                                        <strong>{formatCurrency(stage.dailyCost)}</strong>/day
                                    </dd>
                                    <dd className="text-xs text-muted-foreground">{meta.hint}</dd>
                                </div>
                            </div>
                        );
                    })}
                </dl>
            </div>

            <Link
                to="/actions"
                search={unworkedUnits > 0 ? { tab: 'needs_action' } : {}}
                className="inline-flex min-h-10 w-fit items-center gap-2 rounded-xl bg-primary px-4 py-2.5 text-sm font-semibold text-primary-foreground shadow-xs transition-colors hover:bg-primary-hover"
            >
                {unworkedUnits > 0 ? 'Review these vehicles' : 'Open the action queue'}
                <ArrowRight className="size-4" aria-hidden />
            </Link>
        </section>
    );
}
