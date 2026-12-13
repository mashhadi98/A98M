import { buildArchitecturalSvgCover, escapeHtml, icons } from '../utils/icons.js';
import { renderMarkdown } from '../utils/markdown.js';

const ARTICLES_PER_PAGE = 12;

function formatNumberLocale(num, lang) {
  return new Intl.NumberFormat(lang === 'fa' ? 'fa-IR' : 'en-US').format(num);
}

export function renderBlogArchiveView(mainEl, content, queryState, sessionViews) {
  const { lang, articles, blogPage, ui } = content;
  const base = `/${lang}/`;

  const q = (queryState.q || '').trim().toLowerCase();
  const categoryFilter = queryState.category || '';
  const tagFilter = queryState.tag || '';
  const sortMode = queryState.sort || 'newest';
  const requestedPage = Math.max(1, Number(queryState.page) || 1);

  const categoriesMap = new Map();
  const tagsMap = new Map();
  articles.forEach((a) => {
    categoriesMap.set(a.categorySlug, a.category);
    a.tags.forEach((t) => tagsMap.set(t.slug, t.name));
  });

  let filtered = articles.filter((a) => {
    if (categoryFilter && a.categorySlug !== categoryFilter) return false;
    if (tagFilter && !a.tags.some((t) => t.slug === tagFilter)) return false;
    if (q) {
      const hay = `${a.title}\n${a.summary}\n${a.bodyMarkdown}`.toLowerCase();
      if (!hay.includes(q)) return false;
    }
    return true;
  });

  filtered = [...filtered].sort((a, b) => {
    if (sortMode === 'oldest') {
      return new Date(a.dateIso).getTime() - new Date(b.dateIso).getTime();
    }
    if (sortMode === 'most_viewed') {
      const viewsA = a.views + (sessionViews[a.slug] || 0);
      const viewsB = b.views + (sessionViews[b.slug] || 0);
      return viewsB - viewsA;
    }
    return new Date(b.dateIso).getTime() - new Date(a.dateIso).getTime();
  });

  const totalPages = Math.max(1, Math.ceil(filtered.length / ARTICLES_PER_PAGE));
  const currentPage = Math.min(requestedPage, totalPages);
  const startIdx = (currentPage - 1) * ARTICLES_PER_PAGE;
  const pageArticles = filtered.slice(startIdx, startIdx + ARTICLES_PER_PAGE);

  const buildArchiveUrl = (overrides = {}) => {
    const params = new URLSearchParams();
    const nextQ = overrides.q !== undefined ? overrides.q : queryState.q;
    const nextCat = overrides.category !== undefined ? overrides.category : categoryFilter;
    const nextTag = overrides.tag !== undefined ? overrides.tag : tagFilter;
    const nextSort = overrides.sort !== undefined ? overrides.sort : sortMode;
    const nextPage = overrides.page !== undefined ? overrides.page : 1;

    if (nextQ) params.set('q', nextQ);
    if (nextCat) params.set('category', nextCat);
    if (nextTag) params.set('tag', nextTag);
    if (nextSort && nextSort !== 'newest') params.set('sort', nextSort);
    if (nextPage > 1) params.set('page', String(nextPage));

    const qs = params.toString();
    return qs ? `${base}blog/?${qs}` : `${base}blog/`;
  };

  mainEl.innerHTML = `
    <section class="page-header-band">
      <div class="container">
        <nav class="breadcrumb" aria-label="Breadcrumb">
          <a href="${base}">${escapeHtml(ui.nav.home)}</a>
          <span class="breadcrumb-sep" aria-hidden="true">/</span>
          <span aria-current="page">${escapeHtml(ui.nav.blog)}</span>
        </nav>
        <h1 class="page-title">${escapeHtml(blogPage.title)}</h1>
        <p class="page-lead">${escapeHtml(blogPage.subtitle)}</p>
      </div>
    </section>

    <section class="page-body-section">
      <div class="container">
        <form class="filter-toolbar" id="blog-filter-form" method="GET" action="${base}blog/">
          <input
            type="search"
            name="q"
            id="blog-search-input"
            class="field-input"
            placeholder="${escapeHtml(ui.searchPlaceholder)}"
            value="${escapeHtml(queryState.q || '')}"
            aria-label="${escapeHtml(ui.searchPlaceholder)}"
          />
          <select name="category" id="blog-category-select" class="field-select" aria-label="${escapeHtml(ui.allCategories)}">
            <option value="">${escapeHtml(ui.allCategories)}</option>
            ${Array.from(categoriesMap.entries())
              .map(
                ([slug, name]) =>
                  `<option value="${escapeHtml(slug)}" ${categoryFilter === slug ? 'selected' : ''}>${escapeHtml(name)}</option>`
              )
              .join('')}
          </select>
          <select name="tag" id="blog-tag-select" class="field-select" aria-label="${escapeHtml(ui.allTags)}">
            <option value="">${escapeHtml(ui.allTags)}</option>
            ${Array.from(tagsMap.entries())
              .map(
                ([slug, name]) =>
                  `<option value="${escapeHtml(slug)}" ${tagFilter === slug ? 'selected' : ''}>${escapeHtml(name)}</option>`
              )
              .join('')}
          </select>
          <select name="sort" id="blog-sort-select" class="field-select" aria-label="Sort">
            <option value="newest" ${sortMode === 'newest' ? 'selected' : ''}>${escapeHtml(ui.sortNewest)}</option>
            <option value="oldest" ${sortMode === 'oldest' ? 'selected' : ''}>${escapeHtml(ui.sortOldest)}</option>
            <option value="most_viewed" ${sortMode === 'most_viewed' ? 'selected' : ''}>${escapeHtml(ui.sortMostViewed)}</option>
          </select>
        </form>

        ${
          pageArticles.length === 0
            ? `<div class="empty-state">
                <span class="empty-state-icon" aria-hidden="true">${icons.searchX}</span>
                <div class="empty-state-title">${escapeHtml(ui.noBlogResultsTitle)}</div>
                <p class="empty-state-desc">${escapeHtml(ui.noBlogResultsDesc)}</p>
                <a href="${base}blog/" class="btn btn-tonal">${escapeHtml(ui.clearFilters)}</a>
              </div>`
            : `<div class="grid-3col">
                ${pageArticles
                  .map((art, idx) => {
                    const totalViews = art.views + (sessionViews[art.slug] || 0);
                    return `
                      <article class="card card-interactive">
                        <a href="${base}blog/detail.html?slug=${encodeURIComponent(art.slug)}" style="display:flex;flex-direction:column;height:100%">
                          <div class="cover-frame">
                            ${
                              art.cover
                                ? `<img src="${escapeHtml(art.cover)}" alt="${escapeHtml(art.coverAlt || art.title)}" loading="lazy" referrerpolicy="no-referrer" />`
                                : buildArchitecturalSvgCover(art.svgLabel || art.category, idx)
                            }
                          </div>
                          <div class="content-card-body">
                            <span class="card-kicker">${escapeHtml(art.category)}</span>
                            <h2 class="card-title">${escapeHtml(art.title)}</h2>
                            <p class="card-summary">${escapeHtml(art.summary)}</p>
                            <div class="meta-inline-list">
                              ${art.tags
                                .slice(0, 2)
                                .map((t) => `<span>#${escapeHtml(t.name)}</span>`)
                                .join('<span class="meta-sep" aria-hidden="true">·</span>')}
                            </div>
                            <div class="card-footer-meta tabular-nums">
                              <span>${escapeHtml(art.dateFormatted)}</span>
                              <span>${escapeHtml(formatNumberLocale(totalViews, lang))} ${escapeHtml(ui.viewsLabel)}</span>
                            </div>
                          </div>
                        </a>
                      </article>
                    `;
                  })
                  .join('')}
              </div>`
        }

        ${renderBlogPagination(totalPages, currentPage, buildArchiveUrl, ui, lang)}
      </div>
    </section>
  `;

  const form = mainEl.querySelector('#blog-filter-form');
  const searchInput = mainEl.querySelector('#blog-search-input');
  const catSelect = mainEl.querySelector('#blog-category-select');
  const tagSelect = mainEl.querySelector('#blog-tag-select');
  const sortSelect = mainEl.querySelector('#blog-sort-select');

  const submitFilters = () => {
    window.location.href = buildArchiveUrl({
      q: searchInput ? searchInput.value.trim() : '',
      category: catSelect ? catSelect.value : '',
      tag: tagSelect ? tagSelect.value : '',
      sort: sortSelect ? sortSelect.value : 'newest',
      page: 1,
    });
  };

  if (form) {
    form.addEventListener('submit', (e) => {
      e.preventDefault();
      submitFilters();
    });
  }
  [catSelect, tagSelect, sortSelect].forEach((el) => {
    if (el) el.addEventListener('change', submitFilters);
  });
}

function renderBlogPagination(totalPages, currentPage, buildUrl, ui, lang) {
  if (totalPages <= 1) return '';
  const pages = Array.from({ length: totalPages }, (_, i) => i + 1);
  return `
    <nav class="pagination" aria-label="Pagination">
      ${
        currentPage > 1
          ? `<a href="${buildUrl({ page: currentPage - 1 })}" class="page-btn">${escapeHtml(ui.prevPage)}</a>`
          : `<button type="button" class="page-btn" disabled>${escapeHtml(ui.prevPage)}</button>`
      }
      ${pages
        .map(
          (p) =>
            `<a href="${buildUrl({ page: p })}" class="page-btn tabular-nums${p === currentPage ? ' is-active' : ''}" ${p === currentPage ? 'aria-current="page"' : ''}>${escapeHtml(formatNumberLocale(p, lang))}</a>`
        )
        .join('')}
      ${
        currentPage < totalPages
          ? `<a href="${buildUrl({ page: currentPage + 1 })}" class="page-btn">${escapeHtml(ui.nextPage)}</a>`
          : `<button type="button" class="page-btn" disabled>${escapeHtml(ui.nextPage)}</button>`
      }
    </nav>
  `;
}

export function renderBlogDetailView(mainEl, content, article, sessionViews) {
  const { lang, articles, ui } = content;
  const base = `/${lang}/`;
  const rendered = renderMarkdown(article.bodyMarkdown, ui);
  const totalViews = article.views + (sessionViews[article.slug] || 0);

  const suggested = articles.filter((a) => a.slug !== article.slug).slice(0, 3);
  const categoriesMap = new Map();
  articles.forEach((a) => categoriesMap.set(a.categorySlug, a.category));

  const tocLinksHtml =
    rendered.headings.length === 0
      ? ''
      : rendered.headings
          .map(
            (h) =>
              `<a href="#${escapeHtml(h.id)}" class="toc-link${h.level === 3 ? ' is-sub' : ''}">${escapeHtml(h.title)}</a>`
          )
          .join('');

  const shareUrl = encodeURIComponent(window.location.href);
  const shareTitle = encodeURIComponent(article.title);
  const linkedinShareUrl = `https://www.linkedin.com/sharing/share-offsite/?url=${shareUrl}`;
  const telegramShareUrl = `https://t.me/share/url?url=${shareUrl}&text=${shareTitle}`;

  mainEl.innerHTML = `
    <section class="page-body-section">
      <div class="container minimal-article-shell">
        <header class="minimal-article-header">
          <nav class="breadcrumb" aria-label="Breadcrumb">
            <a href="${base}">${escapeHtml(ui.nav.home)}</a>
            <span class="breadcrumb-sep" aria-hidden="true">/</span>
            <a href="${base}blog/">${escapeHtml(ui.nav.blog)}</a>
            <span class="breadcrumb-sep" aria-hidden="true">/</span>
            <span aria-current="page">${escapeHtml(article.title)}</span>
          </nav>

          <h1 class="page-title">${escapeHtml(article.title)}</h1>

          <div class="article-meta-row tabular-nums">
            <span>${escapeHtml(article.dateFormatted)}</span>
            <span class="meta-sep" aria-hidden="true">·</span>
            <span>${escapeHtml(article.readTimeMinutes)} ${escapeHtml(ui.readTimeUnit)}</span>
            <span class="meta-sep" aria-hidden="true">·</span>
            <a href="${base}blog/?category=${encodeURIComponent(article.categorySlug)}" class="card-kicker">${escapeHtml(article.category)}</a>
            <span class="meta-sep" aria-hidden="true">·</span>
            <span>${escapeHtml(formatNumberLocale(totalViews, lang))} ${escapeHtml(ui.viewsLabel)}</span>
          </div>

          ${
            article.tags.length > 0
              ? `<div class="article-tags-row">
                  ${article.tags
                    .map(
                      (tag) =>
                        `<a href="${base}blog/?tag=${encodeURIComponent(tag.slug)}" class="tag-text-link">#${escapeHtml(tag.name)}</a>`
                    )
                    .join('<span class="meta-sep" aria-hidden="true">·</span>')}
                </div>`
              : ''
          }
        </header>

        <div class="minimal-cover-wrap">
          ${
            article.cover
              ? `<img src="${escapeHtml(article.cover)}" alt="${escapeHtml(article.coverAlt || article.title)}" referrerpolicy="no-referrer" />`
              : `<div style="aspect-ratio:16/9">${buildArchitecturalSvgCover(article.svgLabel || article.category, 0)}</div>`
          }
        </div>

        ${
          rendered.headings.length > 0
            ? `<div class="mobile-toc-accordion">
                <button type="button" class="mobile-toc-trigger" id="mobile-toc-toggle" aria-expanded="false" aria-controls="mobile-toc-panel">
                  <span>${escapeHtml(ui.tocTitle)}</span>
                  ${icons.chevronDown}
                </button>
                <div class="mobile-toc-panel" id="mobile-toc-panel" hidden>
                  <nav class="toc-list" aria-label="${escapeHtml(ui.tocTitle)}">
                    ${tocLinksHtml}
                  </nav>
                </div>
              </div>`
            : ''
        }

        <div class="minimal-article-grid">
          <article class="article-prose" id="article-body">
            ${rendered.html}

            <div class="share-bar">
              <span style="font-weight:700;color:var(--text-primary)">${escapeHtml(ui.shareTitle)}</span>
              <div class="share-buttons">
                <a href="${linkedinShareUrl}" target="_blank" rel="noopener noreferrer" class="btn btn-tonal">
                  ${icons.linkedin}
                  <span>${escapeHtml(ui.shareLinkedin)}</span>
                </a>
                <a href="${telegramShareUrl}" target="_blank" rel="noopener noreferrer" class="btn btn-tonal">
                  ${icons.send}
                  <span>${escapeHtml(ui.shareTelegram)}</span>
                </a>
                <button type="button" class="btn btn-secondary" id="share-copy-url">
                  ${icons.copy}
                  <span>${escapeHtml(ui.copyUrl)}</span>
                </button>
              </div>
            </div>
          </article>

          <aside class="minimal-sidebar">
            ${
              rendered.headings.length > 0
                ? `<div class="minimal-sidebar-block desktop-toc-block">
                    <h2 class="sidebar-heading">${escapeHtml(ui.tocTitle)}</h2>
                    <nav class="toc-list" aria-label="${escapeHtml(ui.tocTitle)}">
                      ${tocLinksHtml}
                    </nav>
                  </div>`
                : ''
            }

            <div class="minimal-sidebar-block">
              <h2 class="sidebar-heading">${escapeHtml(ui.suggestedArticles)}</h2>
              <div style="display:flex;flex-direction:column;gap:12px">
                ${suggested
                  .map(
                    (s) => `
                  <a href="${base}blog/detail.html?slug=${encodeURIComponent(s.slug)}" style="display:flex;flex-direction:column;gap:3px;padding-bottom:10px;border-bottom:1px solid var(--border-hairline)">
                    <span style="font-size:0.875rem;font-weight:600;color:var(--text-primary)">${escapeHtml(s.title)}</span>
                    <span style="font-size:0.75rem;color:var(--text-muted)">${escapeHtml(s.dateFormatted)}</span>
                  </a>
                `
                  )
                  .join('')}
              </div>
            </div>

            <div class="minimal-sidebar-block">
              <h2 class="sidebar-heading">${escapeHtml(ui.categoriesTitle)}</h2>
              <div style="display:flex;flex-direction:column;gap:6px">
                ${Array.from(categoriesMap.entries())
                  .map(
                    ([slug, name]) => `
                  <a href="${base}blog/?category=${encodeURIComponent(slug)}" class="toc-link">${escapeHtml(name)}</a>
                `
                  )
                  .join('')}
              </div>
            </div>
          </aside>
        </div>
      </div>
    </section>
  `;

  const mobileTocBtn = mainEl.querySelector('#mobile-toc-toggle');
  const mobileTocPanel = mainEl.querySelector('#mobile-toc-panel');
  if (mobileTocBtn && mobileTocPanel) {
    mobileTocBtn.addEventListener('click', () => {
      const hidden = mobileTocPanel.hasAttribute('hidden');
      if (hidden) {
        mobileTocPanel.removeAttribute('hidden');
        mobileTocBtn.setAttribute('aria-expanded', 'true');
      } else {
        mobileTocPanel.setAttribute('hidden', '');
        mobileTocBtn.setAttribute('aria-expanded', 'false');
      }
    });
  }

  mainEl.querySelectorAll('[data-copy-code]').forEach((btn) => {
    btn.addEventListener('click', async () => {
      const raw = btn.getAttribute('data-copy-code') || '';
      try {
        await navigator.clipboard.writeText(raw);
      } catch {
        const ta = document.createElement('textarea');
        ta.value = raw;
        ta.style.position = 'fixed';
        ta.style.opacity = '0';
        document.body.appendChild(ta);
        ta.select();
        document.execCommand('copy');
        ta.remove();
      }
      const labelSpan = btn.querySelector('span');
      if (labelSpan) {
        const orig = labelSpan.textContent;
        labelSpan.textContent = ui.copiedCode;
        window.setTimeout(() => {
          labelSpan.textContent = orig;
        }, 1600);
      }
    });
  });

  mainEl.querySelectorAll('[data-expand-target]').forEach((btn) => {
    btn.addEventListener('click', () => {
      const targetId = btn.getAttribute('data-expand-target');
      const total = btn.getAttribute('data-total-lines');
      const block = targetId ? document.getElementById(targetId) : null;
      if (!block) return;
      const expanded = block.classList.toggle('is-expanded');
      btn.setAttribute('aria-expanded', expanded ? 'true' : 'false');
      btn.textContent = expanded ? ui.collapseCode : `${ui.expandCode} (${total})`;
    });
  });

  const shareCopyBtn = mainEl.querySelector('#share-copy-url');
  if (shareCopyBtn) {
    shareCopyBtn.addEventListener('click', async () => {
      try {
        await navigator.clipboard.writeText(window.location.href);
      } catch {}
      const labelSpan = shareCopyBtn.querySelector('span');
      if (labelSpan) {
        const orig = labelSpan.textContent;
        labelSpan.textContent = ui.copiedUrl;
        window.setTimeout(() => {
          labelSpan.textContent = orig;
        }, 1800);
      }
    });
  }
}
