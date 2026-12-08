import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Button } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { injectFocusFirstInvalid } from '@/app/core/a11y/focus-first-invalid';
import { AuthService } from '@/app/core/auth/auth.service';
import { apiErrorMessage } from '@/app/core/http/api-error';
import { AuthCard } from '@/app/features/auth/components/auth-card';

/**
 * A confirmação é a mesma com ou sem conta para o e-mail, como a resposta da API, para não revelar
 * quais e-mails estão cadastrados.
 */
@Component({
    selector: 'app-forgot-password-page',
    imports: [ReactiveFormsModule, RouterLink, Button, InputText, Message, AuthCard],
    template: `
        <app-auth-card title="Recuperar senha">
            @if (sentTo(); as email) {
                <p-message severity="success" role="status">
                    <span>
                        Se houver uma conta ativa com o e-mail <strong>{{ email }}</strong
                        >, enviamos para ele um link para criar uma nova senha. O link vale por 30 minutos.
                    </span>
                </p-message>
                <div class="text-muted-color mt-6">Não chegou? Confira a caixa de spam ou lixo eletrônico. Se precisar, peça outro link daqui a um minuto.</div>
                <p-button label="Pedir outro link" icon="pi pi-refresh" [outlined]="true" styleClass="w-full mt-8" (onClick)="sentTo.set(null)" />
            } @else {
                <div class="text-muted-color mb-6">Informe o e-mail da sua conta. Vamos enviar um link para você criar uma nova senha.</div>
                <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
                    <label for="email" class="block text-surface-900 dark:text-surface-0 text-lg font-medium mb-2">E-mail</label>
                    <input
                        pInputText
                        id="email"
                        type="email"
                        formControlName="email"
                        autocomplete="email"
                        placeholder="seu.email@saea.ufrrj.br"
                        class="w-full"
                        required
                        [invalid]="showError()"
                        [attr.aria-invalid]="showError() || null"
                        [attr.aria-describedby]="showError() ? 'email-error' : null"
                    />
                    @if (showError()) {
                        <small id="email-error" class="form-error block mt-1">Informe um e-mail válido.</small>
                    }

                    @if (errorMessage()) {
                        <p-message severity="error" styleClass="mt-6" role="alert">{{ errorMessage() }}</p-message>
                    }

                    <p-button type="submit" label="Enviar link" icon="pi pi-envelope" styleClass="w-full mt-8" [loading]="loading()" />
                </form>
            }

            <div class="text-center text-muted-color mt-8">
                Lembrou a senha?
                <a routerLink="/auth/login" class="text-primary font-medium">Entrar</a>
            </div>
        </app-auth-card>
    `
})
export class ForgotPasswordPage {
    private readonly auth = inject(AuthService);

    protected readonly loading = signal(false);
    protected readonly errorMessage = signal<string | null>(null);
    protected readonly sentTo = signal<string | null>(null);
    private readonly submitted = signal(false);
    private readonly focusFirstInvalid = injectFocusFirstInvalid();

    protected readonly form = inject(NonNullableFormBuilder).group({
        email: ['', [Validators.required, Validators.email]]
    });

    protected showError(): boolean {
        const control = this.form.controls.email;
        return control.invalid && (control.touched || this.submitted());
    }

    protected submit(): void {
        this.submitted.set(true);
        if (this.form.invalid) this.focusFirstInvalid();
        if (this.form.invalid || this.loading()) return;

        const email = this.form.getRawValue().email.trim();
        this.loading.set(true);
        this.errorMessage.set(null);
        this.auth.requestPasswordReset({ email }).subscribe({
            next: () => {
                this.loading.set(false);
                this.sentTo.set(email);
            },
            error: (error: unknown) => {
                this.loading.set(false);
                this.errorMessage.set(apiErrorMessage(error));
            }
        });
    }
}
