import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
    selector: 'app-footer',
    imports: [RouterLink],
    template: `
        <footer id="rodape" class="layout-footer" tabindex="-1">
            <span>&copy; {{ year }} SAEA — Sistema de Alocação de Espaço Acadêmico</span>
            <span aria-hidden="true">·</span>
            <a routerLink="/accessibility" class="text-primary font-medium">Acessibilidade</a>
        </footer>
    `
})
export class AppFooter {
    protected readonly year = new Date().getFullYear();
}
