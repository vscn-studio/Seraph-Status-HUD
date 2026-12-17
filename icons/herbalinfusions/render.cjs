const { readFileSync, writeFileSync, readdirSync, mkdirSync } = require('node:fs');
const { Resvg } = require('@resvg/resvg-js');

process.chdir(__dirname);
mkdirSync('png', { recursive: true });
const inputs = readdirSync('svg').filter(name => name.endsWith('.svg')).sort();
for (const name of inputs) {
    const source = readFileSync('svg/' + name);
    const image = new Resvg(source, { shapeRendering: 1, font: { loadSystemFonts: false } }).render();
    if (image.width !== 48 || image.height !== 48) throw Error('Expected 48x48 for ' + name);
    const file = 'png/' + name.replace(/\.svg$/, '.png');
    const data = image.asPng();
    if (process.argv.includes('--check')) {
        if (!readFileSync(file).equals(data)) throw Error('Re-export ' + file);
    } else writeFileSync(file, data);
}
console.log(inputs.length + ' SVG / PNG pairs');
