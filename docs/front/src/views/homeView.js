import { ASSETS } from '../data/siteContent.js';
import { buildArchitecturalSvgCover, escapeHtml, icons } from '../utils/icons.js';
import { mountContactForm } from '../components/contactForm.js';

function formatNumberLocale(num, lang) {
  return new Intl.NumberFormat(lang === 'fa' ? 'fa-IR' : 'en-US').format(num);
}

function renderEmptyState(ui, ctaHref, ctaLabel) {
  return `
    <div class="empty-state">
      <span class="empty-state-icon" aria-hidden="true">${icons.bookOpen}</span>
      <div class="empty-state-title">${escapeHtml(ui.emptySectionTitle)}</div>
      <p class="empty-state-desc">${escapeHtml(ui.emptySectionDesc)}</p>
      ${ctaHref ? `<a href="${escapeHtml(ctaHref)}" class="btn btn-tonal">${escapeHtml(ctaLabel)}</a>` : ''}
    </div>
  `;
}

function renderCoverMedia(item, index) {
  if (item.cover) {
    return `
      <div class="cover-frame">
        <img src="${escapeHtml(item.cover)}" alt="${escapeHtml(item.coverAlt || item.title)}" loading="lazy" referrerpolicy="no-referrer" />
      </div>
    `;
  }
  return `
    <div class="cover-frame">
      ${buildArchitecturalSvgCover(item.svgLabel || item.category, index)}
    </div>
  `;
}

export function renderHomeView(mainEl, content, sessionViews) {
  const { lang, home, aboutPage, ui, projects, articles } = content;
  const base = `/${lang}/`;
  const arrowIcon = lang === 'fa' ? icons.arrowLeft : icons.arrowRight;

  const featuredProjects = projects.filter((p) => p.featured).slice(0, 3);
  const latestArticles = [...articles]
    .sort((a, b) => new Date(b.dateIso).getTime() - new Date(a.dateIso).getTime())
    .slice(0, 3);

  const primaryCtaHtml = home.hero.primaryCta.url
    ? `<a href="${escapeHtml(home.hero.primaryCta.url)}" target="_blank" rel="noopener noreferrer" class="btn btn-primary">${escapeHtml(home.hero.primaryCta.label)}${icons.externalLink}</a>`
    : home.hero.primaryCta.route
      ? `<a href="${escapeHtml(home.hero.primaryCta.route)}" class="btn btn-primary">${escapeHtml(home.hero.primaryCta.label)}${arrowIcon}</a>`
      : '';

  const secondaryCtaHtml = home.hero.secondaryCta
    ? `<a href="${escapeHtml(home.hero.secondaryCta.route)}" class="btn btn-secondary">${escapeHtml(home.hero.secondaryCta.label)}</a>`
    : '';

  mainEl.innerHTML = `
    <!-- 1. HERO SECTION -->
    <section class="hero-section">
      <div class="container hero-grid">
        <div class="terminal-window">
          <div class="terminal-titlebar">
            <div class="terminal-dots" aria-hidden="true">
              <span class="terminal-dot dot-red"></span>
              <span class="terminal-dot dot-amber"></span>
              <span class="terminal-dot dot-green"></span>
            </div>
            <span class="terminal-title">${escapeHtml(home.hero.windowTitle)}</span>
            <span class="terminal-title">${escapeHtml(lang.toUpperCase())}</span>
          </div>
          <div class="terminal-body">
            <div class="terminal-cmd-line">
              <span class="terminal-prompt-symbol">${escapeHtml(home.hero.prompt)}</span>
              <span data-hero-cmd-1>${escapeHtml(home.hero.commands[0])}</span>
            </div>
            <div class="hero-stage" data-hero-stage="1">
              <div class="hero-meta-line">${escapeHtml(home.hero.badge)}</div>
              <h1 class="hero-headline" style="margin-top:8px">${escapeHtml(home.hero.headline)}</h1>
            </div>
            <div class="terminal-cmd-line hero-stage" data-hero-stage="2">
              <span class="terminal-prompt-symbol">${escapeHtml(home.hero.prompt)}</span>
              <span data-hero-cmd-2>${escapeHtml(home.hero.commands[1])}</span>
              <span class="terminal-cursor" aria-hidden="true"></span>
            </div>
            <div class="hero-stage" data-hero-stage="3">
              <p class="hero-subtitle">${escapeHtml(home.hero.subtitle)}</p>
              <div class="meta-inline-list" style="margin-top:12px;color:#9aa0a6">
                ${home.hero.highlights
                  .map((h) => `<span>${escapeHtml(h)}</span>`)
                  .join('<span class="meta-sep" aria-hidden="true">·</span>')}
              </div>
            </div>
            <div class="hero-actions hero-stage" data-hero-stage="4">
              ${primaryCtaHtml}
              ${secondaryCtaHtml}
            </div>
          </div>
        </div>

        <aside class="hero-portrait-card">
          <div class="hero-portrait-frame">
            <img
              src="${escapeHtml(ASSETS.portrait)}"
              alt="${escapeHtml(home.hero.portraitAlt)}"
              width="340"
              height="340"
              referrerpolicy="no-referrer"
            />
          </div>
          <div class="hero-portrait-caption">
            <span>${escapeHtml(home.hero.portraitCaption)}</span>
          </div>
        </aside>
      </div>
    </section>

    <!-- 2. EXPERTISE SECTION (2x2) -->
    <section class="home-section is-tonal-band reveal-section" id="expertise">
      <div class="container">
        <div class="section-header">
          <div class="section-heading-group">
            <span class="section-kicker">${escapeHtml(home.sections.expertise.kicker)}</span>
            <h2 class="section-title">${escapeHtml(home.sections.expertise.title)}</h2>
            <p class="section-subtitle">${escapeHtml(home.sections.expertise.subtitle)}</p>
          </div>
        </div>
        ${
          home.expertiseItems.length === 0
            ? renderEmptyState(ui, '', '')
            : `<div class="grid-2x2">
                ${home.expertiseItems
                  .map((item) => {
                    const iconSvg = icons[item.icon] || icons.code;
                    const inner = `
                      <div class="expertise-card-body">
                        <span class="card-icon-box" aria-hidden="true">${iconSvg}</span>
                        <h3 class="card-title">${escapeHtml(item.title)}</h3>
                        <p class="card-summary">${escapeHtml(item.summary)}</p>
                        <div class="meta-inline-list">
                          ${item.techs
                            .map((t) => `<span>${escapeHtml(t)}</span>`)
                            .join('<span class="meta-sep" aria-hidden="true">·</span>')}
                        </div>
                      </div>
                    `;
                    if (item.url) {
                      const isExt = /^https?:\/\//i.test(item.url);
                      return `<a href="${escapeHtml(item.url)}" class="card card-interactive" ${isExt ? 'target="_blank" rel="noopener noreferrer"' : ''}>${inner}</a>`;
                    }
                    return `<div class="card">${inner}</div>`;
                  })
                  .join('')}
              </div>`
        }
      </div>
    </section>

    <!-- 3. CASE STUDIES SECTION (3 Featured Cards) -->
    <section class="home-section reveal-section" id="case-studies">
      <div class="container">
        <div class="section-header">
          <div class="section-heading-group">
            <span class="section-kicker">${escapeHtml(home.sections.caseStudies.kicker)}</span>
            <h2 class="section-title">${escapeHtml(home.sections.caseStudies.title)}</h2>
            <p class="section-subtitle">${escapeHtml(home.sections.caseStudies.subtitle)}</p>
          </div>
          <a href="${base}projects/" class="section-action-link">
            <span>${escapeHtml(ui.viewAllProjects)}</span>
            ${arrowIcon}
          </a>
        </div>
        ${
          featuredProjects.length === 0
            ? renderEmptyState(ui, `${base}projects/`, ui.viewAllProjects)
            : `<div class="grid-3col">
                ${featuredProjects
                  .map(
                    (proj, idx) => `
                  <article class="card card-interactive">
                    <a href="${base}projects/detail.html?slug=${encodeURIComponent(proj.slug)}" style="display:flex;flex-direction:column;height:100%">
                      ${renderCoverMedia(proj, idx)}
                      <div class="content-card-body">
                        <span class="card-kicker">${escapeHtml(proj.category)}</span>
                        <h3 class="card-title">${escapeHtml(proj.title)}</h3>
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
      </div>
    </section>

    <!-- 4. FEATURED ARTICLES SECTION (Latest 3) -->
    <section class="home-section is-tonal-band reveal-section" id="articles">
      <div class="container">
        <div class="section-header">
          <div class="section-heading-group">
            <span class="section-kicker">${escapeHtml(home.sections.articles.kicker)}</span>
            <h2 class="section-title">${escapeHtml(home.sections.articles.title)}</h2>
            <p class="section-subtitle">${escapeHtml(home.sections.articles.subtitle)}</p>
          </div>
          <a href="${base}blog/" class="section-action-link">
            <span>${escapeHtml(ui.viewAllArticles)}</span>
            ${arrowIcon}
          </a>
        </div>
        ${
          latestArticles.length === 0
            ? renderEmptyState(ui, `${base}blog/`, ui.viewAllArticles)
            : `<div class="grid-3col">
                ${latestArticles
                  .map((art, idx) => {
                    const totalViews = art.views + (sessionViews[art.slug] || 0);
                    return `
                      <article class="card card-interactive">
                        <a href="${base}blog/detail.html?slug=${encodeURIComponent(art.slug)}" style="display:flex;flex-direction:column;height:100%">
                          ${renderCoverMedia(art, idx + 3)}
                          <div class="content-card-body">
                            <span class="card-kicker">${escapeHtml(art.category)}</span>
                            <h3 class="card-title">${escapeHtml(art.title)}</h3>
                            <p class="card-summary">${escapeHtml(art.summary)}</p>
                            <div class="meta-inline-list">
                              ${art.tags
                                .slice(0, 2)
                                .map((tag) => `<span>#${escapeHtml(tag.name)}</span>`)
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
      </div>
    </section>

    <!-- 5. CAREER JOURNEY SECTION -->
    <section class="home-section reveal-section" id="career">
      <div class="container">
        <div class="section-header">
          <div class="section-heading-group">
            <span class="section-kicker">${escapeHtml(home.sections.career.kicker)}</span>
            <h2 class="section-title">${escapeHtml(home.sections.career.title)}</h2>
            <p class="section-subtitle">${escapeHtml(home.sections.career.subtitle)}</p>
          </div>
          <a href="${base}resume/" class="section-action-link">
            <span>${escapeHtml(ui.viewResume)}</span>
            ${arrowIcon}
          </a>
        </div>
        ${
          home.careerItems.length === 0
            ? renderEmptyState(ui, `${base}resume/`, ui.viewResume)
            : `<div class="timeline-list">
                ${home.careerItems
                  .slice(0, 2)
                  .map(
                    (role) => `
                  <article class="timeline-item">
                    <div class="timeline-top">
                      <h3 class="timeline-role">${escapeHtml(role.role)}</h3>
                      <span class="timeline-period tabular-nums">${escapeHtml(role.period)}</span>
                    </div>
                    <div class="timeline-company">${escapeHtml(role.company)}</div>
                    <p class="card-summary">${escapeHtml(role.summary)}</p>
                    <div style="display:flex;align-items:center;justify-content:space-between;flex-wrap:wrap;gap:12px;margin-top:4px">
                      <div class="meta-inline-list">
                        ${role.techs
                          .slice(0, 3)
                          .map((t) => `<span>${escapeHtml(t)}</span>`)
                          .join('<span class="meta-sep" aria-hidden="true">·</span>')}
                      </div>
                      <a href="${base}resume/#${escapeHtml(role.anchor)}" class="section-action-link" style="font-size:0.875rem">
                        <span>${escapeHtml(ui.viewResume)}</span>
                        ${arrowIcon}
                      </a>
                    </div>
                  </article>
                `
                  )
                  .join('')}
              </div>`
        }
      </div>
    </section>

    <!-- 6. SERVICES SECTION (4 Static Non-Clickable Cards) -->
    <section class="home-section is-tonal-band reveal-section" id="services">
      <div class="container">
        <div class="section-header">
          <div class="section-heading-group">
            <span class="section-kicker">${escapeHtml(home.sections.services.kicker)}</span>
            <h2 class="section-title">${escapeHtml(home.sections.services.title)}</h2>
            <p class="section-subtitle">${escapeHtml(home.sections.services.subtitle)}</p>
          </div>
        </div>
        <div class="grid-2x2">
          ${home.servicesItems
            .slice(0, 4)
            .map(
              (srv) => `
            <div class="card service-card">
              <div class="expertise-card-body">
                <span class="card-icon-box" aria-hidden="true">${icons[srv.icon] || icons.layers}</span>
                <h3 class="card-title">${escapeHtml(srv.title)}</h3>
                <p class="card-summary">${escapeHtml(srv.summary)}</p>
              </div>
            </div>
          `
            )
            .join('')}
        </div>
      </div>
    </section>

    <!-- 7. ABOUT ME SUMMARY SECTION (Links to Dedicated About Page & Resume) -->
    <section class="home-section reveal-section" id="about">
      <div class="container">
        <div class="about-layout">
          <div class="about-copy">
            <span class="section-kicker">${escapeHtml(home.sections.about.kicker)}</span>
            <h2 class="section-title">${escapeHtml(home.sections.about.title)}</h2>
            <p class="about-text">${escapeHtml(home.sections.about.bio)}</p>
            <div style="display:flex;flex-wrap:wrap;gap:12px">
              <a href="${base}about/" class="btn btn-primary">
                <span>${escapeHtml(aboutPage.moreAboutBtn)}</span>
                ${arrowIcon}
              </a>
              <a href="${base}resume/" class="btn btn-tonal">
                <span>${escapeHtml(home.sections.about.ctaLabel)}</span>
              </a>
            </div>
          </div>

          <div class="stats-row">
            ${home.sections.about.stats
              .slice(0, 3)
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
        </div>
      </div>
    </section>

    <!-- 8. CONTACT CTA BANNER + INLINE EXPANDABLE FORM -->
    <section class="home-section is-tonal-band reveal-section" id="contact-cta">
      <div class="container">
        <div class="contact-cta-banner">
          <div class="section-heading-group">
            <span class="section-kicker">${escapeHtml(home.sections.contactCta.kicker)}</span>
            <h2 class="section-title">${escapeHtml(home.sections.contactCta.title)}</h2>
            <p class="section-subtitle">${escapeHtml(home.sections.contactCta.subtitle)}</p>
          </div>
          <div style="display:flex;flex-wrap:wrap;gap:10px">
            <button
              type="button"
              class="btn btn-primary"
              id="toggle-inline-contact"
              aria-expanded="false"
              aria-controls="inline-contact-panel"
            >
              ${icons.mail}
              <span>${escapeHtml(home.sections.contactCta.toggleBtnLabel)}</span>
            </button>
            <a href="${base}contact/" class="btn btn-tonal">
              <span>${escapeHtml(ui.nav.contact)}</span>
              ${arrowIcon}
            </a>
          </div>
        </div>

        <div id="inline-contact-panel" class="inline-contact-panel" hidden></div>
      </div>
    </section>
  `;

  runHeroStagedAnimation(mainEl, home.hero);
  runSectionRevealObserver(mainEl);

  const toggleBtn = mainEl.querySelector('#toggle-inline-contact');
  const inlinePanel = mainEl.querySelector('#inline-contact-panel');
  let formMounted = false;

  if (toggleBtn && inlinePanel) {
    toggleBtn.addEventListener('click', () => {
      const isHidden = inlinePanel.hasAttribute('hidden');
      if (isHidden) {
        inlinePanel.removeAttribute('hidden');
        toggleBtn.setAttribute('aria-expanded', 'true');
        toggleBtn.querySelector('span').textContent = home.sections.contactCta.closeBtnLabel;
        if (!formMounted) {
          mountContactForm(inlinePanel, content, 'home-inline-contact');
          formMounted = true;
        }
      } else {
        inlinePanel.setAttribute('hidden', '');
        toggleBtn.setAttribute('aria-expanded', 'false');
        toggleBtn.querySelector('span').textContent = home.sections.contactCta.toggleBtnLabel;
      }
    });
  }
}

function runHeroStagedAnimation(rootEl, heroCopy) {
  const prefersReduced =
    window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  const stages = Array.from(rootEl.querySelectorAll('.hero-stage'));
  const cmd1El = rootEl.querySelector('[data-hero-cmd-1]');
  const cmd2El = rootEl.querySelector('[data-hero-cmd-2]');

  if (prefersReduced || !cmd1El || !cmd2El) {
    document.documentElement.classList.remove('js-hero-staged');
    stages.forEach((s) => s.classList.add('is-revealed'));
    return;
  }

  document.documentElement.classList.add('js-hero-staged');
  const cmd1Full = heroCopy.commands[0];
  const cmd2Full = heroCopy.commands[1];

  cmd1El.textContent = '';
  cmd2El.textContent = '';

  const typeText = (el, text, speed, done) => {
    let idx = 0;
    const step = () => {
      if (!document.body.contains(el)) return;
      idx += 1;
      el.textContent = text.slice(0, idx);
      if (idx < text.length) {
        window.setTimeout(step, speed);
      } else if (done) {
        done();
      }
    };
    step();
  };

  const revealStage = (n) => {
    const target = rootEl.querySelector(`[data-hero-stage="${n}"]`);
    if (target) target.classList.add('is-revealed');
  };

  typeText(cmd1El, cmd1Full, 26, () => {
    revealStage(1);
    window.setTimeout(() => {
      revealStage(2);
      typeText(cmd2El, cmd2Full, 20, () => {
        revealStage(3);
        window.setTimeout(() => {
          revealStage(4);
        }, 120);
      });
    }, 120);
  });
}

function runSectionRevealObserver(rootEl) {
  const sections = Array.from(rootEl.querySelectorAll('.reveal-section'));
  const prefersReduced =
    window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  if (prefersReduced || !('IntersectionObserver' in window)) {
    document.documentElement.classList.remove('js-motion');
    sections.forEach((s) => s.classList.add('is-visible'));
    return;
  }

  document.documentElement.classList.add('js-motion');
  const observer = new IntersectionObserver(
    (entries) => {
      entries.forEach((entry) => {
        if (entry.isIntersecting) {
          entry.target.classList.add('is-visible');
          observer.unobserve(entry.target);
        }
      });
    },
    { threshold: 0.08, rootMargin: '0px 0px -30px 0px' }
  );

  sections.forEach((sec) => observer.observe(sec));
}
