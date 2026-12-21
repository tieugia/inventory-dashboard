import { Check, ChevronRight, Copy } from 'lucide-react';
import { useState } from 'react';
import { toast } from 'sonner';
import { ACTION_TYPE_META } from '@/features/actions/model/action.constants';
import { ActionStatusBadge } from '@/features/actions/ui/action-status-badge';
import type { VehicleSummaryDto } from '@/features/inventory/model/inventory.schemas';
import { PriorityBadge } from '@/features/inventory/ui/priority-badge';
import { cn } from '@/shared/lib/cn';
import { formatCurrency, formatDate, formatDays } from '@/shared/lib/format';
import { Badge } from '@/shared/ui/badge';

interface VehicleTableRowProps {
    vehicle: VehicleSummaryDto;
    onSelect: (vehicle: VehicleSummaryDto) => void;
}

function VinCopyButton({ vin }: { vin: string }) {
    const [copied, setCopied] = useState(false);

    const handleCopy = async (event: React.MouseEvent) => {
        event.stopPropagation();
        try {
            await navigator.clipboard.writeText(vin);
            setCopied(true);
            toast.success('VIN copied', { description: vin });
            window.setTimeout(() => setCopied(false), 1500);
        } catch {
            toast.error('Could not copy VIN');
        }
    };

    return (
        <button
            type="button"
            onClick={handleCopy}
            title="Copy VIN"
            className="inline-flex w-fit items-center gap-1 rounded px-1 py-0.5 font-mono text-[11px] text-muted-foreground transition-colors hover:bg-surface-muted hover:text-foreground"
        >
            <span>{vin}</span>
            {copied ? (
                <Check className="size-3 text-healthy" aria-hidden="true" />
            ) : (
                <Copy className="size-3 opacity-60" aria-hidden="true" />
            )}
        </button>
    );
}

export function VehicleTableRow({ vehicle, onSelect }: VehicleTableRowProps) {
    const grossMargin = vehicle.listPrice - vehicle.costPrice;
    const isInStock = vehicle.status === 'in_stock';

    return (
        <tr
            onClick={() => onSelect(vehicle)}
            className={cn(
                'group cursor-pointer transition-colors hover:bg-surface-muted/65',
                vehicle.isAging &&
                    vehicle.status === 'in_stock' &&
                    'bg-critical-soft/15 hover:bg-critical-soft/30',
            )}
        >
            <td className="px-4 py-3.5 align-middle">
                <PriorityBadge score={vehicle.priorityScore} showTier />
            </td>
            <td className="px-4 py-3.5 align-middle">
                <div className="flex flex-col gap-0.5">
                    <div className="flex flex-wrap items-center gap-1.5">
                        <span className="font-semibold text-foreground transition-colors group-hover:text-primary">
                            {vehicle.make} {vehicle.model}
                        </span>
                        {vehicle.trim && (
                            <span className="text-xs text-muted-foreground">{vehicle.trim}</span>
                        )}
                        <span className="rounded-md bg-surface-muted px-1.5 py-0.5 font-mono text-[10px] font-medium text-muted-foreground">
                            {vehicle.year}
                        </span>
                    </div>
                    <VinCopyButton vin={vehicle.vin} />
                </div>
            </td>
            <td className="tabular px-4 py-3.5 text-right align-middle">
                {vehicle.status !== 'in_stock' ? (
                    <div className="flex flex-col items-end gap-0.5">
                        {vehicle.status === 'sold' ? (
                            <Badge variant="healthy">Sold</Badge>
                        ) : (
                            <Badge variant="neutral">Wholesaled</Badge>
                        )}
                        <span className="text-[11px] text-muted-foreground">
                            {formatDate(vehicle.soldOn)}
                        </span>
                    </div>
                ) : (
                    <div className="flex flex-col items-end gap-0.5">
                        <span
                            className={cn(
                                'font-semibold',
                                vehicle.isAging ? 'text-critical' : 'text-foreground',
                            )}
                        >
                            {formatDays(vehicle.ageDays)}
                        </span>
                        {vehicle.isAging ? (
                            <Badge variant="critical" className="px-1.5 py-0 text-[10px]">
                                Aging
                            </Badge>
                        ) : (
                            <span className="text-[11px] text-muted-foreground">
                                {vehicle.ageBucket}d band
                            </span>
                        )}
                    </div>
                )}
            </td>
            <td className="tabular px-4 py-3.5 text-right align-middle">
                <div className="flex flex-col items-end gap-0.5">
                    <span className="font-semibold text-foreground">
                        {formatCurrency(vehicle.holdingCost)}
                    </span>
                    {isInStock && (
                        <span className="text-[11px] text-muted-foreground">
                            +{formatCurrency(vehicle.dailyHoldingCost, { decimals: 2 })}/day
                        </span>
                    )}
                </div>
            </td>
            <td className="tabular px-4 py-3.5 text-right align-middle">
                <div className="flex flex-col items-end gap-0.5">
                    <span className="font-semibold text-foreground">{formatCurrency(vehicle.listPrice)}</span>
                    <span className="text-[11px] text-muted-foreground">
                        Cost {formatCurrency(vehicle.costPrice)} ·{' '}
                        <span
                            className={cn('font-medium', grossMargin < 0 ? 'text-critical' : 'text-healthy')}
                        >
                            {grossMargin >= 0 ? '+' : ''}
                            {formatCurrency(grossMargin)}
                        </span>
                    </span>
                    {isInStock && (
                        <span className="text-[11px] text-muted-foreground">
                            Net left{' '}
                            <span
                                className={cn(
                                    'font-semibold',
                                    vehicle.netMargin <= 0 ? 'text-critical' : 'text-foreground',
                                )}
                            >
                                {formatCurrency(vehicle.netMargin)}
                            </span>
                        </span>
                    )}
                </div>
            </td>
            <td className="px-4 py-3.5 align-middle">
                {vehicle.openAction ? (
                    <div className="flex flex-col items-start gap-1">
                        <ActionStatusBadge status={vehicle.openAction.status} />
                        <span className="text-[11px] text-muted-foreground">
                            {ACTION_TYPE_META[vehicle.openAction.type].label}
                        </span>
                    </div>
                ) : vehicle.status !== 'in_stock' ? (
                    <span className="text-xs text-muted-foreground">Closed</span>
                ) : vehicle.isAging ? (
                    <Badge variant="warning" className="border-dashed">
                        Needs action
                    </Badge>
                ) : (
                    <span className="text-xs text-muted-foreground">On track</span>
                )}
            </td>
            <td className="px-2 py-3.5 text-right align-middle">
                <span className="inline-flex size-7 items-center justify-center rounded-lg text-muted-foreground/60 transition-all group-hover:translate-x-0.5 group-hover:bg-primary-soft group-hover:text-primary">
                    <ChevronRight className="size-4" aria-hidden="true" />
                </span>
            </td>
        </tr>
    );
}
