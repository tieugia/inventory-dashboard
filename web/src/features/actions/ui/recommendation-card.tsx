import { Sparkles } from 'lucide-react';
import { ACTION_TYPE_META } from '@/features/actions/model/action.constants';
import type { ActionType } from '@/features/actions/model/action.schemas';
import { formatCurrency } from '@/shared/lib/format';
import { Badge } from '@/shared/ui/badge';
import { Button } from '@/shared/ui/button';

export interface RecommendationViewModel {
    type: ActionType;
    instruction: string;
    rationale: string;
    expectedImpact: string;
    targetPrice: number | null;
    targetDealershipId: number | null;
    targetDealershipName: string | null;
}

interface RecommendationCardProps {
    recommendation: RecommendationViewModel;
    onPropose: () => void;
    onCustomize: () => void;
    isSubmitting?: boolean;
}

export function RecommendationCard({
    recommendation,
    onPropose,
    onCustomize,
    isSubmitting = false,
}: RecommendationCardProps) {
    const meta = ACTION_TYPE_META[recommendation.type];
    const Icon = meta.icon;

    return (
        <div className="recommendation-surface rounded-2xl p-4 shadow-card sm:p-5">
            <div className="flex flex-wrap items-start justify-between gap-3">
                <div className="flex items-center gap-3">
                    <div className="flex size-9 shrink-0 items-center justify-center rounded-xl bg-primary text-primary-foreground shadow-xs">
                        <Sparkles className="size-4" aria-hidden="true" />
                    </div>
                    <div>
                        <p className="text-[11px] font-semibold tracking-wider text-primary uppercase">
                            Suggested next step
                        </p>
                        <p className="mt-0.5 flex items-center gap-1.5 text-base font-semibold text-foreground">
                            <Icon className="size-4 text-primary" aria-hidden="true" />
                            {meta.label}
                        </p>
                    </div>
                </div>
                <div className="flex flex-wrap items-center gap-1.5">
                    {recommendation.targetPrice !== null && (
                        <Badge
                            variant="primary"
                            className="tabular px-2.5 py-1 font-mono text-xs font-semibold"
                        >
                            Target {formatCurrency(recommendation.targetPrice)}
                        </Badge>
                    )}
                    {recommendation.targetDealershipName && (
                        <Badge variant="info" className="px-2.5 py-1 text-xs font-semibold">
                            &rarr; {recommendation.targetDealershipName}
                        </Badge>
                    )}
                </div>
            </div>

            <p className="mt-3 rounded-xl border-l-4 border-primary bg-primary-soft px-3.5 py-2.5 text-sm leading-relaxed text-foreground">
                <span className="font-semibold">Do this:</span> {recommendation.instruction}
            </p>

            <div className="mt-2 rounded-xl border border-border/70 bg-surface/80 px-3.5 py-2.5">
                <p className="text-[11px] font-semibold text-foreground">Expected impact</p>
                <p className="tabular mt-0.5 text-xs leading-relaxed text-muted-foreground">
                    {recommendation.expectedImpact}
                </p>
            </div>

            <div className="mt-2 rounded-xl border border-border/70 bg-surface/80 px-3.5 py-2.5">
                <p className="text-[11px] font-semibold text-foreground">Why we suggest this</p>
                <p className="mt-0.5 text-xs leading-relaxed text-muted-foreground">
                    {recommendation.rationale}
                </p>
            </div>

            <div className="mt-4 flex flex-wrap items-center gap-2">
                <Button variant="primary" size="sm" loading={isSubmitting} onClick={onPropose}>
                    <Sparkles className="size-3.5" aria-hidden="true" />
                    Propose recommended
                </Button>
                <Button variant="secondary" size="sm" disabled={isSubmitting} onClick={onCustomize}>
                    Customize&hellip;
                </Button>
            </div>
        </div>
    );
}
