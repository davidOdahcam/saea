import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { Checkbox } from 'primeng/checkbox';
import { Dialog } from 'primeng/dialog';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { TableModule } from 'primeng/table';
import { Textarea } from 'primeng/textarea';
import { catchError, finalize, forkJoin, map, Observable, of } from 'rxjs';
import { apiErrorMessage } from '@/app/core/http/api-error';
import { ManagedReservation } from '@/app/features/moderation/models/moderation.model';
import { ModerationService } from '@/app/features/moderation/services/moderation.service';
import { reservationCode, reservationPlace, reservationTitle } from '@/app/features/reservations/utils/reservation-display';
import { EmptyState } from '@/app/shared/components/empty-state/empty-state';
import { Loader } from '@/app/shared/components/loader/loader';
import { Breadcrumb, PageHero } from '@/app/shared/components/page-hero/page-hero';
import { foldText } from '@/app/shared/utils/text';

/** Mesmo limite da API. */
const MAX_REASON_LENGTH = 500;

export interface QueueItem {
    reservation: ManagedReservation;
    title: string;
    code: string;
    place: string;
    search: string;
}

@Component({
    selector: 'app-approvals-page',
    imports: [DatePipe, FormsModule, Button, Checkbox, Dialog, IconField, InputIcon, InputText, Message, TableModule, Textarea, EmptyState, Loader, PageHero],
    templateUrl: './approvals.page.html',
    styleUrl: './approvals.page.scss',
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class ApprovalsPage {
    private readonly moderation = inject(ModerationService);
    private readonly messages = inject(MessageService);
    private readonly destroyRef = inject(DestroyRef);

    protected readonly breadcrumb: Breadcrumb[] = [{ label: 'Operação' }, { label: 'Pedidos pendentes' }];
    protected readonly maxReasonLength = MAX_REASON_LENGTH;

    protected readonly queue = signal<ManagedReservation[] | null>(null);
    protected readonly query = signal('');
    protected readonly busyIds = signal<ReadonlySet<string>>(new Set());
    protected readonly selectedIds = signal<ReadonlySet<string>>(new Set());

    protected readonly rejecting = signal<QueueItem[]>([]);
    protected readonly reason = signal('');
    protected readonly rejectError = signal<string | null>(null);
    protected readonly submitting = signal(false);

    private readonly items = computed<QueueItem[]>(() =>
        (this.queue() ?? []).map((reservation) => {
            const title = reservationTitle(reservation);
            const code = reservationCode(reservation);
            const place = reservationPlace(reservation);
            return { reservation, title, code, place, search: foldText([title, code, place, reservation.buildingCode, reservation.userName, reservation.userEmail].join(' ')) };
        })
    );

    protected readonly filtered = computed(() => {
        const query = foldText(this.query().trim());
        return this.items().filter((item) => item.search.includes(query));
    });

    protected readonly selectedItems = computed(() => this.items().filter((item) => this.selectedIds().has(item.reservation.id)));
    protected readonly bulkBusy = computed(() => this.selectedItems().some((item) => this.busyIds().has(item.reservation.id)));
    protected readonly allSelected = computed(() => {
        const visible = this.filtered();
        return visible.length > 0 && visible.every((item) => this.selectedIds().has(item.reservation.id));
    });

    constructor() {
        this.load();
    }

    protected load(): void {
        this.moderation
            .pending()
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe({
                next: (queue) => this.queue.set(queue),
                error: () => this.queue.set([])
            });
    }

    protected isBusy(id: string): boolean {
        return this.busyIds().has(id);
    }

    protected onSelectionChange(items: QueueItem[]): void {
        this.selectedIds.set(new Set(items.map((item) => item.reservation.id)));
    }

    protected clearSelection(): void {
        this.selectedIds.set(new Set());
    }

    protected selectAll(checked: boolean): void {
        this.onSelectionChange(checked ? this.filtered() : []);
    }

    protected approve(items: QueueItem[]): void {
        const ids = items.map((item) => item.reservation.id);
        this.setBusy(ids, true);
        this.decideEach(items, (id) => this.moderation.approve(id))
            .pipe(
                finalize(() => this.setBusy(ids, false)),
                takeUntilDestroyed(this.destroyRef)
            )
            .subscribe(({ done, failed }) => {
                this.removeFromQueue(done.map((item) => item.reservation.id));
                if (failed.length === 0) {
                    const [single] = done;
                    const detail = done.length === 1 ? `${single.title} para ${single.reservation.userName}.` : `${done.length} pedidos aprovados.`;
                    this.messages.add({ severity: 'success', summary: done.length === 1 ? 'Pedido aprovado' : 'Pedidos aprovados', detail, life: 4000 });
                    return;
                }
                this.reportFailures('aprovar', 'aprovados', done.length, failed);
            });
    }

    protected askReject(items: QueueItem[]): void {
        this.reason.set('');
        this.rejectError.set(null);
        this.rejecting.set(items);
    }

    protected closeReject(): void {
        if (!this.submitting()) this.rejecting.set([]);
    }

    protected confirmReject(): void {
        const items = this.rejecting();
        const reason = this.reason().trim();
        if (items.length === 0) return;
        if (!reason) {
            this.rejectError.set('Informe o motivo da rejeição.');
            return;
        }

        this.submitting.set(true);
        this.rejectError.set(null);
        this.decideEach(items, (id) => this.moderation.reject(id, reason))
            .pipe(
                finalize(() => this.submitting.set(false)),
                takeUntilDestroyed(this.destroyRef)
            )
            .subscribe(({ done, failed }) => {
                this.removeFromQueue(done.map((item) => item.reservation.id));
                if (items.length === 1 && failed.length === 1) {
                    this.rejectError.set(failed[0].message);
                    return;
                }

                this.rejecting.set([]);
                if (failed.length === 0) {
                    const detail = done.length === 1 ? `${done[0].reservation.userName} verá o motivo em suas reservas.` : `${done.length} pedidos rejeitados; cada solicitante verá o motivo.`;
                    this.messages.add({ severity: 'success', summary: done.length === 1 ? 'Pedido rejeitado' : 'Pedidos rejeitados', detail, life: 4000 });
                    return;
                }
                this.reportFailures('rejeitar', 'rejeitados', done.length, failed);
            });
    }

    private decideEach(items: QueueItem[], decide: (id: string) => Observable<unknown>): Observable<{ done: QueueItem[]; failed: { item: QueueItem; message: string }[] }> {
        const attempts = items.map((item) =>
            decide(item.reservation.id).pipe(
                map(() => ({ item, error: null as string | null })),
                catchError((error: unknown) => of({ item, error: apiErrorMessage(error) }))
            )
        );
        return forkJoin(attempts).pipe(
            map((results) => ({
                done: results.filter((r) => r.error === null).map((r) => r.item),
                failed: results.filter((r) => r.error !== null).map((r) => ({ item: r.item, message: r.error! }))
            }))
        );
    }

    /** Recarrega a fila, que pode ter mudado (ex.: pedido expirado). */
    private reportFailures(action: string, donePlural: string, doneCount: number, failed: { message: string }[]): void {
        const summary = failed.length === 1 && doneCount === 0 ? `Não foi possível ${action}` : `Alguns pedidos não foram ${donePlural}`;
        const detail = doneCount === 0 && failed.length === 1 ? failed[0].message : `${doneCount} ${donePlural}; ${failed.length} recusado(s): ${failed[0].message}`;
        this.messages.add({ severity: doneCount === 0 ? 'error' : 'warn', summary, detail, life: 8000 });
        this.load();
    }

    private setBusy(ids: string[], busy: boolean): void {
        this.busyIds.update((current) => {
            const next = new Set(current);
            for (const id of ids) {
                if (busy) next.add(id);
                else next.delete(id);
            }
            return next;
        });
    }

    private removeFromQueue(ids: string[]): void {
        this.queue.update((queue) => queue?.filter((r) => !ids.includes(r.id)) ?? null);
        this.selectedIds.update((selected) => new Set([...selected].filter((id) => !ids.includes(id))));
    }
}
