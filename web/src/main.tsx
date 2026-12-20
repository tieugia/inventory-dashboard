import { createRouter, RouterProvider } from '@tanstack/react-router';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { AppProviders } from '@/app/providers';
import { queryClient } from '@/app/query-client';
import { routeTree } from '@/routeTree.gen';
import '@/styles/globals.css';

const router = createRouter({
    routeTree,
    context: { queryClient },
    defaultPreload: 'intent',
});

declare module '@tanstack/react-router' {
    interface Register {
        router: typeof router;
    }
}

const rootElement = document.getElementById('root');
if (!rootElement) throw new Error('Root element #root not found.');

createRoot(rootElement).render(
    <StrictMode>
        <AppProviders client={queryClient}>
            <RouterProvider router={router} />
        </AppProviders>
    </StrictMode>,
);
