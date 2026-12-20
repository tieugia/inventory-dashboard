import type { AgeBucket, VehicleSort } from '@/features/inventory/model/inventory.schemas';

export interface AgeBucketMeta {
    bucket: AgeBucket;
    label: string;
    description: string;
    colorVar: string;
    pillClass: string;
}

export const AGE_BUCKET_MAP: Record<AgeBucket, AgeBucketMeta> = {
    '0-30': {
        bucket: '0-30',
        label: '0–30 days',
        description: 'Fresh arrival',
        colorVar: 'var(--chart-bar-fresh)',
        pillClass: 'border-healthy-border bg-healthy-soft text-healthy',
    },
    '31-60': {
        bucket: '31-60',
        label: '31–60 days',
        description: 'Healthy turn',
        colorVar: 'var(--chart-bar)',
        pillClass: 'border-primary/25 bg-primary-soft text-primary',
    },
    '61-90': {
        bucket: '61-90',
        label: '61–90 days',
        description: 'Watch closely',
        colorVar: 'var(--chart-bar-mid)',
        pillClass: 'border-warning-border bg-warning-soft text-warning',
    },
    '90+': {
        bucket: '90+',
        label: '90+ days',
        description: 'Aging risk',
        colorVar: 'var(--chart-bar-aging)',
        pillClass: 'border-critical-border bg-critical-soft text-critical',
    },
};

export const AGE_BUCKETS: readonly AgeBucketMeta[] = Object.values(AGE_BUCKET_MAP);

export interface SortOption {
    value: VehicleSort;
    label: string;
}

export const VEHICLE_SORT_OPTIONS: readonly SortOption[] = [
    { value: '-priority', label: 'Priority: High to Low' },
    { value: 'priority', label: 'Priority: Low to High' },
    { value: '-age', label: 'Age: Oldest first' },
    { value: 'age', label: 'Age: Newest first' },
    { value: '-holdingCost', label: 'Holding cost: High to Low' },
    { value: 'holdingCost', label: 'Holding cost: Low to High' },
    { value: '-listPrice', label: 'List price: High to Low' },
    { value: 'listPrice', label: 'List price: Low to High' },
    { value: '-costPrice', label: 'Cost price: High to Low' },
    { value: 'costPrice', label: 'Cost price: Low to High' },
    { value: 'make', label: 'Make: A to Z' },
    { value: '-make', label: 'Make: Z to A' },
    { value: '-year', label: 'Year: Newest first' },
    { value: 'year', label: 'Year: Oldest first' },
];

export const PAGE_SIZE_OPTIONS = [10, 25, 50] as const;

export const PRIORITY_REASON_LABELS: Record<string, { label: string; maxPoints: number }> = {
    age: { label: 'Age past threshold', maxPoints: 40 },
    margin: { label: 'Margin consumed by interest', maxPoints: 30 },
    slow_model: { label: 'Slow model supply', maxPoints: 20 },
    no_action: { label: 'No open action', maxPoints: 10 },
};

export function getPriorityTier(score: number): {
    label: string;
    variant: 'critical' | 'warning' | 'healthy';
    ringClass: string;
    barClass: string;
} {
    if (score >= 70) {
        return {
            label: 'Critical',
            variant: 'critical',
            ringClass: 'border-critical-border bg-critical-soft text-critical',
            barClass: 'bg-critical',
        };
    }
    if (score >= 40) {
        return {
            label: 'Elevated',
            variant: 'warning',
            ringClass: 'border-warning-border bg-warning-soft text-warning',
            barClass: 'bg-warning',
        };
    }
    return {
        label: 'Low',
        variant: 'healthy',
        ringClass: 'border-healthy-border bg-healthy-soft text-healthy',
        barClass: 'bg-healthy',
    };
}
