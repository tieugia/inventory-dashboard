import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from 'react';
import { getStoredValue, setStoredValue } from '@/shared/lib/storage';

const STORAGE_KEY = 'inventory.dealershipId';

interface DealershipContextValue {
    selectedDealershipId: number | null;
    setSelectedDealershipId: (id: number) => void;
}

const DealershipContext = createContext<DealershipContextValue | null>(null);

export function DealershipProvider({ children }: { children: ReactNode }) {
    const [selectedDealershipId, setSelectedIdState] = useState<number | null>(() => {
        const saved = getStoredValue<number | null>(STORAGE_KEY, null);
        return typeof saved === 'number' && Number.isInteger(saved) && saved > 0 ? saved : null;
    });

    const setSelectedDealershipId = useCallback((id: number) => {
        setSelectedIdState(id);
        setStoredValue(STORAGE_KEY, id);
    }, []);

    const value = useMemo(
        () => ({ selectedDealershipId, setSelectedDealershipId }),
        [selectedDealershipId, setSelectedDealershipId],
    );
    return <DealershipContext.Provider value={value}>{children}</DealershipContext.Provider>;
}

export function useDealershipSelection(): DealershipContextValue {
    const ctx = useContext(DealershipContext);
    if (!ctx) {
        throw new Error('useDealershipSelection must be used within a DealershipProvider.');
    }
    return ctx;
}
