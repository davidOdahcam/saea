import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Route, Router, UrlSegment, UrlTree } from '@angular/router';
import { StorageKeys } from '@/app/core/layout/storage-keys';
import { UserRole } from '@/app/core/auth/models/auth.model';
import { authGuard, guestGuard, homeRedirectGuard, roleGuard } from './auth.guards';

function signIn(role: UserRole): void {
    sessionStorage.setItem(StorageKeys.session, JSON.stringify({ token: 't', expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString(), user: { id: '1', fullName: 'Ana', email: 'a@saea.ufrrj.br', role } }));
}

function run(guard: typeof authGuard, path = 'member'): boolean | UrlTree {
    return TestBed.runInInjectionContext(() => guard({} as Route, [new UrlSegment(path, {})])) as boolean | UrlTree;
}

function url(result: boolean | UrlTree): string {
    return TestBed.inject(Router).serializeUrl(result as UrlTree);
}

describe('guardas de autenticação', () => {
    beforeEach(() => {
        sessionStorage.clear();
        TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient()] });
    });

    it('authGuard leva ao login guardando o destino quando não há sessão', () => {
        expect(url(run(authGuard))).toBe('/auth/login?returnUrl=%2Fmember');
    });

    it('authGuard libera quem tem sessão válida', () => {
        signIn('Member');

        expect(run(authGuard)).toBe(true);
    });

    it('roleGuard nega o acesso a papéis não permitidos', () => {
        signIn('Member');

        expect(url(run(roleGuard(['Manager', 'Admin'])))).toBe('/auth/access');
    });

    it('roleGuard libera papéis permitidos', () => {
        signIn('Admin');

        expect(run(roleGuard(['Manager', 'Admin']))).toBe(true);
    });

    it('guestGuard tira das telas de login quem já está autenticado', () => {
        signIn('Manager');

        expect(url(run(guestGuard))).toBe('/manager');
    });

    it('guestGuard libera as telas de login para o visitante', () => {
        expect(run(guestGuard)).toBe(true);
    });

    it('homeRedirectGuard leva o visitante ao login', () => {
        expect(url(run(homeRedirectGuard))).toBe('/auth/login');
    });

    it('homeRedirectGuard leva o membro à sua área', () => {
        signIn('Member');

        expect(url(run(homeRedirectGuard))).toBe('/member');
    });

    it('homeRedirectGuard leva o administrador à área de gestão', () => {
        signIn('Admin');

        expect(url(run(homeRedirectGuard))).toBe('/manager');
    });
});
