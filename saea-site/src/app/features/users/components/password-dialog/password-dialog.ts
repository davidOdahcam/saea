import { ChangeDetectionStrategy, Component, computed, DestroyRef, ElementRef, inject, input, linkedSignal, output, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Button } from 'primeng/button';
import { Dialog } from 'primeng/dialog';
import { Message } from 'primeng/message';
import { finalize } from 'rxjs';
import { injectFocusFirstInvalid } from '@/app/core/a11y/focus-first-invalid';
import { apiErrorMessage } from '@/app/core/http/api-error';
import { ManagedUser } from '@/app/features/users/models/user.model';
import { UserService } from '@/app/features/users/services/user.service';
import { PasswordInput } from '@/app/shared/components/password-input/password-input';

@Component({
    selector: 'app-password-dialog',
    imports: [FormsModule, Button, Dialog, Message, PasswordInput],
    template: `
        <p-dialog closeAriaLabel="Fechar" header="Redefinir senha" [modal]="true" [draggable]="false" [visible]="user() !== null" (visibleChange)="$event || closed.emit()" [style]="{ width: '28rem' }" [breakpoints]="{ '640px': '95vw' }">
            <form #form class="password-dialog" (ngSubmit)="save()" novalidate>
                <p class="password-dialog__text">
                    Nova senha de <strong>{{ user()?.fullName }}</strong
                    >. A senha atual deixa de valer.
                </p>
                <div class="password-dialog__field">
                    <label for="new-password">Nova senha</label>
                    <app-password-input
                        inputId="new-password"
                        name="password"
                        autocomplete="new-password"
                        [required]="true"
                        [invalid]="invalidField() === 'password'"
                        [describedBy]="invalidField() === 'password' ? 'password-dialog-error' : null"
                        [ngModel]="password()"
                        (ngModelChange)="password.set($event)"
                    />
                </div>
                <div class="password-dialog__field">
                    <label for="confirm-password">Confirme a nova senha</label>
                    <app-password-input
                        inputId="confirm-password"
                        name="confirmation"
                        autocomplete="new-password"
                        [required]="true"
                        [invalid]="invalidField() === 'confirmation'"
                        [describedBy]="invalidField() === 'confirmation' ? 'password-dialog-error' : null"
                        [ngModel]="confirmation()"
                        (ngModelChange)="confirmation.set($event)"
                    />
                </div>
                @if (submitted() && validation(); as message) {
                    <small id="password-dialog-error" class="password-dialog__error">{{ message }}</small>
                }
                @if (error(); as message) {
                    <p-message severity="error" icon="pi pi-times-circle">{{ message }}</p-message>
                }
                <div class="password-dialog__actions">
                    <p-button label="Cancelar" severity="secondary" [text]="true" [disabled]="saving()" (onClick)="closed.emit()" />
                    <p-button type="submit" label="Redefinir" icon="pi pi-key" [loading]="saving()" />
                </div>
            </form>
        </p-dialog>
    `,
    styles: `
        .password-dialog {
            display: flex;
            flex-direction: column;
            gap: 1rem;
        }
        .password-dialog__text {
            margin: 0;
        }
        .password-dialog__field {
            display: flex;
            flex-direction: column;
            gap: 0.4rem;
        }
        .password-dialog__field label {
            font-weight: 500;
        }
        .password-dialog__error {
            color: var(--saea-error-color);
        }
        .password-dialog__actions {
            display: flex;
            justify-content: flex-end;
            gap: 0.5rem;
        }
    `,
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class PasswordDialog {
    private readonly userService = inject(UserService);
    private readonly destroyRef = inject(DestroyRef);

    readonly user = input<ManagedUser | null>(null);
    readonly done = output<ManagedUser>();
    readonly closed = output<void>();

    protected readonly password = linkedSignal(() => (this.user(), ''));
    protected readonly confirmation = linkedSignal(() => (this.user(), ''));
    protected readonly submitted = linkedSignal(() => (this.user(), false));
    protected readonly error = linkedSignal<string | null>(() => (this.user(), null));
    protected readonly saving = signal(false);

    protected readonly validation = computed(() => {
        if (this.password().length < 8) return 'A senha deve ter pelo menos 8 caracteres.';
        return this.password() === this.confirmation() ? null : 'As senhas não conferem.';
    });

    protected readonly invalidField = computed(() => {
        if (!this.submitted() || !this.validation()) return null;
        return this.password().length < 8 ? 'password' : 'confirmation';
    });

    private readonly form = viewChild<ElementRef<HTMLFormElement>>('form');
    private readonly focusFirstInvalid = injectFocusFirstInvalid(() => this.form()?.nativeElement);

    protected save(): void {
        const user = this.user();
        this.submitted.set(true);
        if (this.validation()) this.focusFirstInvalid();
        if (!user || this.validation() || this.saving()) return;

        this.saving.set(true);
        this.error.set(null);
        this.userService
            .resetPassword(user.id, this.password())
            .pipe(
                finalize(() => this.saving.set(false)),
                takeUntilDestroyed(this.destroyRef)
            )
            .subscribe({
                next: () => this.done.emit(user),
                error: (error: unknown) => this.error.set(apiErrorMessage(error))
            });
    }
}
