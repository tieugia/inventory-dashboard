import { Calendar, Flame, Gauge, TrendingUp, type LucideIcon } from 'lucide-react';
import type { ReactNode } from 'react';
import type { VehicleDetailDto } from '@/features/inventory/model/inventory.schemas';
import { cn } from '@/shared/lib/cn';
import { formatCurrency, formatDate } from '@/shared/lib/format';
import { HelpTip } from '@/shared/ui/help-tip';

interface MetricTileProps {
    icon: LucideIcon;
    label: string;
    helpText: string;
    value: ReactNode;
    valueClassName?: string;
    caption: ReactNode;
    captionClassName?: string;
}

function MetricTile({
    icon: Icon,
    label,
    helpText,
    value,
    valueClassName = 'tabular text-base text-foreground',
    caption,
    captionClassName,
}: MetricTileProps) {
    return (
        <div className="rounded-xl border border-border bg-surface-muted/40 p-3">
            <div className="flex items-center justify-between gap-1 text-[11px] text-muted-foreground">
                <span className="flex items-center gap-1">
                    <Icon className="size-3.5" aria-hidden="true" />
                    {label}
                </span>
                <HelpTip label={`About ${label.toLowerCase()}`} text={helpText} />
            </div>
            <p className={cn('mt-1.5 font-bold', valueClassName)}>{value}</p>
            <p className={cn('text-[10px] text-muted-foreground', captionClassName)}>{caption}</p>
        </div>
    );
}

export function VehicleMetricTiles({ detail }: { detail: VehicleDetailDto }) {
    return (
        <div className="grid grid-cols-2 gap-3 sm:grid-cols-4">
            <MetricTile
                icon={TrendingUp}
                label="Gross margin"
                helpText="Current list price minus what the dealership paid for this vehicle."
                value={formatCurrency(detail.grossMargin)}
                valueClassName={cn(
                    'tabular text-base',
                    detail.grossMargin <= 0 ? 'text-critical' : 'text-foreground',
                )}
                caption={`List ${formatCurrency(detail.vehicle.listPrice)}`}
                captionClassName="tabular"
            />
            <MetricTile
                icon={Flame}
                label="Holding cost"
                helpText="Floorplan financing interest already paid while this car sits unsold."
                value={formatCurrency(detail.vehicle.holdingCost)}
                caption={`${formatCurrency(detail.dailyHoldingCost, { decimals: 2 })}/day`}
                captionClassName="tabular"
            />
            <MetricTile
                icon={Gauge}
                label="Days supply"
                helpText="Estimated days to sell current stock of this model based on recent 90-day sales."
                value={detail.modelDaysSupply === null ? 'No sales' : `${detail.modelDaysSupply.toFixed(0)}d`}
                caption="90d model pace"
            />
            <MetricTile
                icon={Calendar}
                label="Stocked on"
                helpText={`Date this vehicle arrived. Units over ${detail.agingThresholdDays} days are marked as aging.`}
                value={formatDate(detail.vehicle.stockedOn)}
                valueClassName="text-sm text-foreground"
                caption={`Aging >${detail.agingThresholdDays}d`}
            />
        </div>
    );
}
