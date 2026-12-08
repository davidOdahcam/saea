import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, Observable, shareReplay, throwError } from 'rxjs';
import { Building, CheckInCode, Floor, FloorResources } from '@/app/features/buildings/models/building.model';
import { environment } from '@/environments/environment';

/**
 * Edifícios e andares mudam raramente e ficam em cache durante a sessão; uma requisição que falha não
 * é guardada. Os edifícios da gestão dependem de quem entrou e não ficam em cache.
 */
@Injectable({ providedIn: 'root' })
export class BuildingService {
    private readonly http = inject(HttpClient);
    private readonly baseUrl = `${environment.apiBaseUrl}/buildings`;

    private buildings$?: Observable<Building[]>;
    private readonly floors$ = new Map<string, Observable<Floor[]>>();

    list(): Observable<Building[]> {
        this.buildings$ ??= this.cached(this.http.get<Building[]>(this.baseUrl), () => (this.buildings$ = undefined));
        return this.buildings$;
    }

    listFloors(buildingId: string): Observable<Floor[]> {
        let floors = this.floors$.get(buildingId);
        if (!floors) {
            floors = this.cached(this.http.get<Floor[]>(`${this.baseUrl}/${buildingId}/floors`), () => this.floors$.delete(buildingId));
            this.floors$.set(buildingId, floors);
        }
        return floors;
    }

    listManaged(): Observable<Building[]> {
        return this.http.get<Building[]>(`${environment.apiBaseUrl}/manager/buildings`);
    }

    getFloorResources(buildingId: string, floorId: string): Observable<FloorResources> {
        return this.http.get<FloorResources>(`${this.baseUrl}/${buildingId}/floors/${floorId}/resources`);
    }

    checkInCodes(buildingId: string, floorId: string): Observable<CheckInCode[]> {
        return this.http.get<CheckInCode[]>(`${environment.apiBaseUrl}/manager/buildings/${buildingId}/floors/${floorId}/check-in-codes`);
    }

    private cached<T>(source: Observable<T>, onError: () => void): Observable<T> {
        return source.pipe(
            catchError((error: unknown) => {
                onError();
                return throwError(() => error);
            }),
            shareReplay({ bufferSize: 1, refCount: false })
        );
    }
}
