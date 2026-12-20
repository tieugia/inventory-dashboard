import { AlertCircle, RotateCw } from 'lucide-react';
import { getErrorMessage, isApiError } from '@/shared/api/problem-details';
import { cn } from '@/shared/lib/cn';
import { Button } from './button';

interface ErrorBannerProps {
    error: unknown;
    title?: string;
    onRetry?: () => void;
    className?: string;
}

export function ErrorBanner({ error, title, onRetry, className }: ErrorBannerProps) {
    const message = getErrorMessage(error);
    const traceId = isApiError(error) ? error.traceId : undefined;
    const code = isApiError(error) ? error.code : undefined;

    return (
        <div
            role="alert"
            className={cn(
                'flex flex-col gap-3 rounded-xl border border-critical-border bg-critical-soft p-4 sm:flex-row sm:items-center sm:justify-between',
                className,
            )}
        >
            <div className="flex items-start gap-3">
                <AlertCircle className="mt-0.5 size-5 shrink-0 text-critical" aria-hidden="true" />
                <div className="space-y-0.5">
                    <p className="text-sm font-semibold text-foreground">
                        {title ?? 'Unable to load data'}
                        {code && (
                            <span className="ml-2 rounded bg-critical/10 px-1.5 py-0.5 font-mono text-[10px] font-medium text-critical">
                                {code}
                            </span>
                        )}
                    </p>
                    <p className="text-xs text-muted-foreground">{message}</p>
                    {traceId && (
                        <p className="font-mono text-[10px] text-muted-foreground/80">Trace ID: {traceId}</p>
                    )}
                </div>
            </div>
            {onRetry && (
                <Button variant="secondary" size="sm" onClick={onRetry} className="shrink-0">
                    <RotateCw className="size-3.5" />
                    Retry
                </Button>
            )}
        </div>
    );
}
