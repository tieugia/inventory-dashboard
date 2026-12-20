import { QueryClient } from '@tanstack/react-query';
import { CACHE_TIMES } from '@/shared/api/cache-times';
import { isApiError } from '@/shared/api/problem-details';

export function createQueryClient() {
    return new QueryClient({
        defaultOptions: {
            queries: {
                staleTime: CACHE_TIMES.defaultStale,
                gcTime: CACHE_TIMES.garbageCollect,
                refetchOnWindowFocus: false,
                retry: (failureCount, error) => {
                    if (isApiError(error) && error.status >= 400 && error.status < 500) {
                        return false;
                    }
                    return failureCount < 2;
                },
            },
            mutations: {
                retry: false,
            },
        },
    });
}

export const queryClient = createQueryClient();
