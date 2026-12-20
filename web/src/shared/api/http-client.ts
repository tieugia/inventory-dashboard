import type { z } from 'zod';
import { env } from '@/shared/config/env';
import { HTTP_HEADERS, JSON_MEDIA_TYPE } from './http-headers';
import { ApiError, ProblemDetailsSchema } from './problem-details';

export type QueryParamValue = string | number | boolean | null | undefined;

export interface RequestOptions<T> {
    method?: 'GET' | 'POST' | 'PATCH' | 'PUT' | 'DELETE';
    path: string;
    query?: Record<string, QueryParamValue>;
    body?: unknown;
    actor?: string;
    etag?: string;
    signal?: AbortSignal;
    schema?: z.ZodType<T>;
}

export interface HttpResponse<T> {
    data: T;
    etag: string | null;
    traceId: string | null;
}

export interface HttpClient {
    request<T>(options: RequestOptions<T>): Promise<HttpResponse<T>>;
}

function buildUrl(baseUrl: string, path: string, query?: Record<string, QueryParamValue>): string {
    const normalizedBase = baseUrl.replace(/\/+$/, '');
    const normalizedPath = path.startsWith('/') ? path : `/${path}`;
    const fullPath = `${normalizedBase}${normalizedPath}`;

    if (!query) return fullPath;

    const params = new URLSearchParams();
    for (const [key, value] of Object.entries(query)) {
        if (value !== undefined && value !== null && value !== '') {
            params.set(key, String(value));
        }
    }
    const qs = params.toString();
    return qs ? `${fullPath}?${qs}` : fullPath;
}

function createRequestId(): string {
    if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
        return crypto.randomUUID();
    }
    return `req-${Date.now()}-${Math.random().toString(36).slice(2, 10)}`;
}

async function safeParseJson(response: Response): Promise<unknown> {
    if (response.status === 204) return null;
    const text = await response.text();
    if (!text) return null;
    try {
        return JSON.parse(text) as unknown;
    } catch {
        return null;
    }
}

export function createHttpClient(baseUrl: string): HttpClient {
    return {
        async request<T>(options: RequestOptions<T>): Promise<HttpResponse<T>> {
            const headers = new Headers();
            headers.set(HTTP_HEADERS.accept, JSON_MEDIA_TYPE);
            headers.set(HTTP_HEADERS.requestId, createRequestId());

            if (options.body !== undefined) {
                headers.set(HTTP_HEADERS.contentType, JSON_MEDIA_TYPE);
            }
            if (options.actor) {
                headers.set(HTTP_HEADERS.actor, options.actor);
            }
            if (options.etag) {
                headers.set(HTTP_HEADERS.ifMatch, options.etag);
            }

            const url = buildUrl(baseUrl, options.path, options.query);
            const response = await fetch(url, {
                method: options.method ?? 'GET',
                headers,
                body: options.body !== undefined ? JSON.stringify(options.body) : undefined,
                signal: options.signal,
            });

            const traceId = response.headers.get(HTTP_HEADERS.traceId);
            const etag = response.headers.get(HTTP_HEADERS.etag);
            const payload = await safeParseJson(response);

            if (!response.ok) {
                const parsed = ProblemDetailsSchema.safeParse(payload);
                if (parsed.success) {
                    throw new ApiError({
                        status: parsed.data.status ?? response.status,
                        code: parsed.data.code,
                        title: parsed.data.title ?? response.statusText,
                        detail: parsed.data.detail,
                        fieldErrors: parsed.data.errors,
                        traceId: traceId ?? parsed.data.traceId,
                    });
                }
                throw new ApiError({
                    status: response.status,
                    title: response.statusText || 'Request failed',
                    traceId: traceId ?? undefined,
                });
            }

            const data = options.schema ? options.schema.parse(payload) : (payload as T);
            return { data, etag, traceId };
        },
    };
}

export const httpClient = createHttpClient(env.apiBaseUrl);
