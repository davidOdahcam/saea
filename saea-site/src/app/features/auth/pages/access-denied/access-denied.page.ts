import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonDirective, ButtonIcon, ButtonLabel } from 'primeng/button';

@Component({
    selector: 'app-access-denied-page',
    imports: [RouterLink, ButtonDirective, ButtonIcon, ButtonLabel],
    template: `
        <main class="flex items-center justify-center min-h-screen px-4">
            <div class="flex flex-col items-center text-center max-w-md">
                <span class="flex items-center justify-center border-2 border-orange-500 rounded-full mb-6" style="width: 3.5rem; height: 3.5rem">
                    <i class="pi pi-lock text-orange-500 text-2xl" aria-hidden="true"></i>
                </span>
                <h1 class="text-surface-900 dark:text-surface-0 font-bold text-3xl mb-3">Acesso negado</h1>
                <p class="text-surface-600 dark:text-surface-200 mb-8">Você não tem permissão para acessar esta área. Se precisar dela, procure a administração da biblioteca.</p>
                <a pButton routerLink="/">
                    <i class="pi pi-home" pButtonIcon aria-hidden="true"></i>
                    <span pButtonLabel>Ir para a minha página inicial</span>
                </a>
            </div>
        </main>
    `
})
export class AccessDeniedPage {}
