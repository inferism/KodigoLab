import './style.css';
import {
  filterEquipment,
  getLanguages,
  parseCatalog,
  type LabEquipment
} from './catalog.ts';

const SEARCH_ICON = `<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="11" cy="11" r="8"/><path d="m21 21-4.3-4.3"/></svg>`;
const ARROW_ICON = `<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M5 12h14"/><path d="m12 5 7 7-7 7"/></svg>`;

function escapeHtml(value: string): string {
  return value
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&#39;');
}

interface HubState {
  items: LabEquipment[];
  query: string;
  language: string;
  loading: boolean;
  error: string | null;
}

const state: HubState = {
  items: [],
  query: '',
  language: 'All',
  loading: true,
  error: null
};

const app = document.getElementById('app');
if (!app) {
  throw new Error('Missing #app root element.');
}

app.innerHTML = `
  <header class="rail">
    <a class="brand" href="/" aria-label="KodigoLab Home">
      <span class="brand-mark">KL</span>
      <span>KodigoLab</span>
    </a>
    <div class="rail-controls">
      <div class="search-wrap">
        <span class="search-icon">${SEARCH_ICON}</span>
        <input
          id="search-input"
          class="search-input"
          type="search"
          placeholder="Search equipment, language, or topic..."
          aria-label="Search lab equipment"
          autocomplete="off"
        />
        <span class="search-kbd" aria-hidden="true">/</span>
      </div>
      <div id="filter-pills" class="filter-pills" role="group" aria-label="Filter by language"></div>
    </div>
  </header>
  <main class="main">
    <div class="bench-bar">
      <h1 class="bench-title">Equipment Catalog</h1>
      <span id="bench-count" class="bench-count"></span>
    </div>
    <div id="catalog-region" aria-live="polite"></div>
  </main>
`;

const searchInput = document.getElementById('search-input') as HTMLInputElement;
const filterPillsEl = document.getElementById('filter-pills') as HTMLDivElement;
const benchCountEl = document.getElementById('bench-count') as HTMLSpanElement;
const catalogRegion = document.getElementById('catalog-region') as HTMLDivElement;

function renderFilters(): void {
  const langs = ['All', ...getLanguages(state.items)];
  filterPillsEl.innerHTML = langs
    .map((lang) => {
      const active = state.language.toLowerCase() === lang.toLowerCase();
      return `<button type="button" class="pill" data-lang="${escapeHtml(lang)}" aria-pressed="${active}">${escapeHtml(lang)}</button>`;
    })
    .join('');
}

function renderCatalog(): void {
  if (state.loading) {
    benchCountEl.textContent = 'Loading catalog...';
    catalogRegion.innerHTML = `
      <div class="state-panel">
        <h2 class="state-heading">Loading lab equipment...</h2>
        <p class="state-text">Fetching catalog from <code>/projects.json</code>.</p>
      </div>
    `;
    return;
  }

  if (state.error) {
    benchCountEl.textContent = 'Catalog unavailable';
    catalogRegion.innerHTML = `
      <div class="state-panel error" role="alert">
        <h2 class="state-heading">Could not load equipment catalog</h2>
        <p class="state-text">${escapeHtml(state.error)}</p>
        <button type="button" id="retry-btn" class="btn-secondary">Retry</button>
      </div>
    `;
    document.getElementById('retry-btn')?.addEventListener('click', () => {
      void loadCatalog();
    });
    return;
  }

  const filtered = filterEquipment(state.items, state.query, state.language);
  const total = state.items.length;
  benchCountEl.textContent =
    filtered.length === total
      ? `${total} ${total === 1 ? 'tool' : 'tools'} active`
      : `Showing ${filtered.length} of ${total} tools`;

  if (filtered.length === 0) {
    catalogRegion.innerHTML = `
      <div class="state-panel">
        <h2 class="state-heading">No matching equipment</h2>
        <p class="state-text">No tools matched "${escapeHtml(state.query.trim() || state.language)}". Try another keyword or reset filters.</p>
        <button type="button" id="clear-filters-btn" class="btn-secondary">Clear filters</button>
      </div>
    `;
    document.getElementById('clear-filters-btn')?.addEventListener('click', () => {
      state.query = '';
      state.language = 'All';
      searchInput.value = '';
      renderFilters();
      renderCatalog();
      searchInput.focus();
    });
    return;
  }

  const cardsHtml = filtered
    .map((item) => {
      const tagsHtml = item.tags
        .map((tag) => `<span class="tag">${escapeHtml(tag)}</span>`)
        .join('');
      const statusLabel = item.status === 'ready' ? 'Ready' : 'In Progress';
      const runtimeText = item.runtimeNote ?? item.language;

      return `
        <article class="plate">
          <div>
            <div class="plate-top">
              <span class="specimen-id">${escapeHtml(item.id)}</span>
              <span class="status-badge">
                <span class="status-dot" aria-hidden="true"></span>
                ${statusLabel}
              </span>
            </div>
            <h2 class="plate-title">${escapeHtml(item.title)}</h2>
            <p class="plate-summary">${escapeHtml(item.summary)}</p>
            <div class="tag-row">${tagsHtml}</div>
          </div>
          <div class="plate-footer">
            <span class="runtime-note">${escapeHtml(runtimeText)}</span>
            <a class="btn-launch" href="${escapeHtml(item.path)}">
              <span>Launch Lab</span>
              ${ARROW_ICON}
            </a>
          </div>
        </article>
      `;
    })
    .join('');

  const openSlotHtml =
    !state.query.trim() && state.language === 'All'
      ? `
        <div class="plate-slot" aria-label="Next available lab slot">
          <span class="specimen-id">LAB-${String(total + 1).padStart(2, '0')} · OPEN</span>
          <p class="state-text">Add a new static tool under <code>/labs/&lt;slug&gt;/</code> and register it in <code>projects.json</code>.</p>
        </div>
      `
      : '';

  catalogRegion.innerHTML = `<div class="grid">${cardsHtml}${openSlotHtml}</div>`;
}

async function loadCatalog(): Promise<void> {
  state.loading = true;
  state.error = null;
  renderCatalog();

  try {
    const response = await fetch('/projects.json', { cache: 'no-store' });
    if (!response.ok) {
      throw new Error(`HTTP ${response.status} while loading /projects.json.`);
    }
    const json: unknown = await response.json();
    state.items = parseCatalog(json);
    state.loading = false;
    renderFilters();
    renderCatalog();
  } catch (err) {
    state.loading = false;
    state.error = err instanceof Error ? err.message : 'Unexpected network error.';
    renderCatalog();
  }
}

searchInput.addEventListener('input', () => {
  state.query = searchInput.value;
  renderCatalog();
});

filterPillsEl.addEventListener('click', (event) => {
  const button = (event.target as HTMLElement).closest<HTMLButtonElement>('button[data-lang]');
  if (!button) return;
  state.language = button.dataset.lang ?? 'All';
  renderFilters();
  renderCatalog();
});

// Press "/" anywhere outside an input to jump straight to search
window.addEventListener('keydown', (event) => {
  if (event.key !== '/' || event.ctrlKey || event.metaKey || event.altKey) return;
  const tag = (document.activeElement?.tagName ?? '').toLowerCase();
  if (tag === 'input' || tag === 'textarea') return;
  event.preventDefault();
  searchInput.focus();
  searchInput.select();
});

void loadCatalog();
