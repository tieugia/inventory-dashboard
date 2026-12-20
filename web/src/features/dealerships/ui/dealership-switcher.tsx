import { Building2, Clock, Percent } from 'lucide-react';
import { useActiveDealership } from '@/features/dealerships/api/dealership.queries';
import { formatPercent } from '@/shared/lib/format';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/shared/ui/select';
import { Skeleton } from '@/shared/ui/skeleton';

export function DealershipSwitcher() {
    const { dealerships, activeDealership, isLoading, selectDealership } = useActiveDealership();

    if (isLoading) {
        return <Skeleton className="h-9 w-56 rounded-lg" />;
    }

    if (!activeDealership) {
        return null;
    }

    return (
        <Select
            value={String(activeDealership.id)}
            onValueChange={(value) => selectDealership(Number(value))}
        >
            <SelectTrigger className="w-full max-w-52 min-w-0 sm:w-52" aria-label="Select dealership">
                <div className="flex min-w-0 items-center gap-2">
                    <Building2 className="size-4 shrink-0 text-primary" aria-hidden="true" />
                    <SelectValue>{activeDealership.name}</SelectValue>
                </div>
            </SelectTrigger>
            <SelectContent>
                {dealerships.map((dealer) => (
                    <SelectItem key={dealer.id} value={String(dealer.id)}>
                        <div className="flex flex-col gap-0.5 py-0.5">
                            <span className="font-medium text-foreground">{dealer.name}</span>
                            <span className="flex items-center gap-2 text-[11px] text-muted-foreground">
                                <span className="inline-flex items-center gap-1">
                                    <Clock className="size-3" />
                                    &gt;{dealer.agingThresholdDays}d
                                </span>
                                <span className="inline-flex items-center gap-1">
                                    <Percent className="size-3" />
                                    {formatPercent(dealer.floorplanRate, 1)} APR
                                </span>
                                <span className="truncate">
                                    {dealer.timeZone.split('/').pop()?.replace(/_/g, ' ')}
                                </span>
                            </span>
                        </div>
                    </SelectItem>
                ))}
            </SelectContent>
        </Select>
    );
}
