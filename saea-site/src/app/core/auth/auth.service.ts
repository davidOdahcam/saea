import { HttpClient, HttpContext } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { ForgotPasswordRequest, LoginRequest, NewPasswordRequest, RegisterRequest, Session, UserRole } from '@/app/core/auth/models/auth.model';
import { SKIP_ERROR_TOAST } from '@/app/core/http/api-error';
import { StorageKeys } from '@/app/core/layout/storage-keys';
import { environment } from '@/environments/environment';

/**
 * A sessão fica no sessionStorage: vale só na aba em que a pessoa entrou, resiste ao recarregamento e
 * termina quando a aba é fechada.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
    private readonly http = inject(HttpClient);
    private readonly router = inject(Router);
    private readonly baseUrl = `${environment.apiBaseUrl}/auth`;

    private readonly session = signal<Session | null>(null);
    private expirationTimer?: ReturnType<typeof setTimeout>;

    readonly token = computed(() => this.session()?.token ?? null);
    readonly user = computed(() => this.session()?.user ?? null);
    readonly role = computed<UserRole | null>(() => this.user()?.role ?? null);
    readonly isAuthenticated = computed(() => this.session() !== null);

    constructor() {
        this.restore();
    }

    /** As telas de visitante (login, cadastro e recuperação de senha) exibem os erros por conta própria. */
    login(request: LoginRequest): Observable<Session> {
        return this.http.post<Session>(`${this.baseUrl}/login`, request, { context: this.inlineErrors() }).pipe(tap((session) => this.start(session)));
    }

    register(request: RegisterRequest): Observable<Session> {
        return this.http.post<Session>(`${this.baseUrl}/register`, request, { context: this.inlineErrors() }).pipe(tap((session) => this.start(session)));
    }

    requestPasswordReset(request: ForgotPasswordRequest): Observable<void> {
        return this.http.post<void>(`${this.baseUrl}/forgot-password`, request, { context: this.inlineErrors() });
    }

    /** Não abre sessão: a pessoa entra em seguida pelo login. */
    resetPassword(request: NewPasswordRequest): Observable<void> {
        return this.http.post<void>(`${this.baseUrl}/reset-password`, request, { context: this.inlineErrors() });
    }

    logout(): void {
        this.clear();
        void this.router.navigate(['/auth/login']);
    }

    /** Também encerra a sessão vencida. */
    hasValidSession(now: Date = new Date()): boolean {
        const current = this.session();
        if (!current) return false;
        if (this.isExpired(current, now)) {
            this.clear();
            return false;
        }
        return true;
    }

    homePath(): string {
        switch (this.role()) {
            case 'Member':
                return '/member';
            case 'Manager':
            case 'Admin':
                return '/manager';
            default:
                return '/auth/login';
        }
    }

    private start(session: Session): void {
        this.session.set(session);
        try {
            sessionStorage.setItem(StorageKeys.session, JSON.stringify(session));
        } catch {
            // Sem persistência: a sessão dura até a página ser recarregada.
        }
        this.scheduleExpiration(session);
    }

    private clear(): void {
        clearTimeout(this.expirationTimer);
        this.session.set(null);
        try {
            sessionStorage.removeItem(StorageKeys.session);
        } catch {
            // Nada a remover.
        }
    }

    private restore(): void {
        this.discardLegacySession();
        try {
            const raw = sessionStorage.getItem(StorageKeys.session);
            if (!raw) return;
            const saved = JSON.parse(raw) as Session;
            if (saved?.token && saved.user && !this.isExpired(saved, new Date())) {
                this.session.set(saved);
                this.scheduleExpiration(saved);
            } else {
                sessionStorage.removeItem(StorageKeys.session);
            }
        } catch {
            // Sessão salva ilegível: começa sem sessão.
        }
    }

    /** Versões anteriores guardavam a sessão no localStorage: o token que tiver ficado lá é apagado. */
    private discardLegacySession(): void {
        try {
            localStorage.removeItem(StorageKeys.session);
        } catch {
            // Armazenamento indisponível: não há o que apagar.
        }
    }

    private scheduleExpiration(session: Session): void {
        clearTimeout(this.expirationTimer);
        const remaining = new Date(session.expiresAtUtc).getTime() - Date.now();
        this.expirationTimer = setTimeout(() => this.logout(), Math.max(0, Math.min(remaining, 2_147_483_647)));
    }

    private isExpired(session: Session, now: Date): boolean {
        return new Date(session.expiresAtUtc).getTime() <= now.getTime();
    }

    private inlineErrors(): HttpContext {
        return new HttpContext().set(SKIP_ERROR_TOAST, true);
    }
}
