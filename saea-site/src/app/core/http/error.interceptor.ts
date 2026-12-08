import { HttpErrorResponse, HttpInterceptorFn, HttpStatusCode } from '@angular/common/http';
import { inject } from '@angular/core';
import { MessageService } from 'primeng/api';
import { catchError, throwError } from 'rxjs';
import { apiErrorMessage, SKIP_ERROR_TOAST } from './api-error';

/** As respostas 401 ficam com o authInterceptor. */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
    const messages = inject(MessageService);

    return next(req).pipe(
        catchError((error: unknown) => {
            if (error instanceof HttpErrorResponse && error.status !== HttpStatusCode.Unauthorized && !req.context.get(SKIP_ERROR_TOAST)) {
                messages.add({ severity: 'error', summary: summaryFor(error.status), detail: apiErrorMessage(error), life: 6000 });
            }
            return throwError(() => error);
        })
    );
};

function summaryFor(status: number): string {
    if (status === 0) return 'Sem conexão';
    if (status >= 500) return 'Erro no servidor';
    return 'Não foi possível concluir';
}
