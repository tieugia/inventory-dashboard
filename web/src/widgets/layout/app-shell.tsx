import { useState, type ReactNode } from 'react';
import { Link } from '@tanstack/react-router';
import { BookOpen, Car, ClipboardCheck, LayoutDashboard } from 'lucide-react';
import { useActiveDealership } from '@/features/dealerships/api/dealership.queries';
import { DealershipSwitcher } from '@/features/dealerships/ui/dealership-switcher';
import { useInventorySummaryQuery } from '@/features/inventory/api/inventory.queries';
import { Button } from '@/shared/ui/button';
import { SimpleTooltip } from '@/shared/ui/tooltip';
import { ActorSwitcher } from '@/widgets/layout/actor-switcher';
import { QuickGuideDialog } from '@/widgets/layout/quick-guide-dialog';
import { ThemeToggle } from '@/widgets/layout/theme-toggle';

const navigation = [
    { to: '/', label: 'Overview', icon: LayoutDashboard },
    { to: '/inventory', label: 'Inventory', icon: Car },
    { to: '/actions', label: 'Action Queue', icon: ClipboardCheck },
] as const;

export function AppShell({ children }: { children: ReactNode }) {
    const [guideOpen, setGuideOpen] = useState(false);
    const { activeDealership } = useActiveDealership();
    const { data } = useInventorySummaryQuery(activeDealership?.id ?? null);
    const pending = data?.agingUnitsWithoutAction ?? 0;

    return (
        <div className="flex min-h-screen flex-col">
            <header className="glass-panel sticky top-0 z-30 border-b border-border/80">
                <div className="mx-auto flex max-w-[1376px] flex-wrap items-center justify-between gap-x-3 gap-y-1.5 px-4 py-2 sm:px-7 lg:py-0 xl:px-12">
                    <Link
                        to="/"
                        aria-label="Lotwise overview"
                        className="group flex h-12 items-center gap-2.5 lg:h-[68px]"
                    >
                        <img
                            src="/favicon.svg"
                            alt=""
                            className="size-8 transition-transform duration-200 group-hover:scale-105"
                        />
                        <div className="hidden flex-col sm:flex">
                            <span className="text-lg leading-none font-[var(--font-display)] font-bold tracking-tight text-foreground">
                                Lotwise
                            </span>
                            <span className="mt-0.5 text-[10px] font-medium text-muted-foreground">
                                Stock &amp; aging hub
                            </span>
                        </div>
                    </Link>

                    <nav
                        aria-label="Main navigation"
                        className="order-last flex w-full items-center justify-between gap-1 border-t border-border/60 pt-1.5 sm:justify-center sm:gap-2 lg:order-none lg:mr-auto lg:ml-8 lg:w-auto lg:border-t-0 lg:pt-0"
                    >
                        {navigation.map(({ to, label, icon: Icon }) => (
                            <Link
                                key={to}
                                to={to}
                                activeOptions={{ exact: true, includeSearch: false }}
                                className="flex flex-1 items-center justify-center gap-1.5 rounded-xl px-3 py-2 text-xs font-semibold text-muted-foreground transition-all hover:bg-surface-muted/80 hover:text-foreground aria-[current=page]:bg-primary-soft aria-[current=page]:text-primary sm:flex-none sm:gap-2 sm:px-3.5 sm:text-sm"
                            >
                                <Icon aria-hidden className="hidden size-4 min-[390px]:block" />
                                <span>{label}</span>
                                {to === '/actions' && pending > 0 && (
                                    <span
                                        title={`${pending} aging vehicles needing action`}
                                        className="tabular rounded-full bg-warning-soft px-1.5 py-0.5 text-[11px] leading-none font-bold text-warning ring-1 ring-warning-border"
                                    >
                                        {pending}
                                    </span>
                                )}
                            </Link>
                        ))}
                    </nav>

                    <div className="flex min-w-0 flex-1 items-center justify-end gap-1.5 sm:gap-2 lg:flex-none">
                        <DealershipSwitcher />
                        <SimpleTooltip content="How to use Lotwise & glossary">
                            <Button
                                variant="secondary"
                                size="md"
                                onClick={() => setGuideOpen(true)}
                                className="gap-1.5 px-2.5"
                                aria-label="Open quick guide"
                            >
                                <BookOpen className="size-4 text-primary" aria-hidden="true" />
                                <span className="hidden text-xs font-medium md:inline">Guide</span>
                            </Button>
                        </SimpleTooltip>
                        <ThemeToggle />
                        <ActorSwitcher />
                    </div>
                </div>
            </header>

            <main className="mx-auto w-full max-w-[1376px] flex-1 px-4 py-6 sm:px-7 lg:py-8 xl:px-12">
                {children}
            </main>

            <footer className="mx-auto flex w-full max-w-[1376px] flex-wrap items-center justify-between gap-2 border-t border-border/60 px-4 py-5 text-xs text-muted-foreground sm:px-7 xl:px-12">
                <div className="flex items-center gap-2">
                    <span className="font-medium text-foreground/80">Lotwise</span>
                    <span>·</span>
                    <span>Dealership aging inventory &amp; action workflow</span>
                </div>
                <div className="flex items-center gap-3">
                    <button
                        type="button"
                        onClick={() => setGuideOpen(true)}
                        className="font-medium text-primary hover:underline"
                    >
                        Quick guide
                    </button>
                    <span>·</span>
                    <a className="hover:underline" href="/swagger">
                        API documentation
                    </a>
                </div>
            </footer>

            <QuickGuideDialog
                open={guideOpen}
                onOpenChange={setGuideOpen}
                agingThresholdDays={activeDealership?.agingThresholdDays}
            />
        </div>
    );
}
