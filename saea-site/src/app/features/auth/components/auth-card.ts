import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UfrrjLogo } from '@/app/shared/components/ufrrj-logo/ufrrj-logo';

/**
 * Abaixo da marca fica a área de não interferência do manual da UFRRJ (a altura das letras "FR",
 * cerca de 27 px a 5rem).
 */
@Component({
    selector: 'app-auth-card',
    imports: [RouterLink, UfrrjLogo],
    template: `
        <main class="bg-surface-50 dark:bg-surface-950 flex flex-col items-center justify-center min-h-screen px-4 py-8">
            <div class="auth-card__border w-full max-w-xl">
                <div class="bg-surface-0 dark:bg-surface-900 py-12 px-6 sm:px-16" style="border-radius: 53px">
                    <div class="text-center mb-8">
                        <div class="flex justify-center mb-8">
                            <app-ufrrj-logo height="5rem" />
                        </div>
                        <h1 class="text-surface-900 dark:text-surface-0 text-3xl font-medium mb-2">{{ title() }}</h1>
                        <p class="text-muted-color font-medium m-0">{{ subtitle() }}</p>
                    </div>
                    <ng-content />
                </div>
            </div>
            <a routerLink="/accessibility" class="auth-card__accessibility text-primary font-medium mt-6">Acessibilidade</a>
        </main>
    `,
    styles: `
        .auth-card__border {
            border-radius: 56px;
            padding: 0.3rem;
            background: linear-gradient(180deg, var(--primary-color) 10%, transparent 30%);
        }
    `
})
export class AuthCard {
    readonly title = input.required<string>();
    readonly subtitle = input('Sistema de Alocação de Espaço Acadêmico');
}
