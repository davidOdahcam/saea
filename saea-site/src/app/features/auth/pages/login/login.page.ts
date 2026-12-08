import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Button } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { injectFocusFirstInvalid } from '@/app/core/a11y/focus-first-invalid';
import { AuthService } from '@/app/core/auth/auth.service';
import { apiErrorMessage } from '@/app/core/http/api-error';
import { AuthCard } from '@/app/features/auth/components/auth-card';
import { safeReturnUrl } from '@/app/features/auth/safe-return-url';
import { PasswordInput } from '@/app/shared/components/password-input/password-input';

@Component({
    selector: 'app-login-page',
    imports: [ReactiveFormsModule, RouterLink, Button, InputText, PasswordInput, Message, AuthCard],
    template: `
        <app-auth-card title="Entrar no SAEA">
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
                    [invalid]="showError('email')"
                    [attr.aria-invalid]="showError('email') || null"
                    [attr.aria-describedby]="showError('email') ? 'email-error' : null"
                />
                @if (showError('email')) {
                    <small id="email-error" class="form-error block mt-1">Informe um e-mail válido.</small>
                }

                <label for="password" class="block text-surface-900 dark:text-surface-0 text-lg font-medium mt-6 mb-2">Senha</label>
                <app-password-input
                    inputId="password"
                    formControlName="password"
                    autocomplete="current-password"
                    placeholder="Sua senha"
                    [required]="true"
                    [invalid]="showError('password')"
                    [describedBy]="showError('password') ? 'password-error' : null"
                />
                @if (showError('password')) {
                    <small id="password-error" class="form-error block mt-1">Informe a senha.</small>
                }
                <div class="flex justify-end mt-3">
                    <a routerLink="/auth/forgot-password" class="text-primary font-medium">Esqueci minha senha</a>
                </div>

                @if (errorMessage()) {
                    <p-message severity="error" styleClass="mt-6" role="alert">{{ errorMessage() }}</p-message>
                }

                <p-button type="submit" label="Entrar" icon="pi pi-sign-in" styleClass="w-full mt-8" [loading]="loading()" />
            </form>

            <div class="text-center text-muted-color mt-8">
                Ainda não tem conta?
                <a routerLink="/auth/register" class="text-primary font-medium">Cadastre-se</a>
            </div>
        </app-auth-card>
    `
})
export class LoginPage {
    private readonly auth = inject(AuthService);
    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute);

    protected readonly loading = signal(false);
    protected readonly errorMessage = signal<string | null>(null);
    private readonly submitted = signal(false);
    private readonly focusFirstInvalid = injectFocusFirstInvalid();

    protected readonly form = inject(NonNullableFormBuilder).group({
        email: ['', [Validators.required, Validators.email]],
        password: ['', Validators.required]
    });

    protected showError(field: 'email' | 'password'): boolean {
        const control = this.form.controls[field];
        return control.invalid && (control.touched || this.submitted());
    }

    protected submit(): void {
        this.submitted.set(true);
        if (this.form.invalid) this.focusFirstInvalid();
        if (this.form.invalid || this.loading()) return;

        this.loading.set(true);
        this.errorMessage.set(null);
        this.auth.login(this.form.getRawValue()).subscribe({
            next: () => {
                const returnUrl = safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl'));
                void this.router.navigateByUrl(returnUrl ?? this.auth.homePath());
            },
            error: (error: unknown) => {
                this.loading.set(false);
                this.errorMessage.set(apiErrorMessage(error));
            }
        });
    }
}
