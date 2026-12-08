import { afterNextRender, Directive, ElementRef, inject } from '@angular/core';

/**
 * Contorna um defeito do PrimeNG: o `p-confirmdialog` escreve `role="alertdialog"` também no
 * elemento do `p-dialog` interno, que fica na página vazio e sem nome mesmo com o diálogo fechado,
 * e os leitores de tela podem anunciá-lo como uma caixa de diálogo (regra aria-dialog-name do axe).
 * O papel continua no painel do diálogo aberto, que leva o título como nome.
 */
// eslint-disable-next-line @angular-eslint/directive-selector -- vale para todo p-confirmdialog, sem marcação extra
@Directive({ selector: 'p-confirmdialog' })
export class ConfirmDialogRole {
    private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

    constructor() {
        afterNextRender(() => this.host.nativeElement.querySelector(':scope > p-dialog[role]')?.removeAttribute('role'));
    }
}
