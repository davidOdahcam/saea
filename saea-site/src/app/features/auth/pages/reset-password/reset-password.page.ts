import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { Message } from 'primeng/message';
import { injectFocusFirstInvalid } from '@/app/core/a11y/focus-first-invalid';
import { AuthService } from '@/app/core/auth/auth.service';
import { apiErrorCode, apiErrorMessage } from '@/app/core/http/api-error';
import { AuthCard } from '@/app/features/auth/components/auth-card';
import { PASSWORD_MAX, PASSWORD_MIN, passwordsMatch } from '@/app/features/auth/password-rules';
import { PasswordInput } from '@/app/shared/components/password-input/password-input';

const INVALID_LINK = 'auth.password_reset_invalid_link';

/**
 * O token vem depois do "#" do endereço (/auth/reset-password#token=...), parte que o navegador não
 * envia ao servidor e que, por isso, não fica nos logs de acesso.
 */
@Component({
    selector: 'app-reset-password-page',
    imports: [ReactiveFormsModule, RouterLink, Button, PasswordInput, Message, AuthCard],
    template: `
        <app-auth-card title="Criar nova senha">
            @if (!token) {
                <p-message severity="error" role="alert">Este link de recuperação está incompleto. Abra de novo o link do e-mail ou peça um novo.</p-message>
                <a routerLink="/auth/forgot-password" class="block text-center text-primary font-medium mt-6">Pedir um novo link</a>
            } @else {
                <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
                    <label for="password" class="block text-surface-900 dark:text-surface-0 text-lg font-medium mb-2">Nova senha</label>
                    <app-password-input inputId="password" formControlName="password" autocomplete="new-password" [required]="true" [invalid]="showError()" describedBy="password-rule" />
                    <small id="password-rule" class="block mt-1" [class.form-error]="showError()" [class.text-muted-color]="!showError()">A senha deve ter de {{ passwordMin }} a {{ passwordMax }} caracteres.</small>

                    <label for="confirmPassword" class="block text-surface-900 dark:text-surface-0 text-lg font-medium mt-6 mb-2">Confirme a nova senha</label>
                    <app-password-input inputId="confirmPassword" formControlName="confirmPassword" autocomplete="new-password" [required]="true" [invalid]="showMismatch()" [describedBy]="showMismatch() ? 'confirmPassword-error' : null" />
                    @if (showMismatch()) {
                        <small id="confirmPassword-error" class="form-error block mt-1">As senhas não conferem.</small>
                    }

                    @if (errorMessage()) {
                        <p-message severity="error" styleClass="mt-6" role="alert">{{ errorMessage() }}</p-message>
                        @if (linkInvalid()) {
                            <a routerLink="/auth/forgot-password" class="block text-center text-primary font-medium mt-4">Pedir um novo link</a>
                        }
                    }

                    <p-button type="submit" label="Salvar nova senha" icon="pi pi-check" styleClass="w-full mt-8" [loading]="loading()" />
                </form>
            }

            <div class="text-center text-muted-color mt-8">
                Lembrou a senha?
                <a routerLink="/auth/login" class="text-primary font-medium">Entrar</a>
            </div>
        </app-auth-card>
    `
})
export class ResetPasswordPage {
    private readonly auth = inject(AuthService);
    private readonly router = inject(Router);
    private readonly messages = inject(MessageService);

    protected readonly token = new URLSearchParams(inject(ActivatedRoute).snapshot.fragment ?? '').get('token');
    protected readonly passwordMin = PASSWORD_MIN;
    protected readonly passwordMax = PASSWORD_MAX;

    protected readonly loading = signal(false);
    protected readonly errorMessage = signal<string | null>(null);
    protected readonly linkInvalid = signal(false);
    private readonly submitted = signal(false);
    private readonly focusFirstInvalid = injectFocusFirstInvalid();

    protected readonly form = inject(NonNullableFormBuilder).group(
        {
            password: ['', [Validators.required, Validators.minLength(PASSWORD_MIN), Validators.maxLength(PASSWORD_MAX)]],
            confirmPassword: ['', Validators.required]
        },
        { validators: passwordsMatch }
    );

    protected showError(): boolean {
        const control = this.form.controls.password;
        return control.invalid && (control.touched || this.submitted());
    }

    protected showMismatch(): boolean {
        const control = this.form.controls.confirmPassword;
        return (control.touched || this.submitted()) && (control.invalid || this.form.hasError('passwordMismatch'));
    }

    protected submit(): void {
        this.submitted.set(true);
        if (this.form.invalid) this.focusFirstInvalid();
        if (!this.token || this.form.invalid || this.loading()) return;

        this.loading.set(true);
        this.errorMessage.set(null);
        this.auth.resetPassword({ token: this.token, password: this.form.getRawValue().password }).subscribe({
            next: () => {
                this.messages.add({ severity: 'success', summary: 'Senha alterada', detail: 'Entre com a nova senha.', life: 6000 });
                void this.router.navigate(['/auth/login']);
            },
            error: (error: unknown) => {
                this.loading.set(false);
                this.errorMessage.set(apiErrorMessage(error));
                this.linkInvalid.set(apiErrorCode(error) === INVALID_LINK);
            }
        });
    }
}
