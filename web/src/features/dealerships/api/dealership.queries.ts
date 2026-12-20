import { useQuery } from '@tanstack/react-query';
import { useEffect } from 'react';
import { listDealerships } from '@/features/dealerships/api/dealership.api';
import { CACHE_TIMES } from '@/shared/api/cache-times';
import { queryKeys } from '@/shared/api/query-keys';
import { useDealershipSelection } from '@/shared/state/dealership-context';

export function useDealershipsQuery() {
    return useQuery({
        queryKey: queryKeys.dealerships.all,
        queryFn: ({ signal }) => listDealerships(signal),
        staleTime: CACHE_TIMES.referenceDataStale,
    });
}

export function useActiveDealership() {
    const query = useDealershipsQuery();
    const { selectedDealershipId, setSelectedDealershipId } = useDealershipSelection();

    const dealerships = query.data ?? [];
    const activeDealership =
        dealerships.find((dealer) => dealer.id === selectedDealershipId) ?? dealerships[0] ?? null;

    useEffect(() => {
        if (!activeDealership) return;
        if (selectedDealershipId !== activeDealership.id) {
            setSelectedDealershipId(activeDealership.id);
        }
    }, [activeDealership, selectedDealershipId, setSelectedDealershipId]);

    return {
        ...query,
        dealerships,
        activeDealership,
        selectDealership: setSelectedDealershipId,
    };
}
