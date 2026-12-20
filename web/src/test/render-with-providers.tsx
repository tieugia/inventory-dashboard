import { QueryClient } from '@tanstack/react-query';
import { render, type RenderOptions } from '@testing-library/react';
import type { ReactElement, ReactNode } from 'react';
import { AppProviders } from '@/app/providers';

export function createTestQueryClient() {
    return new QueryClient({
        defaultOptions: {
            queries: { retry: false, gcTime: 0 },
            mutations: { retry: false },
        },
    });
}

export function renderWithProviders(ui: ReactElement, options?: Omit<RenderOptions, 'wrapper'>) {
    const client = createTestQueryClient();
    function Wrapper({ children }: { children: ReactNode }) {
        return <AppProviders client={client}>{children}</AppProviders>;
    }
    return {
        client,
        ...render(ui, { wrapper: Wrapper, ...options }),
    };
}
