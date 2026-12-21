import { Link } from '@tanstack/react-router';
import { ArrowRight, BookOpen, CheckCircle2, Clock, Coins, Gauge, Search, Sparkles } from 'lucide-react';
import { Button } from '@/shared/ui/button';
import {
    Dialog,
    DialogContent,
    DialogDescription,
    DialogFooter,
    DialogHeader,
    DialogTitle,
} from '@/shared/ui/dialog';

interface QuickGuideDialogProps {
    open: boolean;
    onOpenChange: (open: boolean) => void;
    agingThresholdDays?: number;
}

const WORKFLOW_STEPS = [
    {
        step: '1',
        title: 'Spot aging vehicles',
        description:
            'Vehicles sitting past the aging threshold add holding cost every day. Use Overview or Inventory to find them fast.',
        icon: Search,
        color: 'bg-warning-soft text-warning border-warning-border',
    },
    {
        step: '2',
        title: 'Propose a next step',
        description:
            'Click any vehicle row to see why it is flagged, review the recommended action, and submit a proposal.',
        icon: Sparkles,
        color: 'bg-primary-soft text-primary border-primary/25',
    },
    {
        step: '3',
        title: 'Approve & mark done',
        description:
            'In Action Queue, review proposals, approve the ones to execute, and mark them done when finished.',
        icon: CheckCircle2,
        color: 'bg-healthy-soft text-healthy border-healthy-border',
    },
] as const;

const GLOSSARY = [
    {
        term: 'Priority score (0–100)',
        meaning:
            'Only aging vehicles are scored; all other stock is 0. Higher means more urgent. Combines days over threshold, holding cost eating into margin, slow model demand, and missing actions.',
        icon: Sparkles,
    },
    {
        term: 'Holding cost',
        meaning:
            'What one more day unsold costs: floorplan interest plus estimated price erosion (1% of list price every 15 days).',
        icon: Coins,
    },
    {
        term: 'Days supply',
        meaning:
            'Estimated days needed to sell current stock of that model based on the last 90 days of sales.',
        icon: Gauge,
    },
    {
        term: 'Aging stock',
        meaning:
            'In-stock vehicles held longer than the dealership’s target threshold (typically more than 90 days).',
        icon: Clock,
    },
] as const;

export function QuickGuideDialog({ open, onOpenChange, agingThresholdDays = 90 }: QuickGuideDialogProps) {
    return (
        <Dialog open={open} onOpenChange={onOpenChange}>
            <DialogContent className="max-h-[88vh] max-w-2xl overflow-y-auto">
                <DialogHeader>
                    <div className="flex items-center gap-2.5">
                        <div className="flex size-9 items-center justify-center rounded-xl bg-primary-soft text-primary">
                            <BookOpen className="size-4" aria-hidden="true" />
                        </div>
                        <div>
                            <DialogTitle className="text-lg">Welcome to Lotwise</DialogTitle>
                            <DialogDescription>
                                A quick guide to spotting aging cars (&gt;{agingThresholdDays} days) and
                                keeping stock moving.
                            </DialogDescription>
                        </div>
                    </div>
                </DialogHeader>

                <div className="mt-5 space-y-6">
                    <section className="space-y-3">
                        <h3 className="text-xs font-semibold tracking-wider text-muted-foreground uppercase">
                            How the 3-step workflow works
                        </h3>
                        <div className="grid gap-3 sm:grid-cols-3">
                            {WORKFLOW_STEPS.map(({ step, title, description, icon: Icon, color }) => (
                                <div
                                    key={step}
                                    className="rounded-xl border border-border bg-surface-muted/45 p-3.5"
                                >
                                    <div className="flex items-center justify-between">
                                        <span
                                            className={`inline-flex size-7 items-center justify-center rounded-lg border ${color}`}
                                        >
                                            <Icon className="size-3.5" aria-hidden="true" />
                                        </span>
                                        <span className="font-mono text-[11px] font-semibold text-muted-foreground">
                                            Step {step}
                                        </span>
                                    </div>
                                    <p className="mt-2.5 text-sm font-semibold text-foreground">{title}</p>
                                    <p className="mt-1 text-xs leading-relaxed text-muted-foreground">
                                        {description}
                                    </p>
                                </div>
                            ))}
                        </div>
                    </section>

                    <section className="space-y-3">
                        <h3 className="text-xs font-semibold tracking-wider text-muted-foreground uppercase">
                            Key terms made simple
                        </h3>
                        <dl className="grid gap-2.5 sm:grid-cols-2">
                            {GLOSSARY.map(({ term, meaning, icon: Icon }) => (
                                <div
                                    key={term}
                                    className="flex items-start gap-2.5 rounded-xl border border-border bg-surface p-3"
                                >
                                    <span className="mt-0.5 flex size-7 shrink-0 items-center justify-center rounded-lg bg-surface-muted text-primary">
                                        <Icon className="size-3.5" aria-hidden="true" />
                                    </span>
                                    <div>
                                        <dt className="text-xs font-semibold text-foreground">{term}</dt>
                                        <dd className="mt-0.5 text-[11px] leading-relaxed text-muted-foreground">
                                            {meaning}
                                        </dd>
                                    </div>
                                </div>
                            ))}
                        </dl>
                    </section>
                </div>

                <DialogFooter className="mt-6 border-t border-border pt-4">
                    <Button variant="ghost" onClick={() => onOpenChange(false)}>
                        Close
                    </Button>
                    <Button asChild variant="primary" onClick={() => onOpenChange(false)}>
                        <Link to="/actions" search={{ tab: 'needs_action' }}>
                            Go to Needs action
                            <ArrowRight className="size-3.5" aria-hidden="true" />
                        </Link>
                    </Button>
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
}
