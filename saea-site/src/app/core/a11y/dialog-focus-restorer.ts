import { DOCUMENT } from '@angular/common';
import { DestroyRef, inject, Injectable } from '@angular/core';

/**
 * Devolve o foco ao elemento que abriu um diálogo quando ele fecha (WCAG 2.4.3). O PrimeNG
 * leva o foco para dentro do diálogo ao abrir, mas, ao fechar, deixa-o no body, e quem
 * navega pelo teclado ou por leitor de tela perde o ponto em que estava. Vale para todos
 * os diálogos modais, inclusive os de confirmação, a partir da máscara que o PrimeNG cria.
 */
@Injectable({ providedIn: 'root' })
export class DialogFocusRestorer {
    private readonly document = inject(DOCUMENT);
    private readonly openers = new WeakMap<Element, HTMLElement>();
    private observer?: MutationObserver;

    constructor() {
        inject(DestroyRef).onDestroy(() => this.observer?.disconnect());
    }

    start(): void {
        if (this.observer || typeof MutationObserver === 'undefined') return;
        this.observer = new MutationObserver((mutations) => mutations.forEach((mutation) => this.handle(mutation)));
        this.observer.observe(this.document.body, { childList: true, subtree: true });
    }

    private handle(mutation: MutationRecord): void {
        mutation.addedNodes.forEach((node) => {
            const active = this.document.activeElement;
            if (isDialogMask(node) && active instanceof HTMLElement && active !== this.document.body) this.openers.set(node, active);
        });
        mutation.removedNodes.forEach((node) => {
            if (!isDialogMask(node)) return;
            const opener = this.openers.get(node);
            const active = this.document.activeElement;
            if (opener?.isConnected && (!active || active === this.document.body)) opener.focus();
        });
    }
}

function isDialogMask(node: Node): node is Element {
    return node instanceof Element && node.classList.contains('p-dialog-mask');
}
