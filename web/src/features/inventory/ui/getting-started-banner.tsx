import { useState } from 'react';
import { Link } from '@tanstack/react-router';
import { ArrowRight, CheckCircle2, Compass, Search, Sparkles, X } from 'lucide-react';
import { getStoredValue, setStoredValue } from '@/shared/lib/storage';
import { Button } from '@/shared/ui/button';

const DISMISSED_KEY = 'lotwise.gettingStarted.dismissed';

interface GettingStartedBannerProps {
    agingThresholdDays?: number;
    unworkedCount?: number;
}

export function GettingStartedBanner({
    agingThresholdDays = 90,
    unworkedCount = 0,
}: GettingStartedBannerProps) {
    const [dismissed, setDismissed] = useState<boolean>(() => getStoredValue(DISMISSED_KEY, false));

    if (dismissed) return null;

    const handleDismiss = () => {
        setDismissed(true);
        setStoredValue(DISMISSED_KEY, true);
    };

    const steps = [
        {
            number: '1',
            title: 'Spot aging cars',
            detail: `Any unit over ${agingThresholdDays} days in stock accrues extra interest and needs attention.`,
            icon: Search,
            accent: 'bg-warning-soft text-warning border-warning-border',
        },
        {
            number: '2',
            title: 'Click a car to propose',
            detail: 'Open any vehicle row to view its score, suggested action, and submit a plan.',
            icon: Sparkles,
            accent: 'bg-primary-soft text-primary border-primary/25',
        },
        {
            number: '3',
            title: 'Approve & finish',
            detail: 'Track proposals in Action Queue from Proposed → Approved → Done.',
            icon: CheckCircle2,
            accent: 'bg-healthy-soft text-healthy border-healthy-border',
        },
    ] as const;

    return (
        <section
            aria-label="Getting started guide"
            className="relative overflow-hidden rounded-2xl border border-primary/20 bg-surface p-4 shadow-card sm:p-5"
        >
            <div className="flex flex-wrap items-start justify-between gap-3">
                <div className="flex items-center gap-2.5">
                    <span className="flex size-8 items-center justify-center rounded-xl bg-primary-soft text-primary">
                        <Compass className="size-4" aria-hidden="true" />
                    </span>
                    <div>
                        <h2 className="text-sm font-semibold text-foreground">
                            New here? Manage aging stock in 3 quick steps
                        </h2>
                        <p className="text-xs text-muted-foreground">
                            Follow this simple daily flow to reduce floorplan interest and keep cars turning.
                        </p>
                    </div>
                </div>
                <div className="flex items-center gap-2">
                    {unworkedCount > 0 && (
                        <Button asChild variant="subtle" size="xs">
                            <Link to="/actions" search={{ tab: 'needs_action' }}>
                                Start with {unworkedCount} waiting
                                <ArrowRight className="size-3" aria-hidden="true" />
                            </Link>
                        </Button>
                    )}
                    <button
                        type="button"
                        onClick={handleDismiss}
                        aria-label="Hide getting started guide"
                        title="Hide guide (reopen anytime from Guide in the top bar)"
                        className="rounded-lg p-1.5 text-muted-foreground transition-colors hover:bg-surface-muted hover:text-foreground"
                    >
                        <X className="size-4" aria-hidden="true" />
                    </button>
                </div>
            </div>

            <div className="mt-4 grid gap-3 md:grid-cols-3">
                {steps.map(({ number, title, detail, icon: Icon, accent }) => (
                    <div
                        key={number}
                        className="flex items-start gap-3 rounded-xl border border-border/80 bg-surface-muted/45 p-3"
                    >
                        <span
                            className={`mt-0.5 flex size-7 shrink-0 items-center justify-center rounded-lg border ${accent}`}
                        >
                            <Icon className="size-3.5" aria-hidden="true" />
                        </span>
                        <div className="min-w-0">
                            <p className="text-xs font-semibold text-foreground">
                                <span className="mr-1 font-mono text-muted-foreground">{number}.</span>
                                {title}
                            </p>
                            <p className="mt-0.5 text-[11px] leading-relaxed text-muted-foreground">
                                {detail}
                            </p>
                        </div>
                    </div>
                ))}
            </div>
        </section>
    );
}
