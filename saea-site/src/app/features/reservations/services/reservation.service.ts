import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { SKIP_ERROR_TOAST } from '@/app/core/http/api-error';
import { AttendanceStanding, CreateReservationRequest, FloorAvailability, Reservation } from '@/app/features/reservations/models/reservation.model';
import { environment } from '@/environments/environment';

@Injectable({ providedIn: 'root' })
export class ReservationService {
    private readonly http = inject(HttpClient);
    private readonly baseUrl = `${environment.apiBaseUrl}/reservations`;

    /** A tela de reserva mostra o motivo de um período recusado junto aos filtros, por isso o erro não vira aviso global. */
    availability(buildingId: string, floorId: string, start: Date, durationMinutes: number): Observable<FloorAvailability> {
        return this.http.post<FloorAvailability>(`${environment.apiBaseUrl}/buildings/${buildingId}/floors/${floorId}/availability`, { start: start.toISOString(), durationMinutes }, { context: new HttpContext().set(SKIP_ERROR_TOAST, true) });
    }

    /** O motivo de uma recusa é mostrado no próprio diálogo de confirmação. */
    create(request: CreateReservationRequest): Observable<Reservation> {
        return this.http.post<Reservation>(this.baseUrl, request, { context: new HttpContext().set(SKIP_ERROR_TOAST, true) });
    }

    mine(): Observable<Reservation[]> {
        return this.http.get<Reservation[]>(`${this.baseUrl}/mine`);
    }

    cancel(id: string): Observable<Reservation> {
        return this.http.post<Reservation>(`${this.baseUrl}/${id}/cancel`, null);
    }

    /** A página de check-in mostra o motivo de uma recusa. */
    checkIn(code: string): Observable<Reservation> {
        return this.http.post<Reservation>(`${this.baseUrl}/check-in`, { code }, { context: new HttpContext().set(SKIP_ERROR_TOAST, true) });
    }

    /** Sem aviso global, pois é uma informação complementar. */
    standing(): Observable<AttendanceStanding> {
        return this.http.get<AttendanceStanding>(`${this.baseUrl}/mine/standing`, { context: new HttpContext().set(SKIP_ERROR_TOAST, true) });
    }
}
