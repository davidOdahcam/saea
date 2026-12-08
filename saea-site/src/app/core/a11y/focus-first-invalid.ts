import { afterNextRender, ElementRef, inject, Injector } from '@angular/core';

/**
 * Leva o foco ao primeiro campo com `aria-invalid="true"` depois que a tela mostra os erros, para que
 * quem usa teclado ou leitor de tela caia no campo a corrigir e ouça a mensagem ligada a ele (WCAG
 * 3.3.1). Deve ser chamada na criação do componente.
 */
export function injectFocusFirstInvalid(container?: () => Element | null | undefined): () => void {
    const host = inject<ElementRef<HTMLElement>>(ElementRef);
    const injector = inject(Injector);
    return () =>
        afterNextRender(
            () => {
                const scope = container?.() ?? host.nativeElement;
                scope.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus();
            },
            { injector }
        );
}
