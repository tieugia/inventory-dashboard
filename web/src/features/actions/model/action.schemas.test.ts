import { describe, expect, it } from 'vitest';
import { createActionFormSchema, MAX_ACTION_NOTE_LENGTH } from '@/features/actions/model/action.schemas';

describe('createActionFormSchema', () => {
    const schema = createActionFormSchema(35_000, 1);

    it('requires targetPrice below listPrice for price_reduction', () => {
        const missing = schema.safeParse({
            type: 'price_reduction',
            targetPrice: '',
            targetDealershipId: '',
            note: '',
        });
        expect(missing.success).toBe(false);

        const tooHigh = schema.safeParse({
            type: 'price_reduction',
            targetPrice: '36000',
            targetDealershipId: '',
            note: '',
        });
        expect(tooHigh.success).toBe(false);

        const valid = schema.safeParse({
            type: 'price_reduction',
            targetPrice: '33500',
            targetDealershipId: '',
            note: 'Drop before month end.',
        });
        expect(valid.success).toBe(true);
    });

    it('forbids transferring to the same dealership or setting targetDealershipId on non-transfers', () => {
        const sameStore = schema.safeParse({
            type: 'transfer',
            targetPrice: '',
            targetDealershipId: '1',
            note: '',
        });
        expect(sameStore.success).toBe(false);

        const nonTransfer = schema.safeParse({
            type: 'wholesale',
            targetPrice: '',
            targetDealershipId: '2',
            note: '',
        });
        expect(nonTransfer.success).toBe(false);

        const validTransfer = schema.safeParse({
            type: 'transfer',
            targetPrice: '',
            targetDealershipId: '2',
            note: '',
        });
        expect(validTransfer.success).toBe(true);
    });

    it('enforces max note length', () => {
        const tooLong = schema.safeParse({
            type: 'other',
            targetPrice: '',
            targetDealershipId: '',
            note: 'a'.repeat(MAX_ACTION_NOTE_LENGTH + 1),
        });
        expect(tooLong.success).toBe(false);
    });
});
