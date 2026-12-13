import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';
import { defineConfig } from 'vite';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);

const htmlInputs = {
  main: path.resolve(__dirname, 'index.html'),
  notFound: path.resolve(__dirname, '404.html'),
  faHome: path.resolve(__dirname, 'fa/index.html'),
  faAbout: path.resolve(__dirname, 'fa/about/index.html'),
  faBlog: path.resolve(__dirname, 'fa/blog/index.html'),
  faBlogDetail: path.resolve(__dirname, 'fa/blog/detail.html'),
  faProjects: path.resolve(__dirname, 'fa/projects/index.html'),
  faProjectDetail: path.resolve(__dirname, 'fa/projects/detail.html'),
  faResume: path.resolve(__dirname, 'fa/resume/index.html'),
  faContact: path.resolve(__dirname, 'fa/contact/index.html'),
  enHome: path.resolve(__dirname, 'en/index.html'),
  enAbout: path.resolve(__dirname, 'en/about/index.html'),
  enBlog: path.resolve(__dirname, 'en/blog/index.html'),
  enBlogDetail: path.resolve(__dirname, 'en/blog/detail.html'),
  enProjects: path.resolve(__dirname, 'en/projects/index.html'),
  enProjectDetail: path.resolve(__dirname, 'en/projects/detail.html'),
  enResume: path.resolve(__dirname, 'en/resume/index.html'),
  enContact: path.resolve(__dirname, 'en/contact/index.html'),
};

export default defineConfig(() => {
  return {
    appType: 'mpa',
    build: {
      rollupOptions: {
        input: htmlInputs,
      },
    },
    plugins: [
      {
        name: 'copy-unbundled-src-assets',
        apply: 'build',
        closeBundle(error) {
          if (error) return;
          const distDir = path.resolve(__dirname, 'dist');
          const srcAssets = path.resolve(__dirname, 'src/assets');
          const distAssets = path.resolve(distDir, 'src/assets');
          if (fs.existsSync(distDir) && fs.existsSync(srcAssets)) {
            fs.cpSync(srcAssets, distAssets, { recursive: true, force: true });
          }
        },
      },
    ],
    resolve: {
      alias: {
        '@': path.resolve(__dirname, '.'),
      },
    },
    server: {
      hmr: process.env.DISABLE_HMR !== 'true',
      watch: process.env.DISABLE_HMR === 'true' ? null : {},
    },
  };
});
