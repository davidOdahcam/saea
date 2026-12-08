import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, InjectionToken, linkedSignal, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ConfirmationService, MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { ConfirmDialog } from 'primeng/confirmdialog';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { InputText } from 'primeng/inputtext';
import { Select } from 'primeng/select';
import { TableLazyLoadEvent, TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { catchError, debounceTime, distinctUntilChanged, finalize, map, Observable, of, startWith, switchMap } from 'rxjs';
import { ConfirmDialogRole } from '@/app/core/a11y/confirm-dialog-role';
import { AuthService } from '@/app/core/auth/auth.service';
import { ROLE_LABELS, UserRole } from '@/app/core/auth/models/auth.model';
import { Building } from '@/app/features/buildings/models/building.model';
import { BuildingService } from '@/app/features/buildings/services/building.service';
import { PasswordDialog } from '@/app/features/users/components/password-dialog/password-dialog';
import { UserDialog } from '@/app/features/users/components/user-dialog/user-dialog';
import { ManagedUser, PagedResponse, UserListQuery } from '@/app/features/users/models/user.model';
import { UserService } from '@/app/features/users/services/user.service';
import { EmptyState } from '@/app/shared/components/empty-state/empty-state';
import { Breadcrumb, PageHero } from '@/app/shared/components/page-hero/page-hero';

export const USER_SEARCH_DEBOUNCE_MS = new InjectionToken<number>('USER_SEARCH_DEBOUNCE_MS', { factory: () => 300 });

const PAGE_SIZE = 20;

interface UsersState {
    loading: boolean;
    data: PagedResponse<ManagedUser> | null;
}

@Component({
    selector: 'app-users-page',
    imports: [DatePipe, FormsModule, Button, ConfirmDialog, ConfirmDialogRole, IconField, InputIcon, InputText, Select, TableModule, Tag, EmptyState, PageHero, PasswordDialog, UserDialog],
    providers: [ConfirmationService],
    templateUrl: './users.page.html',
    styleUrl: './users.page.scss',
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class UsersPage {
    private readonly userService = inject(UserService);
    private readonly confirmation = inject(ConfirmationService);
    private readonly messages = inject(MessageService);
    private readonly destroyRef = inject(DestroyRef);
    private readonly debounceMs = inject(USER_SEARCH_DEBOUNCE_MS);

    private readonly auth = inject(AuthService);
    private readonly buildingService = inject(BuildingService);

    protected readonly buildings = toSignal(this.buildingService.list().pipe(catchError(() => of<Building[]>([]))), { initialValue: [] });

    protected readonly selfId = computed(() => this.auth.user()?.id ?? null);

    protected readonly breadcrumb: Breadcrumb[] = [{ label: 'Administração' }, { label: 'Usuários' }];
    protected readonly pageSize = PAGE_SIZE;
    protected readonly roleOptions: { label: string; value: UserRole | null }[] = [{ label: 'Todos os papéis', value: null }, ...(['Member', 'Manager', 'Admin'] as UserRole[]).map((role) => ({ label: ROLE_LABELS[role], value: role }))];
    protected readonly statusOptions: { label: string; value: boolean | null }[] = [
        { label: 'Todas as situações', value: null },
        { label: 'Ativos', value: true },
        { label: 'Inativos', value: false }
    ];

    protected readonly search = signal('');
    private readonly debouncedSearch = toSignal(
        toObservable(this.search).pipe(
            debounceTime(this.debounceMs),
            map((text) => text.trim()),
            distinctUntilChanged()
        ),
        { initialValue: '' }
    );
    protected readonly role = signal<UserRole | null>(null);
    protected readonly active = signal<boolean | null>(null);

    protected readonly page = linkedSignal<string, number>({
        source: computed(() => JSON.stringify([this.debouncedSearch(), this.role(), this.active()])),
        computation: () => 1
    });

    /** Muda para consultar de novo a mesma página (ex.: depois de uma ação na tabela). */
    protected readonly version = signal(0);

    private readonly query = computed<UserListQuery & { version: number }>(() => ({
        q: this.debouncedSearch(),
        role: this.role(),
        active: this.active(),
        page: this.page(),
        pageSize: PAGE_SIZE,
        version: this.version()
    }));

    protected readonly state = toSignal(
        toObservable(this.query).pipe(
            distinctUntilChanged((a, b) => JSON.stringify(a) === JSON.stringify(b)),
            switchMap((query) => this.load(query))
        ),
        { initialValue: { loading: true, data: null } as UsersState }
    );

    protected readonly rows = computed(() =>
        (this.state().data?.items ?? []).map((user) => ({
            user,
            roleLabel: ROLE_LABELS[user.role],
            buildingName: user.buildingId ? (this.buildings().find((b) => b.id === user.buildingId)?.name ?? null) : null,
            roleSeverity: (user.role === 'Admin' ? 'contrast' : user.role === 'Manager' ? 'info' : 'secondary') as 'contrast' | 'info' | 'secondary'
        }))
    );
    protected readonly total = computed(() => this.state().data?.total ?? 0);
    protected readonly first = computed(() => (this.page() - 1) * PAGE_SIZE);

    protected readonly dialogOpen = signal(false);
    protected readonly editing = signal<ManagedUser | null>(null);
    protected readonly passwordFor = signal<ManagedUser | null>(null);
    protected readonly togglingId = signal<string | null>(null);

    protected openCreate(): void {
        this.editing.set(null);
        this.dialogOpen.set(true);
    }

    protected openEdit(user: ManagedUser): void {
        this.editing.set(user);
        this.dialogOpen.set(true);
    }

    protected onSaved(user: ManagedUser): void {
        const created = this.editing() === null;
        this.dialogOpen.set(false);
        this.messages.add({ severity: 'success', summary: created ? 'Usuário cadastrado' : 'Usuário atualizado', detail: `${user.fullName} (${user.email}).`, life: 4000 });
        this.reload();
    }

    protected onPasswordReset(user: ManagedUser): void {
        this.passwordFor.set(null);
        this.messages.add({ severity: 'success', summary: 'Senha redefinida', detail: `Informe a nova senha a ${user.fullName}.`, life: 5000 });
    }

    protected askToggle(user: ManagedUser): void {
        const activate = !user.isActive;
        this.confirmation.confirm({
            header: activate ? 'Ativar usuário' : 'Inativar usuário',
            message: activate ? `${user.fullName} voltará a conseguir entrar no sistema.` : `${user.fullName} deixará de conseguir entrar no sistema até ser ativado de novo.`,
            icon: 'pi pi-exclamation-triangle',
            acceptLabel: activate ? 'Ativar' : 'Inativar',
            rejectLabel: 'Cancelar',
            acceptButtonProps: { severity: activate ? 'primary' : 'danger' },
            rejectButtonProps: { severity: 'secondary', text: true },
            accept: () => this.toggle(user, activate)
        });
    }

    private toggle(user: ManagedUser, activate: boolean): void {
        this.togglingId.set(user.id);
        (activate ? this.userService.activate(user.id) : this.userService.deactivate(user.id))
            .pipe(
                finalize(() => this.togglingId.set(null)),
                takeUntilDestroyed(this.destroyRef)
            )
            .subscribe({
                next: (updated) => {
                    this.messages.add({ severity: 'success', summary: activate ? 'Usuário ativado' : 'Usuário inativado', detail: updated.fullName, life: 4000 });
                    this.reload();
                }
            });
    }

    protected onLazyLoad(event: TableLazyLoadEvent): void {
        const page = Math.floor((event.first ?? 0) / (event.rows ?? PAGE_SIZE)) + 1;
        if (page !== this.page()) this.page.set(page);
    }

    protected reload(): void {
        this.version.update((v) => v + 1);
    }

    private load(query: UserListQuery): Observable<UsersState> {
        return this.userService.list(query).pipe(
            map((data): UsersState => ({ loading: false, data })),
            catchError(() => of<UsersState>({ loading: false, data: { items: [], total: 0, page: query.page, pageSize: query.pageSize } })),
            startWith<UsersState>({ loading: true, data: this.state?.()?.data ?? null })
        );
    }
}
