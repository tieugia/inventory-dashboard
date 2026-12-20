import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from 'react';
import { getStoredValue, setStoredValue } from '@/shared/lib/storage';

const STORAGE_KEY = 'inventory.actor';
export const ACTOR_MAX_LENGTH = 100;

export interface ActorPreset {
    id: string;
    role: string;
}

export const PRESET_ACTORS: readonly ActorPreset[] = [
    { id: 'lan.nguyen', role: 'Inventory Manager' },
    { id: 'minh.tran', role: 'General Manager' },
    { id: 'alex.chen', role: 'Pricing Analyst' },
    { id: 'sarah.patel', role: 'Used Vehicle Director' },
];

interface ActorContextValue {
    actor: string;
    setActor: (nextActor: string) => void;
}

const ActorContext = createContext<ActorContextValue | null>(null);

export function ActorProvider({ children }: { children: ReactNode }) {
    const [actor, setActorState] = useState<string>(() => {
        const saved = getStoredValue<string>(STORAGE_KEY, 'lan.nguyen').trim();
        return saved.length > 0 && saved.length <= ACTOR_MAX_LENGTH ? saved : 'lan.nguyen';
    });

    const setActor = useCallback((nextActor: string) => {
        const trimmed = nextActor.trim();
        if (trimmed.length === 0 || trimmed.length > ACTOR_MAX_LENGTH) return;
        setActorState(trimmed);
        setStoredValue(STORAGE_KEY, trimmed);
    }, []);

    const value = useMemo(() => ({ actor, setActor }), [actor, setActor]);
    return <ActorContext.Provider value={value}>{children}</ActorContext.Provider>;
}

export function useActor(): ActorContextValue {
    const ctx = useContext(ActorContext);
    if (!ctx) {
        throw new Error('useActor must be used within an ActorProvider.');
    }
    return ctx;
}
