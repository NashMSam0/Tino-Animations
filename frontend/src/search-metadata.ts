import { origin, pages } from './search-pages.mjs';

export function updateSearchMetadata(doc: Document, url: string) {
  const path = new URL(url, origin).pathname.replace(/\/+$/, '') || '/';
  const page = pages[path];
  doc.title = page?.title ?? 'UbuntuStories | Where African Stories Come Alive';
  const meta = (attribute: 'name' | 'property', key: string, value: string) => {
    const el = doc.head.querySelector(`meta[${attribute}="${key}"]`) ?? doc.createElement('meta');
    el.setAttribute(attribute, key);
    el.setAttribute('content', value);
    if (!el.parentNode) doc.head.append(el);
  };
  meta('name', 'description', page?.description ?? 'Explore African children’s stories from UbuntuStories.');
  meta('name', 'robots', page ? 'index, follow' : 'noindex, follow');
  const existing = doc.head.querySelector('link[rel="canonical"]');
  if (!page) { existing?.remove(); return; }
  const canonical = existing ?? doc.createElement('link');
  canonical.setAttribute('rel', 'canonical');
  canonical.setAttribute('href', origin + path);
  if (!canonical.parentNode) doc.head.append(canonical);
  meta('property', 'og:title', page.title);
  meta('property', 'og:description', page.description);
  meta('property', 'og:url', origin + path);
}
