import { Link } from '@tanstack/react-router';
import { ArrowRight, CheckCircle2, ClipboardCheck, Flame } from 'lucide-react';
import type { InventorySummaryDto } from '@/features/inventory/model/inventory.schemas';
import { formatCurrency } from '@/shared/lib/format';

export function ReviewCard({ summary }: { summary: InventorySummaryDto }) {
    const count = summary.agingUnitsWithoutAction;
    const workedAging = Math.max(0, summary.agingUnits - count);

    return (
        <section className="review-card relative isolate flex min-h-[272px] flex-col items-start justify-between overflow-hidden rounded-2xl p-6 text-white shadow-card sm:p-7">
            <img
                alt=""
                src="/drive.svg"
                className="pointer-events-none absolute inset-y-0 right-0 -z-10 h-full w-[65%] object-cover object-[66%_50%]"
            />

            <div className="w-full">
                <div className="inline-flex items-center gap-2 rounded-full bg-white/12 px-3 py-1 text-[11px] font-semibold tracking-[0.08em] text-[#d3f7e8] uppercase backdrop-blur-xs">
                    {count > 0 ? (
                        <ClipboardCheck className="size-3.5" aria-hidden />
                    ) : (
                        <CheckCircle2 className="size-3.5 text-[#b6f7a8]" aria-hidden />
                    )}
                    Next priority
                </div>

                <h2 className="mt-4 max-w-[70%] text-2xl leading-tight font-bold tracking-tight xl:text-[30px]">
                    {count === 0
                        ? 'All aging vehicles are covered'
                        : count === 1
                          ? '1 vehicle needs a plan'
                          : `${count} vehicles need a plan`}
                </h2>

                <p className="mt-2 max-w-[60%] text-sm leading-relaxed text-[#daf2ea]">
                    {count > 0
                        ? `Held over ${summary.agingThresholdDays} days with no open action yet. Review them to propose a price drop, transfer, or promo.`
                        : 'Every aging unit has an open proposal or approved action in progress.'}
                </p>
            </div>

            <div className="mt-6 flex w-full flex-wrap items-center justify-between gap-3">
                <Link
                    to="/actions"
                    search={{ tab: count ? 'needs_action' : 'all' }}
                    className="inline-flex min-h-10 items-center gap-2 rounded-xl bg-[#d6f6a9] px-4.5 py-2.5 text-sm font-semibold text-[#10382e] shadow-sm transition-all hover:bg-[#e8ffca] focus-visible:outline-white active:scale-[0.99]"
                >
                    {count ? 'Start reviewing' : 'Open action queue'}{' '}
                    <ArrowRight className="size-4" aria-hidden />
                </Link>

                <div className="flex flex-wrap items-center gap-2 text-xs text-[#d3f2e8]">
                    {workedAging > 0 && (
                        <span className="rounded-lg bg-black/20 px-2.5 py-1 backdrop-blur-xs">
                            <strong className="text-white">{workedAging}</strong> already in progress
                        </span>
                    )}
                    {summary.agingDailyHoldingCost > 0 && (
                        <span className="inline-flex items-center gap-1 rounded-lg bg-black/20 px-2.5 py-1 backdrop-blur-xs">
                            <Flame className="size-3.5 text-[#ffd18c]" aria-hidden />
                            <strong className="tabular text-white">
                                {formatCurrency(summary.agingDailyHoldingCost)}
                            </strong>
                            /day aging cost
                        </span>
                    )}
                </div>
            </div>
        </section>
    );
}
