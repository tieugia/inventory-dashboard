import { useCallback, useState } from 'react';
import { createFileRoute } from '@tanstack/react-router';
import { Building2 } from 'lucide-react';
import { useActiveDealership } from '@/features/dealerships/api/dealership.queries';
import { useInventorySummaryQuery, useVehiclesQuery } from '@/features/inventory/api/inventory.queries';
import {
    VehicleSearchParamsSchema,
    type NormalizedVehicleSearchParams,
    type VehicleSummaryDto,
} from '@/features/inventory/model/inventory.schemas';
import { VehicleDetailSheet } from '@/features/inventory/ui/vehicle-detail-sheet';
import { VehicleFilters } from '@/features/inventory/ui/vehicle-filters';
import { VehicleTable } from '@/features/inventory/ui/vehicle-table';
import { formatNumber } from '@/shared/lib/format';
import { Badge } from '@/shared/ui/badge';
import { ErrorBanner } from '@/shared/ui/error-banner';

export const Route = createFileRoute('/inventory')({
    validateSearch: (search) => VehicleSearchParamsSchema.parse(search),
    component: InventoryPage,
});

function InventoryPage() {
    const search = Route.useSearch();
    const navigate = Route.useNavigate();
    const [selectedVehicleId, setSelectedVehicleId] = useState<number | null>(null);

    const { activeDealership, isLoading: dealersLoading } = useActiveDealership();
    const vehiclesQuery = useVehiclesQuery(activeDealership?.id ?? null, search);
    const summaryQuery = useInventorySummaryQuery(activeDealership?.id ?? null);

    const updateSearch = useCallback(
        (patch: Partial<NormalizedVehicleSearchParams>) => {
            void navigate({
                search: (prev) => ({
                    ...prev,
                    ...patch,
                }),
                replace: true,
            });
        },
        [navigate],
    );

    const resetFilters = useCallback(() => {
        void navigate({
            search: {
                status: 'in_stock',
                sort: '-age',
                page: 1,
                pageSize: search.pageSize ?? 25,
            },
            replace: true,
        });
    }, [navigate, search.pageSize]);

    return (
        <div className="space-y-5">
            <div className="flex flex-col gap-2 sm:flex-row sm:items-end sm:justify-between">
                <div>
                    <div className="flex flex-wrap items-center gap-2.5">
                        <h1 className="text-[28px] leading-tight font-bold tracking-tight text-foreground">
                            Vehicle inventory
                        </h1>
                        {vehiclesQuery.data && (
                            <Badge variant="primary" className="tabular font-mono text-xs">
                                {formatNumber(vehiclesQuery.data.totalItems)} units
                            </Badge>
                        )}
                        {activeDealership && (
                            <span className="inline-flex items-center gap-1 rounded-full border border-border bg-surface px-2.5 py-0.5 text-xs text-muted-foreground">
                                <Building2 className="size-3 text-primary" aria-hidden />
                                {activeDealership.name}
                            </span>
                        )}
                    </div>
                    <p className="mt-1 text-sm text-muted-foreground">
                        Search by make, model, or days in stock. Click any vehicle row to inspect its priority
                        score, recommendation, and action history.
                    </p>
                </div>
            </div>

            <VehicleFilters
                params={search}
                stockByModel={summaryQuery.data?.stockByModel}
                approachingAging={summaryQuery.data?.approachingAging}
                onChange={updateSearch}
                onReset={resetFilters}
            />

            {vehiclesQuery.error ? (
                <ErrorBanner error={vehiclesQuery.error} onRetry={() => vehiclesQuery.refetch()} />
            ) : (
                <VehicleTable
                    data={vehiclesQuery.data}
                    isLoading={dealersLoading || vehiclesQuery.isLoading}
                    isFetching={vehiclesQuery.isFetching}
                    sort={search.sort}
                    onSortChange={(nextSort) => updateSearch({ sort: nextSort, page: 1 })}
                    onPageChange={(nextPage) => updateSearch({ page: nextPage })}
                    onPageSizeChange={(nextPageSize) => updateSearch({ pageSize: nextPageSize, page: 1 })}
                    onSelectVehicle={(vehicle: VehicleSummaryDto) => setSelectedVehicleId(vehicle.id)}
                    onResetFilters={resetFilters}
                />
            )}

            <VehicleDetailSheet vehicleId={selectedVehicleId} onClose={() => setSelectedVehicleId(null)} />
        </div>
    );
}
