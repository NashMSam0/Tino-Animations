const origin = 'https://ubuntustories.cc';
const pages: Record<string, { title: string; description: string }> = {
  '/': { title: 'UbuntuStories | African Children’s Books from Zimbabwe', description: 'Discover illustrated African children’s stories from Zimbabwe. Read free storybook previews, listen to narration samples, and explore UbuntuStories.' },
  '/explore': { title: 'African Children’s Books | UbuntuStories', description: 'Browse illustrated African stories for children about family, gratitude, and the choices we make. Find your next book and read a free preview.' },
  '/story/if-only-i-had-known': { title: 'The Last Ordinary Moment | UbuntuStories', description: 'Read a free preview of Tinotenda Mutamiri’s illustrated Zimbabwean story about Tawanda, family, and finding his way back to forgiveness.' },
  '/story/the-debt-deeper-than-an-ocean': { title: 'The Debt Deeper Than an Ocean | UbuntuStories', description: 'Read a free preview of Tinotenda Mutamiri’s illustrated story about Tawanda, gratitude, and the quiet sacrifices that carry a family forward.' },
  '/story/in-search-of-gold-we-lost-diamonds': { title: 'In Search of Gold, We Lost Diamonds | UbuntuStories', description: 'Read the opening preview of an illustrated African story about villagers who search for gold and discover what they stand to lose.' },
  '/audio': { title: 'Listen to African Stories for Children | UbuntuStories', description: 'Try free audio previews of African children’s stories from the UbuntuStories collection.' },
  '/animation': { title: 'Animated African Story Preview | UbuntuStories', description: 'Watch the animated story preview of The Last Ordinary Moment, a story of family and forgiveness set in Zimbabwe.' },
  '/learning': { title: 'Story Activities for Families and Teachers | UbuntuStories', description: 'Explore a family discussion activity on forgiveness inspired by the UbuntuStories illustrated books.' },
};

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
