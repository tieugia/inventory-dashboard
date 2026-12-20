import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useMemo } from 'react';
import { useForm, useWatch } from 'react-hook-form';
import { useCreateActionMutation } from '@/features/actions/api/action.queries';
import { ACTION_TYPES, ACTION_TYPE_META } from '@/features/actions/model/action.constants';
import {
    createActionFormSchema,
    MAX_ACTION_NOTE_LENGTH,
    type ActionType,
    type CreateActionFormValues,
} from '@/features/actions/model/action.schemas';
import { useDealershipsQuery } from '@/features/dealerships/api/dealership.queries';
import { isApiError } from '@/shared/api/problem-details';
import { cn } from '@/shared/lib/cn';
import { formatCurrency, formatPercent } from '@/shared/lib/format';
import { Button } from '@/shared/ui/button';
import {
    Dialog,
    DialogContent,
    DialogDescription,
    DialogFooter,
    DialogHeader,
    DialogTitle,
} from '@/shared/ui/dialog';
import { Input } from '@/shared/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/shared/ui/select';
import { Textarea } from '@/shared/ui/textarea';

interface CreateActionDialogProps {
    open: boolean;
    onOpenChange: (open: boolean) => void;
    vehicle: {
        id: number;
        dealershipId: number;
        label: string;
        costPrice: number;
        listPrice: number;
    };
    initialValues?: {
        type?: ActionType;
        targetPrice?: number | null;
        targetDealershipId?: number | null;
        note?: string;
    };
}

export function CreateActionDialog({ open, onOpenChange, vehicle, initialValues }: CreateActionDialogProps) {
    const { data: dealerships = [] } = useDealershipsQuery();
    const createMutation = useCreateActionMutation();

    const schema = useMemo(
        () => createActionFormSchema(vehicle.listPrice, vehicle.dealershipId),
        [vehicle.listPrice, vehicle.dealershipId],
    );

    const defaultValues = useMemo<CreateActionFormValues>(
        () => ({
            type: initialValues?.type ?? 'price_reduction',
            targetPrice:
                initialValues?.targetPrice !== null && initialValues?.targetPrice !== undefined
                    ? String(initialValues.targetPrice)
                    : '',
            targetDealershipId:
                initialValues?.targetDealershipId !== null && initialValues?.targetDealershipId !== undefined
                    ? String(initialValues.targetDealershipId)
                    : '',
            note: initialValues?.note ?? '',
        }),
        [initialValues],
    );

    const form = useForm<CreateActionFormValues>({
        resolver: zodResolver(schema),
        defaultValues,
        mode: 'onChange',
    });

    useEffect(() => {
        if (open) {
            form.reset(defaultValues);
        }
    }, [open, defaultValues, form]);

    const selectedType = useWatch({ control: form.control, name: 'type' });
    const watchedPrice = useWatch({ control: form.control, name: 'targetPrice' });
    const watchedDealerId = useWatch({ control: form.control, name: 'targetDealershipId' });
    const watchedNote = useWatch({ control: form.control, name: 'note' });

    const selectedTypeMeta = ACTION_TYPE_META[selectedType];

    const otherDealerships = useMemo(
        () => dealerships.filter((dealer) => dealer.id !== vehicle.dealershipId),
        [dealerships, vehicle.dealershipId],
    );

    const numericTargetPrice = watchedPrice.trim() ? Number(watchedPrice) : null;
    const priceMetrics =
        numericTargetPrice !== null &&
        Number.isFinite(numericTargetPrice) &&
        numericTargetPrice > 0 &&
        numericTargetPrice < vehicle.listPrice
            ? {
                  discountAmount: vehicle.listPrice - numericTargetPrice,
                  discountPct: (vehicle.listPrice - numericTargetPrice) / vehicle.listPrice,
                  projectedMargin: numericTargetPrice - vehicle.costPrice,
              }
            : null;

    const handleSubmit = form.handleSubmit((values) => {
        createMutation.mutate(
            {
                vehicleId: vehicle.id,
                request: {
                    type: values.type,
                    note: values.note.trim() || null,
                    targetPrice:
                        values.type === 'price_reduction' && values.targetPrice.trim()
                            ? Number(values.targetPrice)
                            : values.targetPrice.trim()
                              ? Number(values.targetPrice)
                              : null,
                    targetDealershipId:
                        values.type === 'transfer' && values.targetDealershipId.trim()
                            ? Number(values.targetDealershipId)
                            : null,
                },
            },
            {
                onSuccess: () => {
                    onOpenChange(false);
                },
                onError: (error) => {
                    if (isApiError(error) && error.fieldErrors) {
                        for (const [field, messages] of Object.entries(error.fieldErrors)) {
                            const firstMessage = messages[0];
                            if (
                                firstMessage &&
                                (field === 'type' ||
                                    field === 'note' ||
                                    field === 'targetPrice' ||
                                    field === 'targetDealershipId')
                            ) {
                                form.setError(field, { type: 'server', message: firstMessage });
                            }
                        }
                    }
                },
            },
        );
    });

    return (
        <Dialog open={open} onOpenChange={onOpenChange}>
            <DialogContent className="max-w-xl">
                <DialogHeader>
                    <DialogTitle>Propose an action</DialogTitle>
                    <DialogDescription>
                        {vehicle.label} · List {formatCurrency(vehicle.listPrice)} · Cost{' '}
                        {formatCurrency(vehicle.costPrice)}
                    </DialogDescription>
                </DialogHeader>

                <form onSubmit={handleSubmit} className="mt-4 space-y-4">
                    <div className="space-y-2">
                        <label className="text-xs font-semibold text-foreground">1. Choose what to do</label>
                        <div className="grid grid-cols-2 gap-2 sm:grid-cols-3">
                            {ACTION_TYPES.map((option) => {
                                const Icon = option.icon;
                                const active = selectedType === option.value;
                                return (
                                    <button
                                        key={option.value}
                                        type="button"
                                        onClick={() => {
                                            form.setValue('type', option.value, { shouldValidate: true });
                                            if (option.value !== 'transfer') {
                                                form.setValue('targetDealershipId', '', {
                                                    shouldValidate: true,
                                                });
                                            }
                                        }}
                                        className={cn(
                                            'flex flex-col items-start gap-1 rounded-xl border p-3 text-left transition-all',
                                            active
                                                ? 'border-primary bg-primary-soft/75 text-foreground ring-1 ring-primary/40'
                                                : 'border-border bg-surface text-muted-foreground hover:border-border-strong hover:text-foreground',
                                        )}
                                    >
                                        <Icon
                                            className={cn(
                                                'size-4',
                                                active ? 'text-primary' : 'text-muted-foreground',
                                            )}
                                            aria-hidden="true"
                                        />
                                        <span className="text-xs font-semibold">{option.label}</span>
                                        <span className="line-clamp-2 text-[10px] leading-snug text-muted-foreground">
                                            {option.description}
                                        </span>
                                    </button>
                                );
                            })}
                        </div>
                        {selectedTypeMeta && (
                            <p className="rounded-lg bg-surface-muted/60 px-3 py-2 text-xs text-muted-foreground">
                                <strong className="text-foreground">{selectedTypeMeta.label}:</strong>{' '}
                                {selectedTypeMeta.description}
                            </p>
                        )}
                        {form.formState.errors.type && (
                            <p className="text-xs text-critical">{form.formState.errors.type.message}</p>
                        )}
                    </div>

                    {selectedType === 'price_reduction' && (
                        <div className="space-y-1.5">
                            <label htmlFor="targetPrice" className="text-xs font-semibold text-foreground">
                                2. New target retail price (USD) <span className="text-critical">*</span>
                            </label>
                            <Input
                                id="targetPrice"
                                type="number"
                                step="10"
                                min="1"
                                placeholder={`Enter an amount below ${formatCurrency(vehicle.listPrice)}`}
                                aria-invalid={Boolean(form.formState.errors.targetPrice)}
                                {...form.register('targetPrice')}
                            />
                            {form.formState.errors.targetPrice ? (
                                <p className="text-xs text-critical">
                                    {form.formState.errors.targetPrice.message}
                                </p>
                            ) : priceMetrics ? (
                                <div className="tabular flex flex-wrap items-center gap-4 rounded-xl border border-border bg-surface-muted/70 px-3.5 py-2.5 text-xs text-muted-foreground">
                                    <span>
                                        Price drop:{' '}
                                        <strong className="text-foreground">
                                            -{formatCurrency(priceMetrics.discountAmount)} (
                                            {formatPercent(priceMetrics.discountPct, 1)})
                                        </strong>
                                    </span>
                                    <span>
                                        Remaining margin:{' '}
                                        <strong
                                            className={
                                                priceMetrics.projectedMargin < 0
                                                    ? 'text-critical'
                                                    : 'text-healthy'
                                            }
                                        >
                                            {formatCurrency(priceMetrics.projectedMargin)}
                                        </strong>
                                    </span>
                                </div>
                            ) : (
                                <p className="text-[11px] text-muted-foreground">
                                    Tip: Enter a price lower than {formatCurrency(vehicle.listPrice)} to
                                    preview the margin impact.
                                </p>
                            )}
                        </div>
                    )}

                    {selectedType === 'transfer' && (
                        <div className="space-y-1.5">
                            <label
                                htmlFor="targetDealershipId"
                                className="text-xs font-semibold text-foreground"
                            >
                                2. Destination dealership
                            </label>
                            <Select
                                value={watchedDealerId}
                                onValueChange={(value) =>
                                    form.setValue('targetDealershipId', value, { shouldValidate: true })
                                }
                            >
                                <SelectTrigger
                                    id="targetDealershipId"
                                    aria-invalid={Boolean(form.formState.errors.targetDealershipId)}
                                >
                                    <SelectValue placeholder="Choose a dealership to receive this vehicle..." />
                                </SelectTrigger>
                                <SelectContent>
                                    {otherDealerships.map((dealer) => (
                                        <SelectItem key={dealer.id} value={String(dealer.id)}>
                                            {dealer.name} (
                                            {dealer.timeZone.split('/').pop()?.replace(/_/g, ' ')})
                                        </SelectItem>
                                    ))}
                                </SelectContent>
                            </Select>
                            {form.formState.errors.targetDealershipId && (
                                <p className="text-xs text-critical">
                                    {form.formState.errors.targetDealershipId.message}
                                </p>
                            )}
                        </div>
                    )}

                    <div className="space-y-1.5">
                        <div className="flex items-center justify-between">
                            <label htmlFor="actionNote" className="text-xs font-semibold text-foreground">
                                Note for your team (optional)
                            </label>
                            <span className="tabular font-mono text-[10px] text-muted-foreground">
                                {watchedNote.length}/{MAX_ACTION_NOTE_LENGTH}
                            </span>
                        </div>
                        <Textarea
                            id="actionNote"
                            placeholder="Briefly explain why you recommend this step (appears in the audit trail)..."
                            maxLength={MAX_ACTION_NOTE_LENGTH}
                            aria-invalid={Boolean(form.formState.errors.note)}
                            {...form.register('note')}
                        />
                        {form.formState.errors.note && (
                            <p className="text-xs text-critical">{form.formState.errors.note.message}</p>
                        )}
                    </div>

                    <DialogFooter>
                        <Button variant="ghost" onClick={() => onOpenChange(false)}>
                            Cancel
                        </Button>
                        <Button type="submit" variant="primary" loading={createMutation.isPending}>
                            Propose action
                        </Button>
                    </DialogFooter>
                </form>
            </DialogContent>
        </Dialog>
    );
}
