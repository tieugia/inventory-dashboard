import { createRootRoute, Link, Outlet } from '@tanstack/react-router';
import { ReactQueryDevtools } from '@tanstack/react-query-devtools';
import { TanStackRouterDevtools } from '@tanstack/react-router-devtools';
import { AlertTriangle, Compass } from 'lucide-react';
import { env } from '@/shared/config/env';
import { getErrorMessage } from '@/shared/api/problem-details';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/empty-state';
import { AppShell } from '@/widgets/layout/app-shell';

export const Route = createRootRoute({
    component: RootLayout,
    notFoundComponent: NotFoundPage,
    errorComponent: RootErrorBoundary,
});

function RootLayout() {
    return (
        <AppShell>
            <Outlet />
            {env.isDev && (
                <>
                    <ReactQueryDevtools buttonPosition="bottom-left" />
                    <TanStackRouterDevtools position="bottom-right" />
                </>
            )}
        </AppShell>
    );
}

function NotFoundPage() {
    return (
        <EmptyState
            icon={<Compass className="size-5" />}
            title="Page not found"
            description="The page you’re looking for doesn’t exist or has been moved."
            action={
                <Button asChild variant="primary" size="sm">
                    <Link to="/">Back to overview</Link>
                </Button>
            }
            className="my-12"
        />
    );
}

function RootErrorBoundary({ error, reset }: { error: unknown; reset: () => void }) {
    return (
        <EmptyState
            icon={<AlertTriangle className="size-5 text-critical" />}
            title="Something went wrong"
            description={getErrorMessage(error)}
            action={
                <div className="flex items-center gap-2">
                    <Button variant="primary" size="sm" onClick={reset}>
                        Try again
                    </Button>
                    <Button asChild variant="secondary" size="sm">
                        <Link to="/">Overview</Link>
                    </Button>
                </div>
            }
            className="my-12"
        />
    );
}
