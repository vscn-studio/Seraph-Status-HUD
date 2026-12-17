const { createHash } = require('node:crypto');
const { readFileSync, writeFileSync } = require('node:fs');
const { join } = require('node:path');
const { Resvg } = require('../herbalinfusions/node_modules/@resvg/resvg-js');

for (const provider of ['HansJack', 'slowtox', 'downed', 'progressivebleeding', 'smokescent']) {
    const assets = join(__dirname, '../../assets/seraphstatushud/textures/gui/status', provider.toLowerCase());
    const manifest = join(assets, 'attribution.json');
    const credits = JSON.parse(readFileSync(manifest, 'utf8'));
    const check = process.argv.includes('--check');
    const sha256 = data => createHash('sha256').update(data).digest('hex');

    for (const icon of credits.files) {
        const source = readFileSync(join(__dirname, '../..', icon.source));
        const image = new Resvg(source, { shapeRendering: 1, font: { loadSystemFonts: false } }).render();
        if (image.width !== 48 || image.height !== 48) throw Error('Expected 48x48 for ' + icon.source);
        const png = image.asPng();
        for (const dir of [join(__dirname, provider), assets]) {
            const path = join(dir, icon.file);
            if (!check) writeFileSync(path, png);
            else if (!readFileSync(path).equals(png)) throw Error('Re-export ' + path);
        }
        const hashes = { sourceSha256: sha256(source), sha256: sha256(png) };
        if (check && (icon.sourceSha256 !== hashes.sourceSha256 || icon.sha256 !== hashes.sha256)) {
            throw Error('Stale hashes for ' + icon.file);
        }
        Object.assign(icon, hashes);
    }
    if (!check) writeFileSync(manifest, JSON.stringify(credits, null, 2) + '\n');
    console.log(credits.files.length + ' ' + provider + ' SVG / PNG pairs');
}
