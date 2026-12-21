export const queryKeys = {
    dealerships: {
        all: ['dealerships'] as const,
        detail: (dealershipId: number) => ['dealerships', dealershipId] as const,
    },
    inventory: {
        all: ['inventory'] as const,
        actionQueue: (dealershipId: number, stage: string, page: number) =>
            ['inventory', 'action-queue', dealershipId, stage, page] as const,
        summary: (dealershipId: number) => ['inventory', 'summary', dealershipId] as const,
        vehicles: (dealershipId: number, params: Record<string, unknown>) =>
            ['inventory', 'vehicles', dealershipId, params] as const,
        vehicleDetail: (vehicleId: number) => ['inventory', 'vehicle-detail', vehicleId] as const,
    },
    actions: {
        all: ['actions'] as const,
        byVehicle: (vehicleId: number) => ['actions', 'vehicle', vehicleId] as const,
        detail: (actionId: number) => ['actions', 'detail', actionId] as const,
        events: (actionId: number) => ['actions', 'events', actionId] as const,
    },
} as const;
