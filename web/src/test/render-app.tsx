import { createMemoryHistory, createRouter, RouterProvider } from '@tanstack/react-router';
import { render } from '@testing-library/react';
import { AppProviders } from '@/app/providers';
import { routeTree } from '@/routeTree.gen';
import { createTestQueryClient } from '@/test/render-with-providers';

/** Renders the whole app (layout + page) at the given URL, the way a browser would open it. */
export function renderApp(path: string) {
    const queryClient = createTestQueryClient();
    const router = createRouter({
        routeTree,
        context: { queryClient },
        history: createMemoryHistory({ initialEntries: [path] }),
    });
    render(
        <AppProviders client={queryClient}>
            <RouterProvider router={router} />
        </AppProviders>,
    );
    return { router };
}
