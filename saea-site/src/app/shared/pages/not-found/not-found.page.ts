import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonDirective, ButtonIcon, ButtonLabel } from 'primeng/button';

@Component({
    selector: 'app-not-found-page',
    imports: [RouterLink, ButtonDirective, ButtonIcon, ButtonLabel],
    template: `
        <main class="flex items-center justify-center min-h-screen px-4">
            <div class="flex flex-col items-center text-center max-w-md">
                <span class="text-primary font-bold text-6xl mb-2">404</span>
                <h1 class="text-surface-900 dark:text-surface-0 font-bold text-3xl mb-3">Página não encontrada</h1>
                <p class="text-surface-600 dark:text-surface-200 mb-8">O endereço acessado não existe ou foi removido. Verifique o link ou volte para a página inicial.</p>
                <a pButton routerLink="/">
                    <i class="pi pi-home" pButtonIcon aria-hidden="true"></i>
                    <span pButtonLabel>Voltar para o início</span>
                </a>
            </div>
        </main>
    `
})
export class NotFoundPage {}
