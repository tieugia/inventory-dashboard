import { http, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';
import { z } from 'zod';
import { createHttpClient } from '@/shared/api/http-client';
import { ApiError, isApiError } from '@/shared/api/problem-details';
import { server } from '@/test/server';

const client = createHttpClient('/api/v1');

describe('httpClient', () => {
    it('attaches X-Request-Id, X-User, If-Match and extracts ETag', async () => {
        let capturedHeaders = new Headers();
        server.use(
            http.patch('/api/v1/test-item', ({ request }) => {
                capturedHeaders = new Headers(request.headers);
                return HttpResponse.json(
                    { ok: true },
                    { headers: { ETag: '"3"', 'X-Trace-Id': 'trace-abc' } },
                );
            }),
        );

        const response = await client.request({
            method: 'PATCH',
            path: '/test-item',
            actor: 'lan.nguyen',
            etag: '"2"',
            body: { status: 'approved' },
            schema: z.object({ ok: z.boolean() }),
        });

        expect(response.data).toEqual({ ok: true });
        expect(response.etag).toBe('"3"');
        expect(response.traceId).toBe('trace-abc');
        expect(capturedHeaders.get('X-User')).toBe('lan.nguyen');
        expect(capturedHeaders.get('If-Match')).toBe('"2"');
        expect(capturedHeaders.get('X-Request-Id')).toBeTruthy();
    });

    it('parses RFC 7807 validation ProblemDetails into ApiError', async () => {
        server.use(
            http.post('/api/v1/test-fail', () =>
                HttpResponse.json(
                    {
                        status: 400,
                        code: 'validation_error',
                        title: 'Bad request',
                        detail: 'Validation failed.',
                        errors: { targetPrice: ['Must be below list price.'] },
                    },
                    { status: 400, headers: { 'X-Trace-Id': 'trace-400' } },
                ),
            ),
        );

        await expect(client.request({ method: 'POST', path: '/test-fail', body: {} })).rejects.toSatisfy(
            (error: unknown) => {
                if (!isApiError(error)) return false;
                expect(error).toBeInstanceOf(ApiError);
                expect(error.status).toBe(400);
                expect(error.code).toBe('validation_error');
                expect(error.traceId).toBe('trace-400');
                expect(error.fieldErrors?.targetPrice).toEqual(['Must be below list price.']);
                return true;
            },
        );
    });

    it('maps 412 precondition failed cleanly', async () => {
        server.use(
            http.patch('/api/v1/test-conflict', () =>
                HttpResponse.json(
                    {
                        status: 412,
                        code: 'version_conflict',
                        title: 'Precondition failed',
                        detail: 'Stale ETag version.',
                    },
                    { status: 412 },
                ),
            ),
        );

        await expect(
            client.request({ method: 'PATCH', path: '/test-conflict', etag: '"1"', body: {} }),
        ).rejects.toMatchObject({ status: 412, code: 'version_conflict' });
    });
});
