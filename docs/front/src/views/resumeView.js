import { ASSETS, CONTACT_SETTINGS } from '../data/siteContent.js';
import { escapeHtml, icons } from '../utils/icons.js';

export function renderResumeView(mainEl, content) {
  const { lang, resume, ui } = content;
  const base = `/${lang}`;

  const contactItems = [
    CONTACT_SETTINGS.email && { label: CONTACT_SETTINGS.email, href: `mailto:${CONTACT_SETTINGS.email}` },
    CONTACT_SETTINGS.linkedin && { label: 'LinkedIn', href: CONTACT_SETTINGS.linkedin },
    CONTACT_SETTINGS.github && { label: 'GitHub', href: CONTACT_SETTINGS.github },
    CONTACT_SETTINGS.telegram && { label: 'Telegram', href: CONTACT_SETTINGS.telegram },
  ].filter(Boolean);

  mainEl.innerHTML = `
    <section class="resume-page-wrap">
      <div class="container">
        <div class="no-print">
          <nav class="breadcrumb" aria-label="Breadcrumb">
            <a href="${base}/">${escapeHtml(ui.nav.home)}</a>
            <span class="breadcrumb-sep" aria-hidden="true">/</span>
            <span aria-current="page">${escapeHtml(ui.nav.resume)}</span>
          </nav>

          <div class="resume-actions-bar">
            <div>
              <h1 class="page-title">${escapeHtml(resume.pageTitle)}</h1>
              <p class="page-lead">${escapeHtml(resume.pageLead)}</p>
            </div>
            <div class="resume-action-buttons">
              <button type="button" class="btn btn-primary" id="resume-print-btn">
                ${icons.printer}
                <span>${escapeHtml(resume.printBtn)}</span>
              </button>
              <button type="button" class="btn btn-tonal" id="resume-download-btn">
                ${icons.download}
                <span>${escapeHtml(resume.downloadBtn)}</span>
              </button>
            </div>
          </div>
          <p id="resume-download-hint" style="font-size:0.875rem;color:var(--text-muted);margin-bottom:16px" hidden>
            ${escapeHtml(resume.downloadNotice)}
          </p>
        </div>

        <!-- PDF-Faithful Resume Sheet (Dark Teal #002D34 + Purple Rail + Diamond Portrait) -->
        <div class="resume-sheet">
          <aside class="resume-rail">
            <div class="diamond-portrait-wrap">
              <div class="diamond-frame">
                <img
                  src="${escapeHtml(ASSETS.portrait)}"
                  alt="${escapeHtml(resume.fullName)}"
                  referrerpolicy="no-referrer"
                />
              </div>
            </div>

            <div>
              <span class="resume-section-badge">${escapeHtml(resume.skillsBadge)}</span>
              <div class="resume-rail-list">
                ${resume.skillGroups
                  .map(
                    (sg) => `
                  <div style="margin-bottom:8px">
                    <div style="font-weight:700;color:#ffffff">${escapeHtml(sg.label)}</div>
                    <div style="color:var(--resume-muted);font-size:0.8125rem">${escapeHtml(sg.value)}</div>
                  </div>
                `
                  )
                  .join('')}
              </div>
            </div>

            <div>
              <span class="resume-section-badge">${escapeHtml(resume.languagesBadge)}</span>
              <div class="resume-rail-list">
                ${resume.languages
                  .map(
                    (l) => `
                  <div>
                    <strong style="color:#ffffff">${escapeHtml(l.name)}</strong>
                    <span style="color:var(--resume-muted)"> — ${escapeHtml(l.level)}</span>
                  </div>
                `
                  )
                  .join('')}
              </div>
            </div>

            ${
              contactItems.length > 0
                ? `<div>
                    <span class="resume-section-badge">${escapeHtml(resume.contactBadge)}</span>
                    <div class="resume-rail-list">
                      ${contactItems
                        .map(
                          (c) =>
                            `<a href="${escapeHtml(c.href)}" target="_blank" rel="noopener noreferrer" style="color:var(--resume-lavender);text-decoration:underline;word-break:break-word">${escapeHtml(c.label)}</a>`
                        )
                        .join('')}
                    </div>
                  </div>`
                : ''
            }
          </aside>

          <div class="resume-main">
            <div>
              <h2 class="resume-name">${escapeHtml(resume.fullName)}</h2>
              <div class="resume-role-title">${escapeHtml(resume.roleTitle)}</div>
              <div class="resume-divider"></div>
            </div>

            <div>
              <span class="resume-section-badge">${escapeHtml(resume.summaryBadge)}</span>
              <p style="line-height:1.8;color:var(--resume-text)">${escapeHtml(resume.summaryText)}</p>
            </div>

            <div>
              <span class="resume-section-badge">${escapeHtml(resume.experienceBadge)}</span>
              <div>
                ${resume.experiences
                  .map(
                    (exp) => `
                  <article class="resume-exp-item" id="${escapeHtml(exp.anchor)}">
                    <div class="resume-exp-head">
                      <h3 class="resume-exp-role">${escapeHtml(exp.role)}</h3>
                      <span class="resume-exp-period tabular-nums">${escapeHtml(exp.period)}</span>
                    </div>
                    <div class="resume-exp-company">${escapeHtml(exp.company)}</div>
                    <ul class="resume-bullets">
                      ${exp.bullets.map((b) => `<li>${escapeHtml(b)}</li>`).join('')}
                    </ul>
                  </article>
                `
                  )
                  .join('')}
              </div>
            </div>

            <div>
              <span class="resume-section-badge">${escapeHtml(resume.educationBadge)}</span>
              ${resume.education
                .map(
                  (ed) => `
                <div class="resume-exp-head">
                  <div>
                    <strong style="color:#ffffff">${escapeHtml(ed.degree)}</strong>
                    <div style="color:var(--resume-muted);font-size:0.875rem">${escapeHtml(ed.school)}</div>
                  </div>
                  <span class="resume-exp-period tabular-nums">${escapeHtml(ed.period)}</span>
                </div>
              `
                )
                .join('')}
            </div>
          </div>
        </div>
      </div>
    </section>
  `;

  const printBtn = mainEl.querySelector('#resume-print-btn');
  const downloadBtn = mainEl.querySelector('#resume-download-btn');
  const hint = mainEl.querySelector('#resume-download-hint');

  if (printBtn) {
    printBtn.addEventListener('click', () => window.print());
  }
  if (downloadBtn) {
    downloadBtn.addEventListener('click', () => {
      if (hint) hint.removeAttribute('hidden');
      window.print();
    });
  }
}
