import { CONTACT_SETTINGS } from '../data/siteContent.js';
import { mountContactForm } from '../components/contactForm.js';
import { escapeHtml, icons } from '../utils/icons.js';

export function renderContactView(mainEl, content) {
  const { lang, contactPage, ui } = content;
  const base = `/${lang}`;

  const methods = [
    CONTACT_SETTINGS.email && {
      icon: icons.mail,
      label: CONTACT_SETTINGS.email,
      href: `mailto:${CONTACT_SETTINGS.email}`,
      external: false,
    },
    CONTACT_SETTINGS.linkedin && {
      icon: icons.linkedin,
      label: 'LinkedIn',
      href: CONTACT_SETTINGS.linkedin,
      external: true,
    },
    CONTACT_SETTINGS.github && {
      icon: icons.github,
      label: 'GitHub',
      href: CONTACT_SETTINGS.github,
      external: true,
    },
    CONTACT_SETTINGS.telegram && {
      icon: icons.send,
      label: 'Telegram',
      href: CONTACT_SETTINGS.telegram,
      external: true,
    },
  ].filter(Boolean);

  mainEl.innerHTML = `
    <section class="page-header-band">
      <div class="container">
        <nav class="breadcrumb" aria-label="Breadcrumb">
          <a href="${base}/">${escapeHtml(ui.nav.home)}</a>
          <span class="breadcrumb-sep" aria-hidden="true">/</span>
          <span aria-current="page">${escapeHtml(ui.nav.contact)}</span>
        </nav>
        <h1 class="page-title">${escapeHtml(contactPage.title)}</h1>
        <p class="page-lead">${escapeHtml(contactPage.subtitle)}</p>
      </div>
    </section>

    <section class="page-body-section">
      <div class="container contact-grid">
        <aside class="contact-info-card">
          <h2 class="card-title">${escapeHtml(contactPage.introTitle)}</h2>
          <p class="card-summary" style="margin-top:10px">${escapeHtml(contactPage.introText)}</p>

          ${
            methods.length > 0
              ? `<div class="contact-methods-list">
                  ${methods
                    .map(
                      (m) => `
                    <a href="${escapeHtml(m.href)}" class="contact-method-item" ${m.external ? 'target="_blank" rel="noopener noreferrer"' : ''}>
                      <span aria-hidden="true" style="display:inline-flex">${m.icon}</span>
                      <span style="font-weight:500">${escapeHtml(m.label)}</span>
                    </a>
                  `
                    )
                    .join('')}
                </div>`
              : ''
          }
        </aside>

        <div class="contact-form-card" id="contact-page-form-host"></div>
      </div>
    </section>
  `;

  const host = mainEl.querySelector('#contact-page-form-host');
  mountContactForm(host, content, 'contact-page');
}
