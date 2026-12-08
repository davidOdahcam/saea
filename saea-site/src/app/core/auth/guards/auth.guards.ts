import { inject } from '@angular/core';
import { CanMatchFn, Router } from '@angular/router';
import { AuthService } from '@/app/core/auth/auth.service';
import { UserRole } from '@/app/core/auth/models/auth.model';

export const authGuard: CanMatchFn = (_route, segments) => {
    if (inject(AuthService).hasValidSession()) return true;

    const returnUrl = '/' + segments.map((segment) => segment.path).join('/');
    return inject(Router).createUrlTree(['/auth/login'], { queryParams: { returnUrl } });
};

export function roleGuard(allowed: UserRole[]): CanMatchFn {
    return () => {
        const role = inject(AuthService).role();
        return role !== null && allowed.includes(role) ? true : inject(Router).createUrlTree(['/auth/access']);
    };
}

export const guestGuard: CanMatchFn = () => {
    const auth = inject(AuthService);
    return auth.hasValidSession() ? inject(Router).parseUrl(auth.homePath()) : true;
};

export const homeRedirectGuard: CanMatchFn = () => {
    const auth = inject(AuthService);
    return inject(Router).parseUrl(auth.hasValidSession() ? auth.homePath() : '/auth/login');
};
