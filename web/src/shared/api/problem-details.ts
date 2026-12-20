import { z } from 'zod';

export const ProblemDetailsSchema = z
    .object({
        type: z.string().optional(),
        title: z.string().optional(),
        status: z.number().optional(),
        detail: z.string().optional(),
        code: z.string().optional(),
        errors: z.record(z.string(), z.array(z.string())).optional(),
        traceId: z.string().optional(),
    })
    .passthrough();

export type ProblemDetails = z.infer<typeof ProblemDetailsSchema>;

export interface ApiErrorOptions {
    status: number;
    code?: string;
    title?: string;
    detail?: string;
    fieldErrors?: Record<string, string[]>;
    traceId?: string;
}

export class ApiError extends Error {
    readonly status: number;
    readonly code?: string;
    readonly title?: string;
    readonly detail?: string;
    readonly fieldErrors?: Record<string, string[]>;
    readonly traceId?: string;

    constructor(options: ApiErrorOptions) {
        const message = options.detail || options.title || `Request failed with status ${options.status}`;
        super(message);
        this.name = 'ApiError';
        this.status = options.status;
        this.code = options.code;
        this.title = options.title;
        this.detail = options.detail;
        this.fieldErrors = options.fieldErrors;
        this.traceId = options.traceId;
    }
}

export function isApiError(error: unknown): error is ApiError {
    return error instanceof ApiError;
}

export function getErrorMessage(error: unknown): string {
    if (isApiError(error)) return error.message;
    if (error instanceof Error && error.message) return error.message;
    return 'Something went wrong. Please try again.';
}
