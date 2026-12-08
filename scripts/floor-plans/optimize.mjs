/**
 * Otimização das plantas com o SVGO, preservando a convenção que o site usa
 * (ver normalize.mjs): atributos data-*, classes do <style> interno,
 * hierarquia de grupos e viewBox.
 */
import { optimize } from 'svgo';

export const svgoConfig = {
    multipass: true,
    plugins: [
        {
            name: 'preset-default',
            params: {
                overrides: {
                    inlineStyles: false,
                    collapseGroups: false,
                    moveElemsAttrsToGroup: false,
                    moveGroupAttrsToElems: false,
                    mergePaths: false
                }
            }
        }
    ]
};

export function optimizeSvg(svgText) {
    return optimize(svgText, svgoConfig).data;
}
