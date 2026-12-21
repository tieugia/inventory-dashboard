import { CarFront } from 'lucide-react';
import type {
    PagedVehiclesDto,
    VehicleSort,
    VehicleSummaryDto,
} from '@/features/inventory/model/inventory.schemas';
import { SortableHeader } from '@/features/inventory/ui/vehicle-table-header';
import { VehicleTablePagination } from '@/features/inventory/ui/vehicle-table-pagination';
import { VehicleTableRow } from '@/features/inventory/ui/vehicle-table-row';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/empty-state';
import { Skeleton } from '@/shared/ui/skeleton';

interface VehicleTableProps {
    data?: PagedVehiclesDto;
    isLoading: boolean;
    isFetching?: boolean;
    sort?: VehicleSort;
    onSortChange?: (nextSort: VehicleSort) => void;
    onPageChange?: (nextPage: number) => void;
    onPageSizeChange?: (nextPageSize: number) => void;
    onSelectVehicle: (vehicle: VehicleSummaryDto) => void;
    onResetFilters?: () => void;
    showPagination?: boolean;
    emptyTitle?: string;
    emptyDescription?: string;
}

export function VehicleTable({
    data,
    isLoading,
    isFetching = false,
    sort,
    onSortChange,
    onPageChange,
    onPageSizeChange,
    onSelectVehicle,
    onResetFilters,
    showPagination = true,
    emptyTitle = 'No vehicles match your filters',
    emptyDescription = 'Try widening your age range or clearing search criteria.',
}: VehicleTableProps) {
    if (isLoading) {
        return (
            <div className="overflow-hidden rounded-2xl border border-border bg-surface shadow-card">
                <div className="space-y-3 p-4">
                    {Array.from({ length: 8 }).map((_, index) => (
                        <div key={index} className="flex items-center gap-4">
                            <Skeleton className="h-7 w-10 rounded-lg" />
                            <div className="flex-1 space-y-1.5">
                                <Skeleton className="h-4 w-48" />
                                <Skeleton className="h-3 w-36" />
                            </div>
                            <Skeleton className="h-4 w-16" />
                            <Skeleton className="h-4 w-20" />
                            <Skeleton className="h-6 w-24 rounded-full" />
                        </div>
                    ))}
                </div>
            </div>
        );
    }

    const items = data?.items ?? [];

    if (items.length === 0) {
        return (
            <EmptyState
                icon={<CarFront className="size-5" />}
                title={emptyTitle}
                description={emptyDescription}
                action={
                    onResetFilters && (
                        <Button variant="secondary" size="sm" onClick={onResetFilters}>
                            Clear filters
                        </Button>
                    )
                }
            />
        );
    }

    const page = data?.page ?? 1;
    const pageSize = data?.pageSize ?? 25;
    const totalItems = data?.totalItems ?? items.length;
    const totalPages = Math.max(1, data?.totalPages ?? 1);

    return (
        <div className="overflow-hidden rounded-2xl border border-border bg-surface shadow-card">
            <div className="relative overflow-x-auto">
                {isFetching && (
                    <div className="absolute inset-x-0 top-0 h-0.5 overflow-hidden bg-primary/15">
                        <div className="h-full w-1/3 animate-pulse bg-primary" />
                    </div>
                )}
                <table className="w-full min-w-[840px] border-collapse text-left text-sm">
                    <thead>
                        <tr className="border-b border-border bg-surface-muted/55">
                            <SortableHeader
                                field="priority"
                                currentSort={sort}
                                onSortChange={onSortChange}
                                helpText="Urgency score from 0 to 100 for aging vehicles. Higher means the vehicle needs attention sooner. Stock that is not aging scores 0."
                            >
                                Priority
                            </SortableHeader>
                            <SortableHeader field="make" currentSort={sort} onSortChange={onSortChange}>
                                Vehicle
                            </SortableHeader>
                            <SortableHeader
                                field="age"
                                currentSort={sort}
                                onSortChange={onSortChange}
                                align="right"
                            >
                                Days in stock
                            </SortableHeader>
                            <SortableHeader
                                field="holdingCost"
                                currentSort={sort}
                                onSortChange={onSortChange}
                                align="right"
                                helpText="Floorplan interest paid since this vehicle arrived, and below it what one more day costs: interest plus estimated price erosion."
                            >
                                Holding cost
                            </SortableHeader>
                            <SortableHeader
                                field="listPrice"
                                currentSort={sort}
                                onSortChange={onSortChange}
                                align="right"
                                helpText="Current list price, purchase cost and gross margin. Net left is the gross margin minus the floorplan interest already paid, estimated at list price."
                            >
                                Price &amp; margin
                            </SortableHeader>
                            <th className="px-4 py-3 text-[11px] font-semibold tracking-wider text-muted-foreground uppercase">
                                Action status
                            </th>
                            <th className="w-10 px-2 py-3" aria-label="Inspect vehicle" />
                        </tr>
                    </thead>
                    <tbody className="divide-y divide-border/80">
                        {items.map((vehicle) => (
                            <VehicleTableRow key={vehicle.id} vehicle={vehicle} onSelect={onSelectVehicle} />
                        ))}
                    </tbody>
                </table>
            </div>

            {showPagination && (
                <VehicleTablePagination
                    page={page}
                    pageSize={pageSize}
                    totalItems={totalItems}
                    totalPages={totalPages}
                    onPageChange={onPageChange}
                    onPageSizeChange={onPageSizeChange}
                />
            )}
        </div>
    );
}
