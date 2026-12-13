import { escapeHtml, icons } from '../utils/icons.js';

function generateCaptchaCode() {
  const chars = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
  let result = '';
  for (let i = 0; i < 6; i += 1) {
    result += chars.charAt(Math.floor(Math.random() * chars.length));
  }
  return result;
}

/**
 * Renders and wires an accessible bilingual contact form with client validation,
 * 6-character CAPTCHA challenge, loading state, value retention on error, and thank-you replacement.
 */
export function mountContactForm(container, content, formIdPrefix = 'contact') {
  if (!container) return;

  const copy = content.ui.contactForm;
  let captchaCode = generateCaptchaCode();
  let isSubmitting = false;

  const state = {
    fullName: '',
    email: '',
    phone: '',
    subject: '',
    message: '',
    captchaInput: '',
    errors: {},
    submitted: false,
  };

  function validate() {
    const errors = {};
    if (!state.fullName.trim()) {
      errors.fullName = copy.errors.fullName;
    }
    const emailVal = state.email.trim();
    if (!emailVal || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(emailVal)) {
      errors.email = copy.errors.email;
    }
    if (!state.subject.trim()) {
      errors.subject = copy.errors.subject;
    }
    if (state.message.trim().length < 10) {
      errors.message = copy.errors.message;
    }
    if (state.captchaInput.trim().toUpperCase() !== captchaCode) {
      errors.captcha = copy.errors.captcha;
    }
    return errors;
  }

  function render() {
    if (state.submitted) {
      container.innerHTML = `
        <div class="form-success-box" role="status" aria-live="polite">
          <div class="form-success-title">${escapeHtml(copy.successTitle)}</div>
          <p>${escapeHtml(copy.successBody)}</p>
          <div>
            <button type="button" class="btn btn-secondary" data-reset-form>
              ${escapeHtml(copy.sendAnother)}
            </button>
          </div>
        </div>
      `;
      const resetBtn = container.querySelector('[data-reset-form]');
      if (resetBtn) {
        resetBtn.addEventListener('click', () => {
          state.fullName = '';
          state.email = '';
          state.phone = '';
          state.subject = '';
          state.message = '';
          state.captchaInput = '';
          state.errors = {};
          state.submitted = false;
          captchaCode = generateCaptchaCode();
          render();
        });
      }
      return;
    }

    container.innerHTML = `
      <form class="form-grid" novalidate id="${formIdPrefix}-form">
        <div class="form-row-2">
          <div class="form-field">
            <label class="form-label" for="${formIdPrefix}-name">${escapeHtml(copy.fullName)}</label>
            <input
              id="${formIdPrefix}-name"
              name="fullName"
              type="text"
              class="field-input"
              required
              value="${escapeHtml(state.fullName)}"
              aria-invalid="${state.errors.fullName ? 'true' : 'false'}"
            />
            ${state.errors.fullName ? `<span class="form-error" role="alert">${escapeHtml(state.errors.fullName)}</span>` : ''}
          </div>
          <div class="form-field">
            <label class="form-label" for="${formIdPrefix}-email">${escapeHtml(copy.email)}</label>
            <input
              id="${formIdPrefix}-email"
              name="email"
              type="email"
              class="field-input"
              required
              dir="ltr"
              value="${escapeHtml(state.email)}"
              aria-invalid="${state.errors.email ? 'true' : 'false'}"
            />
            ${state.errors.email ? `<span class="form-error" role="alert">${escapeHtml(state.errors.email)}</span>` : ''}
          </div>
        </div>

        <div class="form-row-2">
          <div class="form-field">
            <label class="form-label" for="${formIdPrefix}-phone">${escapeHtml(copy.phone)}</label>
            <input
              id="${formIdPrefix}-phone"
              name="phone"
              type="tel"
              class="field-input"
              dir="ltr"
              value="${escapeHtml(state.phone)}"
            />
          </div>
          <div class="form-field">
            <label class="form-label" for="${formIdPrefix}-subject">${escapeHtml(copy.subject)}</label>
            <input
              id="${formIdPrefix}-subject"
              name="subject"
              type="text"
              class="field-input"
              required
              value="${escapeHtml(state.subject)}"
              aria-invalid="${state.errors.subject ? 'true' : 'false'}"
            />
            ${state.errors.subject ? `<span class="form-error" role="alert">${escapeHtml(state.errors.subject)}</span>` : ''}
          </div>
        </div>

        <div class="form-field">
          <label class="form-label" for="${formIdPrefix}-message">${escapeHtml(copy.message)}</label>
          <textarea
            id="${formIdPrefix}-message"
            name="message"
            class="field-textarea"
            required
            aria-invalid="${state.errors.message ? 'true' : 'false'}"
          >${escapeHtml(state.message)}</textarea>
          ${state.errors.message ? `<span class="form-error" role="alert">${escapeHtml(state.errors.message)}</span>` : ''}
        </div>

        <div class="form-field">
          <label class="form-label" for="${formIdPrefix}-captcha">${escapeHtml(copy.captchaLabel)}</label>
          <div class="captcha-box">
            <span class="captcha-code-display" aria-label="Security code">${escapeHtml(captchaCode)}</span>
            <button type="button" class="btn btn-ghost" data-refresh-captcha aria-label="${escapeHtml(copy.captchaRefresh)}">
              ${icons.refresh}
              <span>${escapeHtml(copy.captchaRefresh)}</span>
            </button>
            <input
              id="${formIdPrefix}-captcha"
              name="captcha"
              type="text"
              maxlength="6"
              autocomplete="off"
              class="field-input"
              style="max-width: 180px"
              dir="ltr"
              placeholder="${escapeHtml(copy.captchaPlaceholder)}"
              value="${escapeHtml(state.captchaInput)}"
              aria-invalid="${state.errors.captcha ? 'true' : 'false'}"
            />
          </div>
          ${state.errors.captcha ? `<span class="form-error" role="alert">${escapeHtml(state.errors.captcha)}</span>` : ''}
        </div>

        <div>
          <button type="submit" class="btn btn-primary" ${isSubmitting ? 'disabled' : ''}>
            ${isSubmitting ? `<span class="spinner" aria-hidden="true"></span><span>${escapeHtml(copy.submitting)}</span>` : `${icons.send}<span>${escapeHtml(copy.submit)}</span>`}
          </button>
        </div>
      </form>
    `;

    const form = container.querySelector('form');
    const refreshBtn = container.querySelector('[data-refresh-captcha]');

    if (form) {
      form.addEventListener('input', (e) => {
        const target = e.target;
        if (!target || !target.name) return;
        if (target.name === 'captcha') {
          state.captchaInput = target.value;
        } else {
          state[target.name] = target.value;
        }
      });

      form.addEventListener('submit', (e) => {
        e.preventDefault();
        if (isSubmitting) return;
        const errors = validate();
        state.errors = errors;
        if (Object.keys(errors).length > 0) {
          render();
          return;
        }
        isSubmitting = true;
        render();
        window.setTimeout(() => {
          isSubmitting = false;
          state.submitted = true;
          render();
        }, 500);
      });
    }

    if (refreshBtn) {
      refreshBtn.addEventListener('click', () => {
        captchaCode = generateCaptchaCode();
        state.captchaInput = '';
        render();
      });
    }
  }

  render();
}
