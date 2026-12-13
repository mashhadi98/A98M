import { ASSETS } from '../data/siteContent.js';
import { escapeHtml, icons } from '../utils/icons.js';

export function renderAboutView(mainEl, content) {
  const { lang, home, aboutPage, ui } = content;
  const base = `/${lang}/`;
  const arrowIcon = lang === 'fa' ? icons.arrowLeft : icons.arrowRight;

  mainEl.innerHTML = `
    <section class="page-header-band">
      <div class="container">
        <nav class="breadcrumb" aria-label="Breadcrumb">
          <a href="${base}">${escapeHtml(ui.nav.home)}</a>
          <span class="breadcrumb-sep" aria-hidden="true">/</span>
          <span aria-current="page">${escapeHtml(ui.nav.about)}</span>
        </nav>
        <h1 class="page-title">${escapeHtml(aboutPage.title)}</h1>
        <p class="page-lead">${escapeHtml(aboutPage.subtitle)}</p>
      </div>
    </section>

    <section class="page-body-section">
      <div class="container">
        <div class="about-page-hero">
          <div class="about-portrait-box">
            <img
              src="${escapeHtml(ASSETS.portrait)}"
              alt="${escapeHtml(home.hero.portraitAlt)}"
              width="280"
              height="280"
              referrerpolicy="no-referrer"
            />
          </div>

          <div class="about-copy">
            <h2 class="section-title">${escapeHtml(aboutPage.leadHeading)}</h2>
            ${aboutPage.paragraphs
              .map((p) => `<p class="about-text">${escapeHtml(p)}</p>`)
              .join('')}
            <div style="display:flex;flex-wrap:wrap;gap:12px;margin-top:8px">
              <a href="${base}resume/" class="btn btn-primary">
                <span>${escapeHtml(ui.viewResume)}</span>
                ${arrowIcon}
              </a>
              <a href="${base}contact/" class="btn btn-tonal">
                ${icons.mail}
                <span>${escapeHtml(aboutPage.contactBtn)}</span>
              </a>
            </div>
          </div>
        </div>

        <div class="stats-row" style="margin-bottom:48px">
          ${home.sections.about.stats
            .map(
              (st) => `
            <div class="stat-box">
              <span class="stat-value tabular-nums">${escapeHtml(st.value)}</span>
              <span class="stat-label">${escapeHtml(st.label)}</span>
            </div>
          `
            )
            .join('')}
        </div>

        <div>
          <h2 class="section-title" style="margin-bottom:20px">${escapeHtml(aboutPage.principlesTitle)}</h2>
          <div class="about-principles-grid">
            ${aboutPage.principles
              .map(
                (pr) => `
              <article class="card card-tonal">
                <div class="expertise-card-body">
                  <span class="card-icon-box" aria-hidden="true">${icons[pr.icon] || icons.layers}</span>
                  <h3 class="card-title">${escapeHtml(pr.title)}</h3>
                  <p class="card-summary">${escapeHtml(pr.desc)}</p>
                </div>
              </article>
            `
              )
              .join('')}
          </div>
        </div>
      </div>
    </section>
  `;
}
