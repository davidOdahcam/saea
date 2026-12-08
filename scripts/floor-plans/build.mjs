#!/usr/bin/env node
import { mkdirSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { normalize, publishedName, PUBLISH_DIR, SOURCE_DIR } from './normalize.mjs';
import { optimizeSvg } from './optimize.mjs';

const kilobytes = (text) => `${(Buffer.byteLength(text, 'utf8') / 1024).toFixed(0)} KB`;

mkdirSync(PUBLISH_DIR, { recursive: true });
for (const file of readdirSync(SOURCE_DIR).filter((name) => name.toLowerCase().endsWith('.svg'))) {
    const source = readFileSync(join(SOURCE_DIR, file), 'utf8');
    const published = optimizeSvg(normalize(source));
    writeFileSync(join(PUBLISH_DIR, publishedName(file)), published, 'utf8');
    console.log(`${file}: ${kilobytes(source)} → saea-site/public/floors/${publishedName(file)} (${kilobytes(published)})`);
}
