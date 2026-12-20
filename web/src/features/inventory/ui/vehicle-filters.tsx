import { useEffect, useState } from 'react';
import { Flame, RotateCcw, Search, SlidersHorizontal, Sparkles } from 'lucide-react';
import { AGE_BUCKETS, VEHICLE_SORT_OPTIONS } from '@/features/inventory/model/inventory.constants';
import type {
    AgeBucket,
    NormalizedVehicleSearchParams,
    VehicleSort,
    VehicleStatusFilter,
} from '@/features/inventory/model/inventory.schemas';
import { cn } from '@/shared/lib/cn';
import { Badge } from '@/shared/ui/badge';
import { Button } from '@/shared/ui/button';
import { HelpTip } from '@/shared/ui/help-tip';
import { Input } from '@/shared/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/shared/ui/select';
import { Switch } from '@/shared/ui/switch';
import { Tabs, TabsList, TabsTrigger } from '@/shared/ui/tabs';
import { SimpleTooltip } from '@/shared/ui/tooltip';

interface VehicleFiltersProps {
    params: NormalizedVehicleSearchParams;
    onChange: (patch: Partial<NormalizedVehicleSearchParams>) => void;
    onReset: () => void;
}

export function VehicleFilters({ params, onChange, onReset }: VehicleFiltersProps) {
    const [makeInput, setMakeInput] = useState(params.make ?? '');
    const [modelInput, setModelInput] = useState(params.model ?? '');
    const [syncedMake, setSyncedMake] = useState(params.make);
    const [syncedModel, setSyncedModel] = useState(params.model);

    if (syncedMake !== params.make) {
        setSyncedMake(params.make);
        setMakeInput(params.make ?? '');
    }

    if (syncedModel !== params.model) {
        setSyncedModel(params.model);
        setModelInput(params.model ?? '');
    }

    useEffect(() => {
        const timer = window.setTimeout(() => {
            const normalizedMake = makeInput.trim() || undefined;
            if (normalizedMake !== (params.make || undefined)) {
                onChange({ make: normalizedMake, page: 1 });
            }
        }, 250);
        return () => window.clearTimeout(timer);
    }, [makeInput, params.make, onChange]);

    useEffect(() => {
        const timer = window.setTimeout(() => {
            const normalizedModel = modelInput.trim() || undefined;
            if (normalizedModel !== (params.model || undefined)) {
                onChange({ model: normalizedModel, page: 1 });
            }
        }, 250);
        return () => window.clearTimeout(timer);
    }, [modelInput, params.model, onChange]);

    const status = params.status ?? 'in_stock';
    const ageFiltersDisabled = status !== 'in_stock';

    const activeFilterCount = [
        params.make,
        params.model,
        status !== 'in_stock' ? status : undefined,
        !ageFiltersDisabled ? params.ageBucket : undefined,
        !ageFiltersDisabled && params.aging !== undefined ? params.aging : undefined,
        !ageFiltersDisabled && params.minAge !== undefined ? params.minAge : undefined,
        !ageFiltersDisabled && params.maxAge !== undefined ? params.maxAge : undefined,
    ].filter((value) => value !== undefined && value !== '').length;

    const handleStatusChange = (nextStatus: string) => {
        const parsed = nextStatus as VehicleStatusFilter;
        if (parsed !== 'in_stock') {
            // Clear age filters when switching away from in-stock so URL and API stay valid.
            onChange({
                status: parsed,
                ageBucket: undefined,
                aging: undefined,
                minAge: undefined,
                maxAge: undefined,
                page: 1,
            });
        } else {
            onChange({ status: parsed, page: 1 });
        }
    };

    const toggleBucket = (bucket: AgeBucket) => {
        onChange({
            ageBucket: params.ageBucket === bucket ? undefined : bucket,
            page: 1,
        });
    };

    const isAgingPreset = status === 'in_stock' && params.aging === true && !params.ageBucket;
    const isUrgentPreset = status === 'in_stock' && params.sort === '-priority' && !params.aging;
    const isWatchPreset = status === 'in_stock' && params.ageBucket === '61-90' && !params.aging;
    const isAllInStockPreset =
        status === 'in_stock' &&
        !params.aging &&
        !params.ageBucket &&
        params.minAge === undefined &&
        params.maxAge === undefined &&
        !params.make &&
        !params.model &&
        params.sort === '-age';

    return (
        <div className="space-y-3.5 rounded-2xl border border-border bg-surface p-4 shadow-card sm:p-5">
            {/* Beginner-friendly quick presets */}
            <div className="flex flex-wrap items-center justify-between gap-2 border-b border-border/70 pb-3">
                <div className="flex flex-wrap items-center gap-1.5" role="group" aria-label="Quick views">
                    <span className="mr-1 text-xs font-semibold text-muted-foreground">Quick views:</span>
                    <button
                        type="button"
                        onClick={onReset}
                        className={cn(
                            'inline-flex items-center gap-1.5 rounded-full border px-3 py-1 text-xs font-medium transition-all',
                            isAllInStockPreset
                                ? 'border-primary/30 bg-primary-soft text-primary'
                                : 'border-border bg-surface-muted/50 text-muted-foreground hover:border-border-strong hover:text-foreground',
                        )}
                    >
                        All in stock
                    </button>
                    <button
                        type="button"
                        onClick={() =>
                            onChange({
                                status: 'in_stock',
                                aging: true,
                                ageBucket: undefined,
                                minAge: undefined,
                                maxAge: undefined,
                                sort: '-priority',
                                page: 1,
                            })
                        }
                        className={cn(
                            'inline-flex items-center gap-1.5 rounded-full border px-3 py-1 text-xs font-medium transition-all',
                            isAgingPreset
                                ? 'border-critical-border bg-critical-soft text-critical'
                                : 'border-border bg-surface-muted/50 text-muted-foreground hover:border-border-strong hover:text-foreground',
                        )}
                    >
                        <Flame className="size-3" aria-hidden="true" />
                        Aging stock
                    </button>
                    <button
                        type="button"
                        onClick={() =>
                            onChange({
                                status: 'in_stock',
                                aging: undefined,
                                ageBucket: undefined,
                                sort: '-priority',
                                page: 1,
                            })
                        }
                        className={cn(
                            'inline-flex items-center gap-1.5 rounded-full border px-3 py-1 text-xs font-medium transition-all',
                            isUrgentPreset
                                ? 'border-primary/30 bg-primary-soft text-primary'
                                : 'border-border bg-surface-muted/50 text-muted-foreground hover:border-border-strong hover:text-foreground',
                        )}
                    >
                        <Sparkles className="size-3" aria-hidden="true" />
                        Highest priority
                    </button>
                    <button
                        type="button"
                        onClick={() =>
                            onChange({
                                status: 'in_stock',
                                aging: undefined,
                                ageBucket: '61-90',
                                minAge: undefined,
                                maxAge: undefined,
                                sort: '-age',
                                page: 1,
                            })
                        }
                        className={cn(
                            'inline-flex items-center gap-1.5 rounded-full border px-3 py-1 text-xs font-medium transition-all',
                            isWatchPreset
                                ? 'border-warning-border bg-warning-soft text-warning'
                                : 'border-border bg-surface-muted/50 text-muted-foreground hover:border-border-strong hover:text-foreground',
                        )}
                    >
                        Watch list (61–90d)
                    </button>
                </div>

                {activeFilterCount > 0 && (
                    <Button variant="ghost" size="xs" onClick={onReset}>
                        <RotateCcw className="size-3" />
                        Reset filters
                        <Badge variant="primary" className="ml-0.5 px-1.5 py-0 text-[10px]">
                            {activeFilterCount}
                        </Badge>
                    </Button>
                )}
            </div>

            {/* Primary search & sort row */}
            <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
                <div className="flex flex-1 flex-wrap items-center gap-2.5">
                    <Tabs value={status} onValueChange={handleStatusChange}>
                        <TabsList aria-label="Vehicle status">
                            <TabsTrigger value="in_stock">In stock</TabsTrigger>
                            <TabsTrigger value="sold">Sold</TabsTrigger>
                            <TabsTrigger value="all">All</TabsTrigger>
                        </TabsList>
                    </Tabs>

                    <div className="w-full sm:w-44">
                        <Input
                            aria-label="Filter by make"
                            placeholder="Make (e.g. Toyota)"
                            value={makeInput}
                            onChange={(event) => setMakeInput(event.target.value)}
                            leftIcon={<Search className="size-3.5" />}
                        />
                    </div>

                    <div className="w-full sm:w-44">
                        <Input
                            aria-label="Filter by model"
                            placeholder="Model (e.g. RAV4)"
                            value={modelInput}
                            onChange={(event) => setModelInput(event.target.value)}
                            leftIcon={<Search className="size-3.5" />}
                        />
                    </div>
                </div>

                <div className="flex flex-wrap items-center gap-2.5">
                    <Select
                        value={params.sort ?? '-age'}
                        onValueChange={(value) => onChange({ sort: value as VehicleSort, page: 1 })}
                    >
                        <SelectTrigger className="w-56" aria-label="Sort vehicles">
                            <div className="flex items-center gap-2">
                                <SlidersHorizontal className="size-3.5 shrink-0 text-muted-foreground" />
                                <SelectValue />
                            </div>
                        </SelectTrigger>
                        <SelectContent>
                            {VEHICLE_SORT_OPTIONS.map((option) => (
                                <SelectItem key={option.value} value={option.value}>
                                    {option.label}
                                </SelectItem>
                            ))}
                        </SelectContent>
                    </Select>
                </div>
            </div>

            {/* Age filter controls */}
            <SimpleTooltip
                content={ageFiltersDisabled ? 'Age filters apply to in-stock vehicles only.' : undefined}
            >
                <div
                    className={cn(
                        'flex flex-wrap items-center gap-3 border-t border-border/70 pt-3',
                        ageFiltersDisabled && 'opacity-55',
                    )}
                >
                    <div
                        className="flex flex-wrap items-center gap-1.5"
                        role="group"
                        aria-label="Age buckets"
                    >
                        <span className="mr-1 text-xs font-medium text-muted-foreground">Days on lot:</span>
                        {AGE_BUCKETS.map((item) => {
                            const selected = !ageFiltersDisabled && params.ageBucket === item.bucket;
                            return (
                                <button
                                    key={item.bucket}
                                    type="button"
                                    disabled={ageFiltersDisabled}
                                    aria-pressed={selected}
                                    title={item.description}
                                    onClick={() => toggleBucket(item.bucket)}
                                    className={cn(
                                        'rounded-full border px-2.5 py-1 text-[11px] font-medium transition-all disabled:pointer-events-none',
                                        selected
                                            ? item.pillClass
                                            : 'border-border bg-surface-muted/60 text-muted-foreground hover:border-border-strong hover:text-foreground',
                                    )}
                                >
                                    {item.bucket}d
                                </button>
                            );
                        })}
                    </div>

                    <div className="flex items-center gap-2 border-l border-border pl-3">
                        <Switch
                            id="aging-only-switch"
                            checked={!ageFiltersDisabled && params.aging === true}
                            disabled={ageFiltersDisabled}
                            onCheckedChange={(checked) =>
                                onChange({ aging: checked ? true : undefined, page: 1 })
                            }
                        />
                        <label
                            htmlFor="aging-only-switch"
                            className={cn(
                                'flex items-center gap-1 text-xs font-medium',
                                ageFiltersDisabled
                                    ? 'cursor-not-allowed text-muted-foreground'
                                    : 'cursor-pointer text-foreground',
                            )}
                        >
                            Aging only
                        </label>
                        <HelpTip
                            label="About aging only filter"
                            text="Show only vehicles held past this dealership's aging threshold."
                        />
                    </div>

                    <div className="flex items-center gap-1.5 border-l border-border pl-3">
                        <span className="hidden text-xs text-muted-foreground sm:inline">Custom:</span>
                        <Input
                            type="number"
                            min="0"
                            aria-label="Minimum age in days"
                            placeholder="Min d"
                            disabled={ageFiltersDisabled}
                            value={ageFiltersDisabled ? '' : (params.minAge ?? '')}
                            onChange={(event) => {
                                const raw = event.target.value;
                                onChange({
                                    minAge: raw === '' ? undefined : Math.max(0, Number(raw)),
                                    page: 1,
                                });
                            }}
                            className="tabular h-8 w-20 text-xs"
                        />
                        <span className="text-xs text-muted-foreground">–</span>
                        <Input
                            type="number"
                            min="0"
                            aria-label="Maximum age in days"
                            placeholder="Max d"
                            disabled={ageFiltersDisabled}
                            value={ageFiltersDisabled ? '' : (params.maxAge ?? '')}
                            onChange={(event) => {
                                const raw = event.target.value;
                                onChange({
                                    maxAge: raw === '' ? undefined : Math.max(0, Number(raw)),
                                    page: 1,
                                });
                            }}
                            className="tabular h-8 w-20 text-xs"
                        />
                    </div>
                </div>
            </SimpleTooltip>
        </div>
    );
}
