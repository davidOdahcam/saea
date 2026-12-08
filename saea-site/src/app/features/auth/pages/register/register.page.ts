import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Button } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { injectFocusFirstInvalid } from '@/app/core/a11y/focus-first-invalid';
import { AuthService } from '@/app/core/auth/auth.service';
import { apiErrorMessage } from '@/app/core/http/api-error';
import { AuthCard } from '@/app/features/auth/components/auth-card';
import { PASSWORD_MAX, PASSWORD_MIN, passwordsMatch } from '@/app/features/auth/password-rules';
import { PasswordInput } from '@/app/shared/components/password-input/password-input';

/** Mesmos limites validados pela API. */
const NAME_MIN = 3;
const NAME_MAX = 120;

@Component({
    selector: 'app-register-page',
    imports: [ReactiveFormsModule, RouterLink, Button, InputText, PasswordInput, Message, AuthCard],
    template: `
        <app-auth-card title="Criar conta">
            <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
                <label for="fullName" class="block text-surface-900 dark:text-surface-0 text-lg font-medium mb-2">Nome completo</label>
                <input
                    pInputText
                    id="fullName"
                    formControlName="fullName"
                    autocomplete="name"
                    class="w-full"
                    required
                    [invalid]="showError('fullName')"
                    [attr.aria-invalid]="showError('fullName') || null"
                    [attr.aria-describedby]="showError('fullName') ? 'fullName-error' : null"
                />
                @if (showError('fullName')) {
                    <small id="fullName-error" class="form-error block mt-1">Informe o nome completo (de {{ nameMin }} a {{ nameMax }} caracteres).</small>
                }

                <label for="email" class="block text-surface-900 dark:text-surface-0 text-lg font-medium mt-6 mb-2">E-mail</label>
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
                <app-password-input inputId="password" formControlName="password" autocomplete="new-password" [required]="true" [invalid]="showError('password')" describedBy="password-rule" />
                <small id="password-rule" class="block mt-1" [class.form-error]="showError('password')" [class.text-muted-color]="!showError('password')">A senha deve ter de {{ passwordMin }} a {{ passwordMax }} caracteres.</small>

                <label for="confirmPassword" class="block text-surface-900 dark:text-surface-0 text-lg font-medium mt-6 mb-2">Confirme a senha</label>
                <app-password-input inputId="confirmPassword" formControlName="confirmPassword" autocomplete="new-password" [required]="true" [invalid]="showMismatch()" [describedBy]="showMismatch() ? 'confirmPassword-error' : null" />
                @if (showMismatch()) {
                    <small id="confirmPassword-error" class="form-error block mt-1">As senhas não conferem.</small>
                }

                @if (errorMessage()) {
                    <p-message severity="error" styleClass="mt-6" role="alert">{{ errorMessage() }}</p-message>
                }

                <p-button type="submit" label="Criar conta" icon="pi pi-user-plus" styleClass="w-full mt-8" [loading]="loading()" />
            </form>

            <div class="text-center text-muted-color mt-8">
                Já tem conta?
                <a routerLink="/auth/login" class="text-primary font-medium">Entrar</a>
            </div>
        </app-auth-card>
    `
})
export class RegisterPage {
    private readonly auth = inject(AuthService);
    private readonly router = inject(Router);

    protected readonly nameMin = NAME_MIN;
    protected readonly nameMax = NAME_MAX;
    protected readonly passwordMin = PASSWORD_MIN;
    protected readonly passwordMax = PASSWORD_MAX;

    protected readonly loading = signal(false);
    protected readonly errorMessage = signal<string | null>(null);
    private readonly submitted = signal(false);
    private readonly focusFirstInvalid = injectFocusFirstInvalid();

    protected readonly form = inject(NonNullableFormBuilder).group(
        {
            fullName: ['', [Validators.required, Validators.minLength(NAME_MIN), Validators.maxLength(NAME_MAX)]],
            email: ['', [Validators.required, Validators.email]],
            password: ['', [Validators.required, Validators.minLength(PASSWORD_MIN), Validators.maxLength(PASSWORD_MAX)]],
            confirmPassword: ['', Validators.required]
        },
        { validators: passwordsMatch }
    );

    protected showError(field: 'fullName' | 'email' | 'password'): boolean {
        const control = this.form.controls[field];
        return control.invalid && (control.touched || this.submitted());
    }

    protected showMismatch(): boolean {
        const control = this.form.controls.confirmPassword;
        return (control.touched || this.submitted()) && (control.invalid || this.form.hasError('passwordMismatch'));
    }

    protected submit(): void {
        this.submitted.set(true);
        if (this.form.invalid) this.focusFirstInvalid();
        if (this.form.invalid || this.loading()) return;

        const { fullName, email, password } = this.form.getRawValue();
        this.loading.set(true);
        this.errorMessage.set(null);
        this.auth.register({ fullName: fullName.trim(), email: email.trim(), password }).subscribe({
            next: () => void this.router.navigateByUrl(this.auth.homePath()),
            error: (error: unknown) => {
                this.loading.set(false);
                this.errorMessage.set(apiErrorMessage(error));
            }
        });
    }
}
