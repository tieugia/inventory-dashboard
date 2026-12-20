import { QueryClientProvider, type QueryClient } from '@tanstack/react-query';
import type { ReactNode } from 'react';
import { Toaster } from 'sonner';
import { queryClient as defaultQueryClient } from '@/app/query-client';
import { ActorProvider } from '@/shared/state/actor-context';
import { DealershipProvider } from '@/shared/state/dealership-context';
import { ThemeProvider, useTheme } from '@/shared/state/theme-context';
import { TooltipProvider } from '@/shared/ui/tooltip';

function ThemedToaster() {
    const { resolvedTheme } = useTheme();
    return <Toaster position="bottom-right" richColors closeButton theme={resolvedTheme} />;
}

export function AppProviders({
    children,
    client = defaultQueryClient,
}: {
    children: ReactNode;
    client?: QueryClient;
}) {
    return (
        <QueryClientProvider client={client}>
            <ThemeProvider>
                <ActorProvider>
                    <DealershipProvider>
                        <TooltipProvider delayDuration={200}>
                            {children}
                            <ThemedToaster />
                        </TooltipProvider>
                    </DealershipProvider>
                </ActorProvider>
            </ThemeProvider>
        </QueryClientProvider>
    );
}
