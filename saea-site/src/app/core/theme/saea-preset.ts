import { definePreset } from '@primeuix/themes';
import Aura from '@primeuix/themes/aura';

function messageText(color: string) {
    return { color, simple: { color }, outlined: { color } };
}

/**
 * Paleta gerada por palette('#14387F') do PrimeUIX a partir do azul Rural, a cor principal do
 * Manual de Identidade Visual da UFRRJ (2020, seção 3.2), que fica no tom 500. O manual também
 * traz RGB 0 67 136 para o azul; vale o hexadecimal, que é o mesmo usado no portal da UFRRJ.
 */
const AZUL_RURAL = {
    50: '#f3f5f9',
    100: '#c7cfe0',
    200: '#9aa9c8',
    300: '#6d84b0',
    400: '#415e97',
    500: '#14387f',
    600: '#11306c',
    700: '#0e2759',
    800: '#0b1f46',
    900: '#081633',
    950: '#050e20'
};

/**
 * Tema Aura com as cores da UFRRJ e contraste ajustado à WCAG 2.1 AA. A cor primária é o
 * azul Rural: no modo claro, botões, links e o item ativo do menu usam o próprio azul (11:1 sobre o
 * branco); no escuro, usam o tom 200 (7,5:1 sobre os cartões e 6,3:1 sobre o realce de passagem do
 * mouse), porque o 400, padrão do Aura no modo escuro, fica em 2,8:1 com um azul tão escuro. Os
 * botões de perigo (cancelar, rejeitar, revogar, inativar) saem do vermelho 500 (3,8:1): 600 quando
 * preenchidos e 700 nas variantes de texto e de contorno. O texto das opções não marcadas dos
 * botões de alternância também fica mais escuro. Nas mensagens e nos avisos (toasts), o texto de
 * sucesso, alerta e erro passa do tom 600 ao 700 no modo claro (de 2,9 a 4,4:1 para 4,8 a 5,9:1
 * sobre o fundo claro da severidade), e o de erro e informação, do 500 ao 400 no escuro (de 4,0:1
 * para 5,4 e 5,7:1 sobre os cartões).
 */
export const SaeaPreset = definePreset(Aura, {
    semantic: {
        primary: AZUL_RURAL,
        colorScheme: {
            light: {
                primary: { color: '{primary.500}', contrastColor: '#ffffff', hoverColor: '{primary.600}', activeColor: '{primary.700}' }
            },
            dark: {
                primary: { color: '{primary.200}', contrastColor: '{surface.900}', hoverColor: '{primary.100}', activeColor: '{primary.50}' }
            }
        }
    },
    components: {
        button: {
            colorScheme: {
                light: {
                    root: {
                        danger: {
                            background: '{red.600}',
                            hoverBackground: '{red.700}',
                            activeBackground: '{red.800}',
                            borderColor: '{red.600}',
                            hoverBorderColor: '{red.700}',
                            activeBorderColor: '{red.800}'
                        }
                    },
                    outlined: { danger: { color: '{red.700}' } },
                    text: { danger: { color: '{red.700}' } }
                }
            }
        },
        togglebutton: {
            colorScheme: {
                light: {
                    root: { color: '{surface.600}' }
                }
            }
        },
        message: {
            colorScheme: {
                light: { success: messageText('{green.700}'), warn: messageText('{yellow.700}'), error: messageText('{red.700}') },
                dark: { info: messageText('{blue.400}'), error: messageText('{red.400}') }
            }
        },
        toast: {
            colorScheme: {
                light: { success: { color: '{green.700}' }, warn: { color: '{yellow.700}' }, error: { color: '{red.700}' } },
                dark: { info: { color: '{blue.400}' }, error: { color: '{red.400}' } }
            }
        }
    }
});
