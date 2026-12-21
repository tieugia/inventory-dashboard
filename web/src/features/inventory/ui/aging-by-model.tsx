import { Link } from '@tanstack/react-router';
import type { InventorySummaryDto, ModelStockDto } from '@/features/inventory/model/inventory.schemas';
import { formatCurrency, formatPercent } from '@/shared/lib/format';

const MAX_ROWS = 6;

function describeConcentration(top: ModelStockDto, agingUnits: number): string {
    const share = top.agingUnits / agingUnits;
    const name = `${top.make} ${top.model}`;
    if (top.agingUnits >= 2 && share >= 0.25) {
        return `${name} holds ${top.agingUnits} of the ${agingUnits} aging vehicles (${formatPercent(share)}). That points to how the model is ordered or allocated, not to single cars.`;
    }
    return `Aging stock is spread across models: the largest group, ${name}, is ${top.agingUnits} of ${agingUnits}. Work it vehicle by vehicle.`;
}

/** Which models the aging stock sits in, so a buying or allocation problem shows up as one. */
export function AgingByModel({ summary }: { summary: InventorySummaryDto }) {
    const agingModels = summary.stockByModel.filter((model) => model.agingUnits > 0);
    const topModel = agingModels[0];
    if (!topModel) return null;

    const rows = agingModels.slice(0, MAX_ROWS);
    const hiddenModels = agingModels.length - rows.length;

    return (
        <section
            aria-label="Aging stock by model"
            className="rounded-2xl border border-border bg-surface p-5 shadow-card sm:p-6"
        >
            <p className="rounded-xl border-l-4 border-primary bg-primary-soft px-3.5 py-2.5 text-sm text-foreground">
                <span className="mr-2 text-[11px] font-semibold tracking-wider text-primary uppercase">
                    So what
                </span>
                {describeConcentration(topModel, summary.agingUnits)}
            </p>

            <div className="mt-4 overflow-x-auto">
                <table className="w-full min-w-[520px] border-collapse text-left text-sm">
                    <thead>
                        <tr className="border-b border-border text-xs text-muted-foreground">
                            <th scope="col" className="py-2 pr-3 font-medium">
                                Model
                            </th>
                            <th scope="col" className="px-3 py-2 text-right font-medium">
                                Aging / in stock
                            </th>
                            <th scope="col" className="px-3 py-2 text-right font-medium">
                                Aging cost
                            </th>
                            <th scope="col" className="py-2 pl-3 text-right font-medium">
                                Days of supply
                            </th>
                        </tr>
                    </thead>
                    <tbody>
                        {rows.map((model) => (
                            <tr
                                key={`${model.make} ${model.model}`}
                                className="border-b border-border/60 last:border-0"
                            >
                                <th scope="row" className="py-2.5 pr-3 font-semibold">
                                    <Link
                                        to="/inventory"
                                        search={{
                                            status: 'in_stock',
                                            make: model.make,
                                            model: model.model,
                                            aging: true,
                                            sort: '-age',
                                            page: 1,
                                            pageSize: 25,
                                        }}
                                        className="text-foreground hover:text-primary hover:underline"
                                    >
                                        {model.make} {model.model}
                                    </Link>
                                </th>
                                <td className="tabular px-3 py-2.5 text-right">
                                    <strong className="text-critical">{model.agingUnits}</strong>
                                    <span className="text-muted-foreground"> / {model.unitsInStock}</span>
                                </td>
                                <td className="tabular px-3 py-2.5 text-right">
                                    {formatCurrency(model.agingDailyCost)}/day
                                </td>
                                <td className="tabular py-2.5 pl-3 text-right">
                                    {model.daysSupply === null ? (
                                        <span className="text-critical">No sales in 90 days</span>
                                    ) : (
                                        <>
                                            {model.daysSupply.toFixed(0)}
                                            <span className="text-muted-foreground">
                                                {' '}
                                                · {model.soldLast90Days} sold
                                            </span>
                                        </>
                                    )}
                                    {model.holdOrdering && (
                                        <span
                                            className="ml-2 inline-block rounded-md border border-warning/40 bg-warning-soft px-1.5 py-0.5 text-[11px] font-semibold text-warning"
                                            title="More than 90 days of supply, or no sales in 90 days: ordering more of this model adds to the aging stock."
                                        >
                                            Hold ordering
                                        </span>
                                    )}
                                </td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
            {hiddenModels > 0 && (
                <p className="mt-2 text-xs text-muted-foreground">
                    {hiddenModels === 1 ? '1 more model has' : `${hiddenModels} more models have`} aging
                    stock.
                </p>
            )}
        </section>
    );
}
