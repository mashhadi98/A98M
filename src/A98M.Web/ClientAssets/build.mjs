import { build } from 'esbuild';
import { copyFile, mkdir, readFile, writeFile } from 'node:fs/promises';
import { resolve } from 'node:path';

const output = resolve('../wwwroot/admin-assets');
const publicOutput = resolve('../wwwroot/public-assets');
const fonts = [
    { packageName: 'vazirmatn', family: 'Vazirmatn', styles: ['index'] },
    { packageName: 'dm-sans', family: 'DM Sans', styles: ['standard', 'standard-italic'] },
    { packageName: 'jetbrains-mono', family: 'JetBrains Mono', styles: ['index'] },
    { packageName: 'plus-jakarta-sans', family: 'Plus Jakarta Sans', styles: ['index'] }
];
const fontFiles = resolve(publicOutput, 'files');
await mkdir(output, { recursive: true });
await mkdir(fontFiles, { recursive: true });
await Promise.all([
    copyFile('node_modules/bootstrap/dist/css/bootstrap.min.css', resolve(publicOutput, 'bootstrap.min.css')),
    copyFile('node_modules/bootstrap/dist/css/bootstrap.rtl.min.css', resolve(publicOutput, 'bootstrap.rtl.min.css')),
    copyFile('node_modules/bootstrap/LICENSE', resolve(publicOutput, 'LICENSE-Bootstrap.txt')),
    ...fonts.map(async ({ packageName, family, styles }) => {
        const source = `node_modules/@fontsource-variable/${packageName}`;
        const sheets = await Promise.all(styles.map(style => readFile(`${source}/${style}.css`, 'utf8')));
        const css = sheets.join('\n').replace(/font-family: '[^']+';/g, `font-family: '${family}';`);
        const files = new Set([...css.matchAll(/url\(\.\/files\/([^)]*)\)/g)].map(match => match[1]));
        await Promise.all([
            writeFile(resolve(publicOutput, `${packageName}.css`), css),
            copyFile(`${source}/LICENSE`, resolve(publicOutput, `LICENSE-${packageName}.txt`)),
            ...[...files].map(file => copyFile(`${source}/files/${file}`, resolve(fontFiles, file)))
        ]);
    }),
    copyFile('node_modules/admin-lte/dist/css/adminlte.min.css', resolve(output, 'adminlte.css')),
    copyFile('node_modules/admin-lte/LICENSE', resolve(output, 'LICENSE-AdminLTE.txt')),
    copyFile('node_modules/@milkdown/crepe/LICENSE', resolve(output, 'LICENSE-Milkdown.txt')),
    copyFile('node_modules/highlight.js/LICENSE', resolve(publicOutput, 'LICENSE-Highlight.js.txt')),
    build({
        entryPoints: { blog: 'blog.js' },
        outdir: publicOutput,
        bundle: true,
        minify: true,
        platform: 'browser',
        format: 'esm',
        target: ['es2022'],
        legalComments: 'linked'
    }),
    build({
        entryPoints: { admin: 'admin.js', editor: 'editor.js' },
        outdir: output,
        bundle: true,
        minify: true,
        platform: 'browser',
        format: 'esm',
        target: ['es2022'],
        legalComments: 'linked',
        loader: { '.woff': 'file', '.woff2': 'file', '.ttf': 'file', '.svg': 'file' }
    })
]);
