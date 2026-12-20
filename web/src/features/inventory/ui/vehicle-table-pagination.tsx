import { ChevronLeft, ChevronRight } from 'lucide-react';
import { PAGE_SIZE_OPTIONS } from '@/features/inventory/model/inventory.constants';
import { formatNumber } from '@/shared/lib/format';
import { Button } from '@/shared/ui/button';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/shared/ui/select';

interface VehicleTablePaginationProps {
    page: number;
    pageSize: number;
    totalItems: number;
    totalPages: number;
    onPageChange?: (nextPage: number) => void;
    onPageSizeChange?: (nextPageSize: number) => void;
}

export function VehicleTablePagination({
    page,
    pageSize,
    totalItems,
    totalPages,
    onPageChange,
    onPageSizeChange,
}: VehicleTablePaginationProps) {
    const startItem = (page - 1) * pageSize + 1;
    const endItem = Math.min(page * pageSize, totalItems);

    return (
        <div className="flex flex-col gap-3 border-t border-border bg-surface-muted/30 px-4 py-3 sm:flex-row sm:items-center sm:justify-between">
            <div className="tabular flex items-center gap-3 text-xs text-muted-foreground">
                <span>
                    Showing <strong className="text-foreground">{formatNumber(startItem)}</strong>–
                    <strong className="text-foreground">{formatNumber(endItem)}</strong> of{' '}
                    <strong className="text-foreground">{formatNumber(totalItems)}</strong>
                </span>
                {onPageSizeChange && (
                    <div className="flex items-center gap-1.5">
                        <span>Rows:</span>
                        <Select
                            value={String(pageSize)}
                            onValueChange={(value) => onPageSizeChange(Number(value))}
                        >
                            <SelectTrigger className="h-7 w-16 px-2 text-xs" aria-label="Rows per page">
                                <SelectValue />
                            </SelectTrigger>
                            <SelectContent>
                                {PAGE_SIZE_OPTIONS.map((option) => (
                                    <SelectItem key={option} value={String(option)}>
                                        {option}
                                    </SelectItem>
                                ))}
                            </SelectContent>
                        </Select>
                    </div>
                )}
            </div>

            {onPageChange && (
                <div className="flex items-center gap-1.5">
                    <Button
                        variant="secondary"
                        size="xs"
                        disabled={page <= 1}
                        onClick={() => onPageChange(page - 1)}
                    >
                        <ChevronLeft className="size-3.5" />
                        Prev
                    </Button>
                    <span className="tabular px-2 text-xs text-muted-foreground">
                        Page <strong className="text-foreground">{page}</strong> of{' '}
                        <strong className="text-foreground">{totalPages}</strong>
                    </span>
                    <Button
                        variant="secondary"
                        size="xs"
                        disabled={page >= totalPages}
                        onClick={() => onPageChange(page + 1)}
                    >
                        Next
                        <ChevronRight className="size-3.5" />
                    </Button>
                </div>
            )}
        </div>
    );
}
