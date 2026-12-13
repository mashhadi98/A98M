import { buildArchitecturalSvgCover, escapeHtml, icons } from '../utils/icons.js';
import { renderMarkdown } from '../utils/markdown.js';

const PROJECTS_PER_PAGE = 9;

function formatNumberLocale(num, lang) {
  return new Intl.NumberFormat(lang === 'fa' ? 'fa-IR' : 'en-US').format(num);
}

export function renderProjectsListView(mainEl, content, pageNumber = 1) {
  const { lang, projects, projectsPage, ui } = content;
  const base = `/${lang}/`;
  const totalPages = Math.max(1, Math.ceil(projects.length / PROJECTS_PER_PAGE));
  const currentPage = Math.min(Math.max(1, pageNumber), totalPages);
  const startIdx = (currentPage - 1) * PROJECTS_PER_PAGE;
  const pageItems = projects.slice(startIdx, startIdx + PROJECTS_PER_PAGE);

  mainEl.innerHTML = `
    <section class="page-header-band">
      <div class="container">
        <nav class="breadcrumb" aria-label="Breadcrumb">
          <a href="${base}">${escapeHtml(ui.nav.home)}</a>
          <span class="breadcrumb-sep" aria-hidden="true">/</span>
          <span aria-current="page">${escapeHtml(ui.nav.projects)}</span>
        </nav>
        <h1 class="page-title">${escapeHtml(projectsPage.title)}</h1>
        <p class="page-lead">${escapeHtml(projectsPage.subtitle)}</p>
      </div>
    </section>

    <section class="page-body-section">
      <div class="container">
        ${
          pageItems.length === 0
            ? `<div class="empty-state">
                <span class="empty-state-icon" aria-hidden="true">${icons.layers}</span>
                <div class="empty-state-title">${escapeHtml(ui.emptySectionTitle)}</div>
                <p class="empty-state-desc">${escapeHtml(ui.emptySectionDesc)}</p>
                <a href="${base}" class="btn btn-tonal">${escapeHtml(ui.backHome)}</a>
              </div>`
            : `<div class="grid-3col">
                ${pageItems
                  .map(
                    (proj, idx) => `
                  <article class="card card-interactive">
                    <a href="${base}projects/detail.html?slug=${encodeURIComponent(proj.slug)}" style="display:flex;flex-direction:column;height:100%">
                      <div class="cover-frame">
                        ${
                          proj.cover
                            ? `<img src="${escapeHtml(proj.cover)}" alt="${escapeHtml(proj.coverAlt || proj.title)}" loading="lazy" referrerpolicy="no-referrer" />`
                            : buildArchitecturalSvgCover(proj.svgLabel || proj.category, idx)
                        }
                      </div>
                      <div class="content-card-body">
                        <span class="card-kicker">${escapeHtml(proj.category)}</span>
                        <h2 class="card-title">${escapeHtml(proj.title)}</h2>
                        <p class="card-summary">${escapeHtml(proj.summary)}</p>
                        <div class="card-footer-meta">
                          <div class="meta-inline-list">
                            ${proj.techs
                              .slice(0, 3)
                              .map((t) => `<span>${escapeHtml(t)}</span>`)
                              .join('<span class="meta-sep" aria-hidden="true">·</span>')}
                          </div>
                          <span>${escapeHtml(ui.viewDetails)}</span>
                        </div>
                      </div>
                    </a>
                  </article>
                `
                  )
                  .join('')}
              </div>`
        }

        ${renderPagination(totalPages, currentPage, `${base}projects/`, ui, lang)}
      </div>
    </section>
  `;
}

export function renderProjectDetailView(mainEl, content, project) {
  const { lang, ui } = content;
  const base = `/${lang}/`;
  const arrowBack = lang === 'fa' ? icons.arrowRight : icons.arrowLeft;
  const rendered = renderMarkdown(project.bodyMarkdown, ui);

  mainEl.innerHTML = `
    <section class="page-body-section">
      <div class="container">
        <div class="project-detail-shell">
          <nav class="breadcrumb" aria-label="Breadcrumb">
            <a href="${base}">${escapeHtml(ui.nav.home)}</a>
            <span class="breadcrumb-sep" aria-hidden="true">/</span>
            <a href="${base}projects/">${escapeHtml(ui.nav.projects)}</a>
            <span class="breadcrumb-sep" aria-hidden="true">/</span>
            <span aria-current="page">${escapeHtml(project.title)}</span>
          </nav>

          <span class="section-kicker">${escapeHtml(project.category)}</span>
          <h1 class="page-title" style="margin-top:8px">${escapeHtml(project.title)}</h1>
          <p class="page-lead" style="margin-top:8px">${escapeHtml(project.summary)}</p>

          <div class="project-meta-tonal">
            <div>
              <div class="project-meta-item-label">${escapeHtml(ui.roleLabel)}</div>
              <div class="project-meta-item-value">${escapeHtml(project.role)}</div>
            </div>
            <div>
              <div class="project-meta-item-label">${escapeHtml(ui.techLabel)}</div>
              <div class="project-meta-item-value">${project.allTechs.map((t) => escapeHtml(t)).join(' · ')}</div>
            </div>
          </div>

          <div class="minimal-cover-wrap" style="margin-bottom:32px">
            ${
              project.cover
                ? `<img src="${escapeHtml(project.cover)}" alt="${escapeHtml(project.coverAlt || project.title)}" referrerpolicy="no-referrer" />`
                : `<div style="aspect-ratio:16/9">${buildArchitecturalSvgCover(project.svgLabel || project.category, 1)}</div>`
            }
          </div>

          ${
            project.demoUrl || project.githubUrl
              ? `<div class="project-links-row">
                  ${
                    project.demoUrl
                      ? `<a href="${escapeHtml(project.demoUrl)}" target="_blank" rel="noopener noreferrer" class="btn btn-primary">${escapeHtml(ui.liveDemo)}${icons.externalLink}</a>`
                      : ''
                  }
                  ${
                    project.githubUrl
                      ? `<a href="${escapeHtml(project.githubUrl)}" target="_blank" rel="noopener noreferrer" class="btn btn-tonal">${icons.github}<span>${escapeHtml(ui.sourceCode)}</span>${icons.externalLink}</a>`
                      : ''
                  }
                </div>`
              : ''
          }

          <div class="article-prose" style="max-width:100%">
            ${rendered.html}
          </div>

          <div class="project-back-footer">
            <a href="${base}projects/" class="btn btn-secondary">
              ${arrowBack}
              <span>${escapeHtml(ui.backToProjects)}</span>
            </a>
          </div>
        </div>
      </div>
    </section>
  `;
}

function renderPagination(totalPages, currentPage, basePath, ui, lang) {
  if (totalPages <= 1) return '';
  const pages = Array.from({ length: totalPages }, (_, i) => i + 1);
  return `
    <nav class="pagination" aria-label="Pagination">
      ${
        currentPage > 1
          ? `<a href="${basePath}?page=${currentPage - 1}" class="page-btn">${escapeHtml(ui.prevPage)}</a>`
          : `<button type="button" class="page-btn" disabled>${escapeHtml(ui.prevPage)}</button>`
      }
      ${pages
        .map(
          (p) =>
            `<a href="${basePath}?page=${p}" class="page-btn tabular-nums${p === currentPage ? ' is-active' : ''}" ${p === currentPage ? 'aria-current="page"' : ''}>${escapeHtml(formatNumberLocale(p, lang))}</a>`
        )
        .join('')}
      ${
        currentPage < totalPages
          ? `<a href="${basePath}?page=${currentPage + 1}" class="page-btn">${escapeHtml(ui.nextPage)}</a>`
          : `<button type="button" class="page-btn" disabled>${escapeHtml(ui.nextPage)}</button>`
      }
    </nav>
  `;
}
