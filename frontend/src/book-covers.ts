const storyCovers: Readonly<Record<string, string>> = {
  'tawanda-story': '/covers/last-ordinary-moment-illustrated.jpg',
  'debt-ocean': '/covers/debt-deeper-than-an-ocean-illustrated.jpg',
  'gold-diamonds': '/covers/in-search-of-gold-illustrated.jpg',
};

export function storyCoverUrl(id: string): string {
  return storyCovers[id] ?? '';
}
