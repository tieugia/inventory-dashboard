import { describe, expect, it } from 'vitest';
import {
    formatCompactCurrency,
    formatCurrency,
    formatDays,
    formatMarginRunway,
    formatPercent,
    getInitials,
    humanizeEnum,
} from '@/shared/lib/format';

describe('format utilities', () => {
    it('formats currency values cleanly', () => {
        expect(formatCurrency(29450)).toBe('$29,450');
        expect(formatCurrency(1234.56, { decimals: 2 })).toBe('$1,234.56');
        expect(formatCurrency(null)).toBe('—');
        expect(formatCompactCurrency(1_250_000)).toBe('$1.25M');
        expect(formatCompactCurrency(2_010_000)).toBe('$2.01M');
    });

    it('says how long the net margin still covers the daily holding cost', () => {
        expect(formatMarginRunway(125)).toBe('125 days of margin left');
        expect(formatMarginRunway(1)).toBe('1 day of margin left');
        expect(formatMarginRunway(0)).toBe('margin already gone');
        expect(formatMarginRunway(null)).toBe('no margin deadline');
    });

    it('formats percentages, days, enums, and initials', () => {
        expect(formatPercent(0.095, 1)).toBe('9.5%');
        expect(formatPercent(0.24)).toBe('24%');
        expect(formatDays(114)).toBe('114d');
        expect(humanizeEnum('price_reduction')).toBe('Price Reduction');
        expect(getInitials('lan.nguyen')).toBe('LN');
        expect(getInitials('Alex')).toBe('AL');
    });
});
