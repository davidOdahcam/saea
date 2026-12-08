import { ChangeDetectionStrategy, Component, computed, DestroyRef, ElementRef, inject, input, linkedSignal, output, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Button } from 'primeng/button';
import { Dialog } from 'primeng/dialog';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Select } from 'primeng/select';
import { finalize } from 'rxjs';
import { injectFocusFirstInvalid } from '@/app/core/a11y/focus-first-invalid';
import { ROLE_LABELS, UserRole } from '@/app/core/auth/models/auth.model';
import { apiErrorMessage } from '@/app/core/http/api-error';
import { Building } from '@/app/features/buildings/models/building.model';
import { ManagedUser } from '@/app/features/users/models/user.model';
import { UserService } from '@/app/features/users/services/user.service';
import { PasswordInput } from '@/app/shared/components/password-input/password-input';

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

@Component({
    selector: 'app-user-dialog',
    imports: [FormsModule, Button, Dialog, InputText, Message, PasswordInput, Select],
    templateUrl: './user-dialog.html',
    styleUrl: './user-dialog.scss',
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class UserDialog {
    private readonly userService = inject(UserService);
    private readonly destroyRef = inject(DestroyRef);

    readonly visible = input(false);
    readonly user = input<ManagedUser | null>(null);
    readonly isSelf = input(false);
    readonly buildings = input<Building[]>([]);

    readonly saved = output<ManagedUser>();
    readonly closed = output<void>();

    protected readonly roleOptions = (['Member', 'Manager', 'Admin'] as UserRole[]).map((role) => ({ label: ROLE_LABELS[role], value: role }));
    protected readonly editing = computed(() => this.user() !== null);

    private readonly opening = computed(() => ({ visible: this.visible(), user: this.user() }));
    protected readonly fullName = linkedSignal(() => this.opening().user?.fullName ?? '');
    protected readonly email = linkedSignal(() => (this.opening(), ''));
    protected readonly password = linkedSignal(() => (this.opening(), ''));
    protected readonly role = linkedSignal<UserRole>(() => this.opening().user?.role ?? 'Member');
    protected readonly buildingId = linkedSignal<string | null>(() => {
        const buildings = this.buildings();
        return this.opening().user?.buildingId ?? (buildings.length === 1 ? buildings[0].id : null);
    });
    protected readonly isManager = computed(() => this.role() === 'Manager');
    protected readonly submitted = linkedSignal(() => (this.opening(), false));
    protected readonly error = linkedSignal<string | null>(() => (this.opening(), null));
    protected readonly saving = signal(false);

    protected readonly nameError = computed(() => {
        const length = this.fullName().trim().length;
        return length < 3 || length > 120 ? 'Informe o nome completo, com 3 a 120 caracteres.' : null;
    });
    protected readonly emailError = computed(() => (!this.editing() && !EMAIL_PATTERN.test(this.email().trim()) ? 'Informe um e-mail válido.' : null));
    protected readonly passwordError = computed(() => (!this.editing() && this.password().length < 8 ? 'A senha deve ter pelo menos 8 caracteres.' : null));
    protected readonly buildingError = computed(() => (this.isManager() && !this.buildingId() ? 'Escolha o edifício em que o gestor vai atuar.' : null));

    private readonly form = viewChild<ElementRef<HTMLFormElement>>('form');
    private readonly focusFirstInvalid = injectFocusFirstInvalid(() => this.form()?.nativeElement);

    protected save(): void {
        this.submitted.set(true);
        const invalid = this.nameError() || this.emailError() || this.passwordError() || this.buildingError();
        if (invalid) this.focusFirstInvalid();
        if (invalid || this.saving()) return;

        const user = this.user();
        const buildingId = this.isManager() ? this.buildingId() : null;
        const request$ = user
            ? this.userService.update(user.id, { fullName: this.fullName().trim(), role: this.role(), buildingId })
            : this.userService.create({ fullName: this.fullName().trim(), email: this.email().trim(), password: this.password(), role: this.role(), buildingId });

        this.saving.set(true);
        this.error.set(null);
        request$
            .pipe(
                finalize(() => this.saving.set(false)),
                takeUntilDestroyed(this.destroyRef)
            )
            .subscribe({
                next: (saved) => this.saved.emit(saved),
                error: (error: unknown) => this.error.set(apiErrorMessage(error))
            });
    }
}
