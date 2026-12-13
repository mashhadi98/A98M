import { escapeHtml, icons } from '../utils/icons.js';

export function renderErrorView(mainEl, content, statusCode = 404) {
  const { lang, ui } = content;
  const base = `/${lang}`;
  const errorData = ui.errors[statusCode] || ui.errors[404];
  const arrowBack = lang === 'fa' ? icons.arrowRight : icons.arrowLeft;

  mainEl.innerHTML = `
    <section class="error-page">
      <div class="container">
        <div class="error-terminal">
          <div class="terminal-titlebar">
            <div class="terminal-dots" aria-hidden="true">
              <span class="terminal-dot dot-red"></span>
              <span class="terminal-dot dot-amber"></span>
              <span class="terminal-dot dot-green"></span>
            </div>
            <span class="terminal-title">status — ${escapeHtml(String(statusCode))}</span>
            <span class="terminal-title">${escapeHtml(lang.toUpperCase())}</span>
          </div>
          <div class="error-terminal-body">
            <div class="terminal-cmd-line">
              <span class="terminal-prompt-symbol">$</span>
              <span>GET ${escapeHtml(window.location.pathname)}</span>
            </div>
            <div class="error-code-line">${escapeHtml(errorData.code)}</div>
            <h1 class="error-title">${escapeHtml(errorData.title)}</h1>
            <p class="error-desc">${escapeHtml(errorData.desc)}</p>
            <div class="error-actions">
              <a href="${base}/" class="btn btn-primary">
                ${arrowBack}
                <span>${escapeHtml(ui.backHome)}</span>
              </a>
            </div>
          </div>
        </div>
      </div>
    </section>
  `;
}
