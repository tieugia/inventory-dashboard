const currencyFormatterCache = new Map<number, Intl.NumberFormat>();

function getCurrencyFormatter(decimals: number): Intl.NumberFormat {
    let formatter = currencyFormatterCache.get(decimals);
    if (!formatter) {
        formatter = new Intl.NumberFormat('en-US', {
            style: 'currency',
            currency: 'USD',
            minimumFractionDigits: decimals,
            maximumFractionDigits: decimals,
        });
        currencyFormatterCache.set(decimals, formatter);
    }
    return formatter;
}

const compactCurrencyFormatter = new Intl.NumberFormat('en-US', {
    style: 'currency',
    currency: 'USD',
    notation: 'compact',
    maximumFractionDigits: 1,
});

const numberFormatter = new Intl.NumberFormat('en-US');

const dateFormatter = new Intl.DateTimeFormat('en-US', {
    month: 'short',
    day: 'numeric',
    year: 'numeric',
});

const dateTimeFormatter = new Intl.DateTimeFormat('en-US', {
    month: 'short',
    day: 'numeric',
    year: 'numeric',
    hour: 'numeric',
    minute: '2-digit',
});

export function formatCurrency(value: number | null | undefined, options?: { decimals?: number }): string {
    if (value === null || value === undefined || Number.isNaN(value)) return '—';
    return getCurrencyFormatter(options?.decimals ?? 0).format(value);
}

export function formatCompactCurrency(value: number | null | undefined): string {
    if (value === null || value === undefined || Number.isNaN(value)) return '—';
    return compactCurrencyFormatter.format(value);
}

export function formatPercent(fraction: number | null | undefined, decimals = 0): string {
    if (fraction === null || fraction === undefined || Number.isNaN(fraction)) return '—';
    return `${(fraction * 100).toFixed(decimals)}%`;
}

export function formatNumber(value: number | null | undefined): string {
    if (value === null || value === undefined || Number.isNaN(value)) return '—';
    return numberFormatter.format(value);
}

export function formatDays(days: number | null | undefined): string {
    if (days === null || days === undefined || Number.isNaN(days)) return '—';
    return `${Math.round(days)}d`;
}

/** How long the net margin still covers the daily holding cost, as a short phrase. */
export function formatMarginRunway(days: number | null | undefined): string {
    if (days === null || days === undefined || Number.isNaN(days)) return 'no margin deadline';
    if (days <= 0) return 'margin already gone';
    return days === 1 ? '1 day of margin left' : `${formatNumber(days)} days of margin left`;
}

export function formatDate(isoDate: string | null | undefined): string {
    if (!isoDate) return '—';
    // Append T00:00:00 for plain YYYY-MM-DD dates so local timezone never shifts the day backward.
    const date = isoDate.length === 10 ? new Date(`${isoDate}T00:00:00`) : new Date(isoDate);
    return Number.isNaN(date.getTime()) ? isoDate : dateFormatter.format(date);
}

export function formatDateTime(isoDateTime: string | null | undefined): string {
    if (!isoDateTime) return '—';
    const date = new Date(isoDateTime);
    return Number.isNaN(date.getTime()) ? isoDateTime : dateTimeFormatter.format(date);
}

export function formatRelativeTime(isoDateTime: string | null | undefined): string {
    if (!isoDateTime) return '—';
    const date = new Date(isoDateTime);
    if (Number.isNaN(date.getTime())) return isoDateTime;

    const diffSeconds = Math.round((date.getTime() - Date.now()) / 1000);
    const absSeconds = Math.abs(diffSeconds);
    const rtf = new Intl.RelativeTimeFormat('en', { numeric: 'auto' });

    if (absSeconds < 60) return rtf.format(diffSeconds, 'second');
    const diffMinutes = Math.round(diffSeconds / 60);
    if (Math.abs(diffMinutes) < 60) return rtf.format(diffMinutes, 'minute');
    const diffHours = Math.round(diffMinutes / 60);
    if (Math.abs(diffHours) < 24) return rtf.format(diffHours, 'hour');
    const diffDays = Math.round(diffHours / 24);
    if (Math.abs(diffDays) < 30) return rtf.format(diffDays, 'day');
    return formatDate(isoDateTime);
}

export function humanizeEnum(value: string): string {
    if (!value) return '';
    return value
        .replace(/[_-]+/g, ' ')
        .trim()
        .replace(/\b\w/g, (char) => char.toUpperCase());
}

export function getInitials(name: string): string {
    const parts = name
        .replace(/[._-]+/g, ' ')
        .trim()
        .split(/\s+/)
        .filter(Boolean);
    const first = parts[0];
    if (!first) return '?';
    if (parts.length === 1) return first.slice(0, 2).toUpperCase();
    const last = parts[parts.length - 1] ?? first;
    return `${first[0] ?? ''}${last[0] ?? ''}`.toUpperCase();
}
