import { ArrowDown, ArrowUp, ArrowUpDown } from 'lucide-react';
import type { ReactNode } from 'react';
import type { VehicleSort } from '@/features/inventory/model/inventory.schemas';
import { cn } from '@/shared/lib/cn';
import { HelpTip } from '@/shared/ui/help-tip';

type SortField = 'priority' | 'make' | 'age' | 'holdingCost' | 'listPrice';

export function SortableHeader({
    field,
    currentSort,
    onSortChange,
    align = 'left',
    helpText,
    children,
}: {
    field: SortField;
    currentSort?: VehicleSort;
    onSortChange?: (nextSort: VehicleSort) => void;
    align?: 'left' | 'right';
    helpText?: string;
    children: ReactNode;
}) {
    if (!onSortChange) {
        return (
            <th
                className={cn(
                    'px-4 py-3 text-[11px] font-semibold tracking-wider text-muted-foreground uppercase',
                    align === 'right' && 'text-right',
                )}
            >
                <span className={cn('inline-flex items-center gap-1', align === 'right' && 'justify-end')}>
                    {children}
                    {helpText && <HelpTip text={helpText} />}
                </span>
            </th>
        );
    }

    const isDesc = currentSort === `-${field}`;
    const isAsc = currentSort === field;
    const Icon = isDesc ? ArrowDown : isAsc ? ArrowUp : ArrowUpDown;

    const toggle = () => {
        if (isDesc) {
            onSortChange(field as VehicleSort);
        } else {
            onSortChange(`-${field}` as VehicleSort);
        }
    };

    return (
        <th
            className={cn(
                'px-4 py-3 text-[11px] font-semibold tracking-wider text-muted-foreground uppercase',
                align === 'right' && 'text-right',
            )}
        >
            <div className={cn('inline-flex items-center gap-1', align === 'right' && 'justify-end')}>
                <button
                    type="button"
                    onClick={toggle}
                    className={cn(
                        'inline-flex items-center gap-1 transition-colors hover:text-foreground',
                        (isDesc || isAsc) && 'text-foreground',
                        align === 'right' && 'flex-row-reverse',
                    )}
                >
                    <span>{children}</span>
                    <Icon className="size-3.5" aria-hidden="true" />
                </button>
                {helpText && <HelpTip text={helpText} />}
            </div>
        </th>
    );
}
