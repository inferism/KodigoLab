export interface LabEquipment {
  id: string;
  slug: string;
  title: string;
  language: string;
  tags: string[];
  summary: string;
  runtimeNote?: string;
  path: string;
  status: 'ready' | 'wip';
}

export function getLanguages(items: LabEquipment[]): string[] {
  const seen = new Set<string>();
  for (const item of items) {
    const lang = item.language.trim();
    if (lang) seen.add(lang);
  }
  return Array.from(seen).sort((a, b) => a.localeCompare(b));
}

export function filterEquipment(
  items: LabEquipment[],
  query: string,
  language: string
): LabEquipment[] {
  const normalizedQuery = query.trim().toLowerCase();
  const normalizedLang = language.trim().toLowerCase();

  return items.filter((item) => {
    if (normalizedLang && normalizedLang !== 'all') {
      if (item.language.toLowerCase() !== normalizedLang) return false;
    }

    if (!normalizedQuery) return true;

    const haystack = [
      item.id,
      item.title,
      item.language,
      item.summary,
      item.runtimeNote ?? '',
      ...item.tags
    ]
      .join(' ')
      .toLowerCase();

    return haystack.includes(normalizedQuery);
  });
}

export function parseCatalog(data: unknown): LabEquipment[] {
  if (!Array.isArray(data)) {
    throw new Error('Equipment catalog must be a JSON array.');
  }

  return data.map((raw, index) => {
    if (!raw || typeof raw !== 'object') {
      throw new Error(`Invalid equipment entry at index ${index}.`);
    }
    const entry = raw as Record<string, unknown>;
    const id = String(entry.id ?? '').trim();
    const slug = String(entry.slug ?? '').trim();
    const title = String(entry.title ?? '').trim();
    const language = String(entry.language ?? '').trim();
    const summary = String(entry.summary ?? '').trim();
    const path = String(entry.path ?? '').trim();

    if (!id || !title || !path) {
      throw new Error(`Equipment entry at index ${index} is missing required fields.`);
    }

    const tags = Array.isArray(entry.tags)
      ? entry.tags.map((t) => String(t).trim()).filter(Boolean)
      : [];

    return {
      id,
      slug,
      title,
      language: language || 'General',
      tags,
      summary,
      runtimeNote: entry.runtimeNote ? String(entry.runtimeNote).trim() : undefined,
      path,
      status: entry.status === 'wip' ? 'wip' : 'ready'
    };
  });
}
