import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, Observable, shareReplay, throwError } from 'rxjs';
import { SKIP_ERROR_TOAST } from '@/app/core/http/api-error';

/** Cada planta é baixada uma vez por sessão; uma falha não fica em cache. */
@Injectable({ providedIn: 'root' })
export class FloorPlanService {
    private readonly http = inject(HttpClient);
    private readonly plans = new Map<string, Observable<string>>();

    load(svgKey: string): Observable<string> {
        let plan = this.plans.get(svgKey);
        if (!plan) {
            plan = this.http.get(`/floors/${encodeURIComponent(svgKey)}.svg`, { responseType: 'text', context: new HttpContext().set(SKIP_ERROR_TOAST, true) }).pipe(
                catchError((error: unknown) => {
                    this.plans.delete(svgKey);
                    return throwError(() => error);
                }),
                shareReplay({ bufferSize: 1, refCount: false })
            );
            this.plans.set(svgKey, plan);
        }
        return plan;
    }
}
