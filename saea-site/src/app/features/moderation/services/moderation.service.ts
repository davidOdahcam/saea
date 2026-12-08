import { HttpClient, HttpContext, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { SKIP_ERROR_TOAST } from '@/app/core/http/api-error';
import { ManagedReservation } from '@/app/features/moderation/models/moderation.model';
import { environment } from '@/environments/environment';

/**
 * As decisões não geram aviso global de erro: a tela mostra o resultado, inclusive quando decide
 * vários pedidos de uma vez.
 */
@Injectable({ providedIn: 'root' })
export class ModerationService {
    private readonly http = inject(HttpClient);
    private readonly baseUrl = `${environment.apiBaseUrl}/manager/reservations`;
    private readonly decisionContext = () => new HttpContext().set(SKIP_ERROR_TOAST, true);

    pending(): Observable<ManagedReservation[]> {
        return this.http.get<ManagedReservation[]>(`${this.baseUrl}/pending`);
    }

    approved(from: Date | null = null, to: Date | null = null): Observable<ManagedReservation[]> {
        let params = new HttpParams();
        if (from) params = params.set('from', from.toISOString());
        if (to) params = params.set('to', to.toISOString());
        return this.http.get<ManagedReservation[]>(this.baseUrl, { params });
    }

    approve(id: string): Observable<ManagedReservation> {
        return this.http.post<ManagedReservation>(`${this.baseUrl}/${id}/approve`, null, { context: this.decisionContext() });
    }

    reject(id: string, reason: string): Observable<ManagedReservation> {
        return this.http.post<ManagedReservation>(`${this.baseUrl}/${id}/reject`, { reason }, { context: this.decisionContext() });
    }

    revoke(id: string, reason: string): Observable<ManagedReservation> {
        return this.http.post<ManagedReservation>(`${this.baseUrl}/${id}/revoke`, { reason }, { context: this.decisionContext() });
    }
}
