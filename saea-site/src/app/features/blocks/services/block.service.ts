import { HttpClient, HttpContext, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { SKIP_ERROR_TOAST } from '@/app/core/http/api-error';
import { AffectedReservationsResult, Block, BlockScope, CreateBlockRequest } from '@/app/features/blocks/models/block.model';
import { ManagedReservation } from '@/app/features/moderation/models/moderation.model';
import { environment } from '@/environments/environment';

/**
 * A criação, a prévia e o tratamento das reservas afetadas não geram aviso global de erro: a tela de
 * novo bloqueio mostra o motivo junto ao formulário.
 */
@Injectable({ providedIn: 'root' })
export class BlockService {
    private readonly http = inject(HttpClient);
    private readonly baseUrl = `${environment.apiBaseUrl}/manager/blocks`;
    private readonly inline = () => ({ context: new HttpContext().set(SKIP_ERROR_TOAST, true) });

    list(includeExpired = false): Observable<Block[]> {
        return this.http.get<Block[]>(this.baseUrl, { params: new HttpParams().set('includeExpired', includeExpired) });
    }

    create(request: CreateBlockRequest): Observable<Block> {
        return this.http.post<Block>(this.baseUrl, request, this.inline());
    }

    end(id: string): Observable<Block> {
        return this.http.post<Block>(`${this.baseUrl}/${id}/end`, null);
    }

    preview(scope: BlockScope): Observable<ManagedReservation[]> {
        return this.http.post<ManagedReservation[]>(`${this.baseUrl}/preview`, scope, this.inline());
    }

    affected(id: string): Observable<ManagedReservation[]> {
        return this.http.get<ManagedReservation[]>(`${this.baseUrl}/${id}/affected-reservations`);
    }

    resolveAffected(id: string): Observable<AffectedReservationsResult> {
        return this.http.post<AffectedReservationsResult>(`${this.baseUrl}/${id}/affected-reservations/resolve`, null, this.inline());
    }
}
