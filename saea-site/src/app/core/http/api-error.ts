import { HttpContextToken, HttpErrorResponse } from '@angular/common/http';

export interface ApiError {
    title: string;
    status: number;
    detail: string;
    code: string;
    args: unknown[];
    errors?: Record<string, string[]> | null;
    traceId: string;
}

export const SKIP_ERROR_TOAST = new HttpContextToken<boolean>(() => false);

export function apiErrorMessage(error: unknown): string {
    if (!(error instanceof HttpErrorResponse)) return 'Ocorreu um erro inesperado.';
    if (error.status === 0) return 'Não foi possível conectar ao servidor. Verifique sua conexão.';

    const body = error.error as Partial<ApiError> | null;
    if (body && typeof body.detail === 'string' && body.detail.trim()) return body.detail;

    return error.status >= 500 ? 'Ocorreu um erro no servidor. Tente novamente em instantes.' : 'Não foi possível concluir a operação.';
}

export function apiErrorCode(error: unknown): string | null {
    if (!(error instanceof HttpErrorResponse)) return null;
    const body = error.error as Partial<ApiError> | null;
    return typeof body?.code === 'string' ? body.code : null;
}
