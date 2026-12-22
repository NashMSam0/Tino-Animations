import { readFile, writeFile, mkdir } from 'node:fs/promises';
import { join } from 'node:path';
import { origin, pages } from '../src/search-pages.mjs';

const out = 'dist/tino/browser';
const shell = await readFile(join(out, 'index.html'), 'utf8');
const esc = value => value.replace(/[&<>"']/g, ch => ({'&':'&amp;', '<':'&lt;', '>':'&gt;', '"':'&quot;', "'":'&#39;'})[ch]);
const files = Object.entries(pages).filter(([path]) => path !== '/');
await mkdir(join(out, '_public-pages'), { recursive: true });
for (const [path, page] of files) {
  const canonical = origin + path;
  const tags = [
    `<link rel="canonical" href="${esc(canonical)}">`,
    '<meta property="og:site_name" content="UbuntuStories">',
    `<meta property="og:title" content="${esc(page.title)}">`,
    `<meta property="og:description" content="${esc(page.description)}">`,
    `<meta property="og:url" content="${esc(canonical)}">`,
  ].join('');
  const html = shell
    .replace(/<script type="application\/ld\+json">.*?<\/script>/s, '')
    .replace(/<title>.*?<\/title>/s, () => `<title>${esc(page.title)}</title>`)
    .replace(/<meta\s+name="description"\s+content="[^"]*"\s*\/?>/i,
      () => `<meta name="description" content="${esc(page.description)}">`)
    .replace('</head>', () => tags + '</head>')
    .replace(/<app-root(?:\s[^>]*)?>[\s\S]*?<\/app-root>/i, () => {
      const heading = page.title.replace(/ \| UbuntuStories$/, '');
      return `<app-root><main><h1>${esc(heading)}</h1><p>${esc(page.description)}</p><p><a href="/">UbuntuStories home</a> · <a href="/explore">Browse books</a></p></main></app-root>`;
    });
  await writeFile(join(out, '_public-pages', path.slice(1).replaceAll('/', '-') + '.html'), html);
}
