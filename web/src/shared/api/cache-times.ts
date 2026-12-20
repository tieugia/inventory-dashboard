const SECOND = 1000;
const MINUTE = 60 * SECOND;

export const CACHE_TIMES = {
    defaultStale: 30 * SECOND,
    referenceDataStale: 5 * MINUTE,
    garbageCollect: 5 * MINUTE,
} as const;
