import { build } from 'esbuild-wasm';
import { copyFile, mkdir } from 'node:fs/promises';
import { resolve } from 'node:path';

const output = resolve('../wwwroot/admin-assets');
await mkdir(output, { recursive: true });
await Promise.all([
    copyFile('node_modules/admin-lte/dist/css/adminlte.min.css', resolve(output, 'adminlte.css')),
    copyFile('node_modules/admin-lte/LICENSE', resolve(output, 'LICENSE-AdminLTE.txt')),
    copyFile('node_modules/@milkdown/crepe/LICENSE', resolve(output, 'LICENSE-Milkdown.txt')),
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
