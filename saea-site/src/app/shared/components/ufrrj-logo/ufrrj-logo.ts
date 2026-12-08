import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { LayoutService } from '@/app/core/layout/layout.service';

/**
 * Versão 1 da assinatura do manual da UFRRJ, que pede a colorida sobre fundos claros e a negativa
 * sobre fundos escuros: a imagem acompanha o tema. A redução máxima dessa versão é de 3 cm de
 * largura (cerca de 113 px), o que pede uma altura de pelo menos 40 px: 3rem com a fonte-base de
 * 14 px do layout.
 */
@Component({
    selector: 'app-ufrrj-logo',
    template: `<img class="ufrrj-logo" [src]="src()" [alt]="alt()" [style.height]="height()" />`,
    styles: `
        :host {
            display: inline-flex;
            flex-shrink: 0;
        }
        .ufrrj-logo {
            display: block;
            width: auto;
            aspect-ratio: 232.79 / 80.84;
        }
    `,
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class UfrrjLogo {
    private readonly layout = inject(LayoutService);

    readonly alt = input('Universidade Federal Rural do Rio de Janeiro (UFRRJ)');
    readonly height = input('3rem');

    protected readonly src = computed(() => (this.layout.isDarkTheme() ? 'brand/ufrrj-logo-negative.svg' : 'brand/ufrrj-logo.svg'));
}
