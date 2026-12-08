import { HttpErrorResponse, HttpInterceptorFn, HttpStatusCode } from '@angular/common/http';
import { inject } from '@angular/core';
import { MessageService } from 'primeng/api';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '@/app/core/auth/auth.service';
import { environment } from '@/environments/environment';

/**
 * As rotas de autenticação ficam de fora do tratamento do 401: nelas, ele indica credenciais
 * inválidas e é tratado pela própria tela.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
    const auth = inject(AuthService);
    const messages = inject(MessageService);

    const token = auth.token();
    const isApi = req.url.startsWith(environment.apiBaseUrl);
    const isAuthEndpoint = req.url.startsWith(`${environment.apiBaseUrl}/auth/`);
    const request = token && isApi ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;

    return next(request).pipe(
        catchError((error: unknown) => {
            if (error instanceof HttpErrorResponse && error.status === HttpStatusCode.Unauthorized && token && isApi && !isAuthEndpoint) {
                messages.add({ severity: 'warn', summary: 'Sessão encerrada', detail: 'Sua sessão expirou. Entre novamente para continuar.', life: 6000 });
                auth.logout();
            }
            return throwError(() => error);
        })
    );
};
