#!/usr/bin/env node
/**
 * Normaliza as plantas exportadas do Adobe Illustrator para o formato usado pelo site.
 *
 * Para cada elemento com id (nome da camada no Illustrator):
 *   - remove o id (exceto o do <svg>);
 *   - nomes repetidos, que o Illustrator exporta com sufixo numérico
 *     (ex.: "STRUCTURE_00000145…_"), viram data-name="STRUCTURE";
 *   - camadas "ROOM-<código>" viram data-component="ROOM" e data-identification="<código>";
 *   - camadas "DESK-<tipo>-<número>" viram data-component="DESK" e
 *     data-identification="<tipo>-<número>".
 *
 * Uso:
 *   node normalize.mjs                       normaliza source/*.svg em ../../saea-site/public/floors
 *   node normalize.mjs <entrada> <saída>     normaliza um único arquivo
 */
import { mkdirSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { DOMParser, XMLSerializer } from '@xmldom/xmldom';

const HERE = dirname(fileURLToPath(import.meta.url));
export const SOURCE_DIR = join(HERE, 'source');
export const PUBLISH_DIR = join(HERE, '..', '..', 'saea-site', 'public', 'floors');

const ILLUSTRATOR_SUFFIX = /^(.*)_(\d+)_$/;
const ROOM = /^(ROOM)-([A-Z]{2}P\d{2}[A-Z]\d{3})/;
const DESK = /^(DESK)-([A-Z]{4})-(\d{5})/;

export function normalize(svgText) {
    const doc = new DOMParser().parseFromString(svgText, 'image/svg+xml');
    const elements = doc.getElementsByTagName('*');

    for (let i = 0; i < elements.length; i++) {
        const element = elements[i];
        const id = element.getAttribute('id');
        if (!id) continue;

        if (element.tagName !== 'svg') element.removeAttribute('id');

        const suffixed = ILLUSTRATOR_SUFFIX.exec(id);
        if (suffixed) {
            element.setAttribute('data-name', suffixed[1].replace('x5F', ''));
        }

        const room = ROOM.exec(id);
        if (room) {
            element.setAttribute('data-component', room[1]);
            element.setAttribute('data-identification', room[2]);
            continue;
        }

        const desk = DESK.exec(id);
        if (desk) {
            element.setAttribute('data-component', desk[1]);
            element.setAttribute('data-identification', `${desk[2]}-${desk[3]}`);
        }
    }

    return new XMLSerializer().serializeToString(doc);
}

export function publishedName(sourceFile) {
    return sourceFile.toLowerCase();
}

function main(args) {
    if (args.length === 2) {
        writeFileSync(args[1], normalize(readFileSync(args[0], 'utf8')), 'utf8');
        console.log(`Normalizado: ${args[0]} → ${args[1]}`);
        return;
    }

    mkdirSync(PUBLISH_DIR, { recursive: true });
    for (const file of readdirSync(SOURCE_DIR).filter((name) => name.toLowerCase().endsWith('.svg'))) {
        const output = join(PUBLISH_DIR, publishedName(file));
        writeFileSync(output, normalize(readFileSync(join(SOURCE_DIR, file), 'utf8')), 'utf8');
        console.log(`Normalizado: source/${file} → saea-site/public/floors/${publishedName(file)}`);
    }
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) {
    main(process.argv.slice(2));
}
