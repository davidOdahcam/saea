import { DOCUMENT } from '@angular/common';
import { inject, Injectable } from '@angular/core';

export const VLIBRAS_URL = 'https://vlibras.gov.br/app';

export const VLIBRAS_SCRIPT_ID = 'vlibras-plugin';

interface VLibrasGlobal {
    VLibras?: { Widget?: new (rootPath: string) => unknown };
}

/**
 * Widget do VLibras, que traduz para Libras o texto escolhido. O script oficial só entra depois que a
 * página termina de carregar: se o portal do governo estiver lento ou fora do ar, o site abre do
 * mesmo jeito, só sem o botão.
 */
@Injectable({ providedIn: 'root' })
export class VLibrasLoader {
    private readonly document = inject(DOCUMENT);

    start(): void {
        if (this.document.readyState === 'complete') this.load();
        else this.document.defaultView?.addEventListener('load', () => this.load(), { once: true });
    }

    private load(): void {
        if (this.document.getElementById(VLIBRAS_SCRIPT_ID)) return;

        const script = this.document.createElement('script');
        script.id = VLIBRAS_SCRIPT_ID;
        script.src = `${VLIBRAS_URL}/vlibras-plugin.js`;
        script.async = true;
        script.onload = () => {
            const Widget = (this.document.defaultView as VLibrasGlobal | null)?.VLibras?.Widget;
            if (Widget) new Widget(VLIBRAS_URL);
        };
        this.document.body.append(script);
    }
}
