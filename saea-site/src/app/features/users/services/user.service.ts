import { HttpClient, HttpContext, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { SKIP_ERROR_TOAST } from '@/app/core/http/api-error';
import { CreateUserRequest, ManagedUser, PagedResponse, UpdateUserRequest, UserListQuery } from '@/app/features/users/models/user.model';
import { environment } from '@/environments/environment';

/**
 * Criar, editar e redefinir senha não geram aviso global de erro: os diálogos mostram o motivo junto
 * ao formulário.
 */
@Injectable({ providedIn: 'root' })
export class UserService {
    private readonly http = inject(HttpClient);
    private readonly baseUrl = `${environment.apiBaseUrl}/users`;
    private readonly inline = () => ({ context: new HttpContext().set(SKIP_ERROR_TOAST, true) });

    list(query: UserListQuery): Observable<PagedResponse<ManagedUser>> {
        let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
        if (query.q?.trim()) params = params.set('q', query.q.trim());
        if (query.role) params = params.set('role', query.role);
        if (query.active !== null && query.active !== undefined) params = params.set('active', query.active);
        return this.http.get<PagedResponse<ManagedUser>>(this.baseUrl, { params });
    }

    get(id: string): Observable<ManagedUser> {
        return this.http.get<ManagedUser>(`${this.baseUrl}/${id}`);
    }

    create(request: CreateUserRequest): Observable<ManagedUser> {
        return this.http.post<ManagedUser>(this.baseUrl, request, this.inline());
    }

    update(id: string, request: UpdateUserRequest): Observable<ManagedUser> {
        return this.http.put<ManagedUser>(`${this.baseUrl}/${id}`, request, this.inline());
    }

    activate(id: string): Observable<ManagedUser> {
        return this.http.patch<ManagedUser>(`${this.baseUrl}/${id}/activate`, null);
    }

    deactivate(id: string): Observable<ManagedUser> {
        return this.http.patch<ManagedUser>(`${this.baseUrl}/${id}/deactivate`, null);
    }

    resetPassword(id: string, password: string): Observable<void> {
        return this.http.patch<void>(`${this.baseUrl}/${id}/password`, { password }, this.inline());
    }
}
