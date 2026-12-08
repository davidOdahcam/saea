import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UfrrjLogo } from '@/app/shared/components/ufrrj-logo/ufrrj-logo';

interface Shortcut {
    keys: string;
    action: string;
}

/** Exigida pelo eMAG (Modelo de Acessibilidade em Governo Eletrônico). */
@Component({
    selector: 'app-accessibility-page',
    imports: [RouterLink, UfrrjLogo],
    template: `
        <div class="accessibility bg-surface-50 dark:bg-surface-950 min-h-screen px-4 py-8">
            <header class="accessibility__header">
                <a routerLink="/" class="accessibility__brand">
                    <app-ufrrj-logo alt="UFRRJ" height="3rem" />
                    <span>SAEA</span>
                </a>
            </header>

            <main id="conteudo" class="accessibility__card bg-surface-0 dark:bg-surface-900">
                <h1 class="accessibility__title">Acessibilidade</h1>
                <p>
                    O SAEA segue as Diretrizes de Acessibilidade para Conteúdo Web (WCAG 2.1, nível AA) e as recomendações do Modelo de Acessibilidade em Governo Eletrônico (eMAG), adotado pelo governo federal. Abaixo estão os recursos que o sistema
                    oferece.
                </p>

                <h2>Atalhos de teclado</h2>
                <p>Nas páginas internas, depois de entrar no sistema, os atalhos levam direto a cada parte da página. No Firefox, use Alt+Shift com o número; no Safari, Control+Option com o número.</p>
                <table class="accessibility__table">
                    <caption class="sr-only">
                        Atalhos das páginas internas
                    </caption>
                    <thead>
                        <tr>
                            <th scope="col">Teclas</th>
                            <th scope="col">O que fazem</th>
                        </tr>
                    </thead>
                    <tbody>
                        @for (shortcut of pageShortcuts; track shortcut.keys) {
                            <tr>
                                <td>
                                    <kbd>{{ shortcut.keys }}</kbd>
                                </td>
                                <td>{{ shortcut.action }}</td>
                            </tr>
                        }
                    </tbody>
                </table>
                <p>Os mesmos destinos aparecem como links no início de cada página, visíveis ao apertar Tab.</p>

                <h2>Planta do andar</h2>
                <p>A planta pode ser usada só com o teclado. Com o foco nela:</p>
                <table class="accessibility__table">
                    <caption class="sr-only">
                        Teclas da planta
                    </caption>
                    <thead>
                        <tr>
                            <th scope="col">Teclas</th>
                            <th scope="col">O que fazem</th>
                        </tr>
                    </thead>
                    <tbody>
                        @for (shortcut of mapShortcuts; track shortcut.keys) {
                            <tr>
                                <td>
                                    <kbd>{{ shortcut.keys }}</kbd>
                                </td>
                                <td>{{ shortcut.action }}</td>
                            </tr>
                        }
                    </tbody>
                </table>
                <p>
                    Toda sala ou mesa da planta também está na lista ao lado dela, com busca e filtro, que pode ser usada no lugar da planta, inclusive com leitor de tela. A situação dos espaços não depende só da cor: os indisponíveis têm listras, e
                    o escolhido, contorno.
                </p>

                <h2>Libras</h2>
                <p>
                    O botão do VLibras, à direita da tela, abre um intérprete virtual que traduz para a Língua Brasileira de Sinais os textos do sistema. O VLibras é uma ferramenta do governo federal; saiba mais em
                    <a href="https://vlibras.gov.br" target="_blank" rel="noopener" class="text-primary font-medium">vlibras.gov.br<span class="sr-only"> (abre em nova aba)</span></a
                    >.
                </p>

                <h2>Leitores de tela</h2>
                <ul>
                    <li>Cada página tem título próprio e regiões marcadas (topo, menu, conteúdo e rodapé).</li>
                    <li>Ao trocar de página, o foco vai para o conteúdo novo.</li>
                    <li>Os erros dos formulários ficam ligados aos campos, e o foco vai ao primeiro campo a corrigir.</li>
                    <li>Avisos de sucesso ou de erro são anunciados assim que aparecem.</li>
                    <li>Ao fechar um diálogo, o foco volta para onde estava.</li>
                </ul>

                <h2>Aparência</h2>
                <ul>
                    <li>O botão da lua (ou do sol), no topo, alterna entre os temas claro e escuro; os dois têm contraste adequado.</li>
                    <li>O sistema funciona com o zoom do navegador em até 200% e em telas a partir de 320 pixels de largura, sem rolagem lateral.</li>
                    <li>Quem pede menos movimento nas configurações do sistema operacional não vê animações.</li>
                </ul>

                <h2>Encontrou uma barreira?</h2>
                <p>Se algo no SAEA impedir ou dificultar o seu uso, procure a administração da Biblioteca Central para que o problema seja corrigido.</p>

                <a routerLink="/" class="accessibility__back text-primary font-medium"><i class="pi pi-arrow-left" aria-hidden="true"></i> Voltar ao SAEA</a>
            </main>
        </div>
    `,
    styles: `
        .accessibility {
            display: flex;
            flex-direction: column;
            align-items: center;
            gap: 1.5rem;
        }

        .accessibility__header,
        .accessibility__card {
            width: 100%;
            max-width: 52rem;
        }

        .accessibility__brand {
            display: inline-flex;
            align-items: center;
            gap: 1rem;
            color: var(--text-color);
            font-size: 1.5rem;
            font-weight: 500;
            border-radius: var(--content-border-radius);
        }

        .accessibility__card {
            padding: 2rem;
            border: 1px solid var(--surface-border);
            border-radius: var(--content-border-radius);
            line-height: 1.6;

            &:focus {
                outline: none;
            }

            h2 {
                margin: 2rem 0 0.75rem;
                font-size: 1.25rem;
                font-weight: 600;
            }

            p,
            ul {
                margin: 0 0 0.75rem;
            }

            ul {
                padding-left: 1.25rem;
                list-style: disc;
            }
        }

        .accessibility__title {
            margin: 0 0 1rem;
            font-size: 2rem;
            font-weight: 700;
        }

        .accessibility__table {
            width: 100%;
            margin: 0 0 0.75rem;
            border-collapse: collapse;

            th,
            td {
                padding: 0.5rem 0.75rem;
                border-bottom: 1px solid var(--surface-border);
                text-align: left;
                vertical-align: top;
            }

            th {
                color: var(--text-color-secondary);
                font-size: 0.875rem;
                font-weight: 600;
            }

            td:first-child {
                width: 40%;
            }
        }

        kbd {
            padding: 0.1rem 0.4rem;
            border: 1px solid var(--surface-border);
            border-radius: 0.25rem;
            background: var(--surface-ground);
            font-family: inherit;
            font-size: 0.875rem;
            white-space: nowrap;
        }

        .accessibility__back {
            display: inline-flex;
            align-items: center;
            gap: 0.5rem;
            margin-top: 1.5rem;
        }

        @media (max-width: 575.98px) {
            .accessibility__card {
                padding: 1.25rem;
            }

            kbd {
                white-space: normal;
            }
        }
    `
})
export class AccessibilityPage {
    protected readonly pageShortcuts: Shortcut[] = [
        { keys: 'Alt + 1', action: 'Ir para o conteúdo da página.' },
        { keys: 'Alt + 2', action: 'Ir para o menu (no celular, abre o menu).' },
        { keys: 'Alt + 4', action: 'Ir para o rodapé, onde fica o link para esta página.' },
        { keys: 'Esc', action: 'Fechar diálogos, o menu aberto no celular e a dica da planta.' }
    ];

    protected readonly mapShortcuts: Shortcut[] = [
        { keys: 'Tab', action: 'Passar pelas salas e mesas disponíveis.' },
        { keys: 'Enter ou Espaço', action: 'Escolher a sala ou mesa em foco.' },
        { keys: '+ e −', action: 'Ampliar e reduzir a planta.' },
        { keys: 'Setas', action: 'Mover a planta ampliada.' },
        { keys: '0', action: 'Voltar ao tamanho original.' }
    ];
}
