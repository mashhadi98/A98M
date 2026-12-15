let googleScript;
const fragmentHeader = 'X-Contact-Fragment';

function googleApi() {
    if (googleScript) return googleScript;
    googleScript = new Promise((resolve, reject) => {
        const script = document.createElement('script');
        const language = document.documentElement.lang === 'fa' ? 'fa' : 'en';
        script.src = `https://www.recaptcha.net/recaptcha/api.js?render=explicit&hl=${language}`;
        script.async = true;
        const fail = () => {
            clearTimeout(timeout);
            script.remove();
            reject(new Error('reCAPTCHA unavailable'));
        };
        const timeout = setTimeout(fail, 10000);
        script.addEventListener('error', fail, { once: true });
        script.addEventListener('load', () => {
            if (!window.grecaptcha?.ready) return fail();
            window.grecaptcha.ready(() => {
                clearTimeout(timeout);
                resolve(window.grecaptcha);
            });
        }, { once: true });
        document.head.append(script);
    }).catch(error => {
        googleScript = undefined;
        throw error;
    });
    return googleScript;
}

function initializeGoogle(panel) {
    const widget = panel.querySelector('[data-contact-google]');
    if (!widget || widget.dataset.bound || panel.closest('[hidden]')) return;
    widget.dataset.bound = 'true';
    const mount = widget.querySelector('[data-google-widget]');
    const status = widget.querySelector('[data-google-status]');
    const retry = widget.querySelector('[data-google-retry]');
    const show = message => {
        status.textContent = message;
        retry.hidden = !message;
    };
    const load = async () => {
        show('');
        try {
            const api = await googleApi();
            if (!widget.isConnected) return;
            if (widget.dataset.widgetId !== undefined) {
                api.reset(Number(widget.dataset.widgetId));
                return;
            }
            widget.dataset.widgetId = api.render(mount, {
                sitekey: widget.dataset.contactGoogle,
                size: widget.clientWidth < 304 ? 'compact' : 'normal',
                callback: () => show(''),
                'error-callback': () => show(widget.dataset.googleError),
                'expired-callback': () => show(widget.dataset.googleExpired)
            });
        } catch {
            show(widget.dataset.googleError);
        }
    };
    retry.addEventListener('click', load);
    load();
}

document.querySelectorAll('[data-contact-panel]').forEach(initializeGoogle);
const inlinePanel = document.getElementById('inline-contact-panel');
if (inlinePanel) {
    const visibility = new MutationObserver(() => initializeGoogle(inlinePanel.querySelector('[data-contact-panel]')));
    visibility.observe(inlinePanel, { attributeFilter: ['hidden'] });
}

document.addEventListener('submit', async event => {
    const form = event.target;
    if (!form.matches('[data-contact-form]')) return;
    event.preventDefault();
    if (form.getAttribute('aria-busy') === 'true') return;

    const panel = form.closest('[data-contact-panel]');
    const status = form.querySelector('[data-contact-status]');
    const body = new URLSearchParams(new FormData(form, event.submitter));
    const buttons = [...form.querySelectorAll('button[type="submit"]')];
    form.setAttribute('aria-busy', 'true');
    status.textContent = form.dataset.loading;
    buttons.forEach(button => { button.disabled = true; });
    try {
        const response = await fetch(form.action, {
            method: 'POST', body, headers: { [fragmentHeader]: '1' }
        });
        if (response.headers.get(fragmentHeader) !== '1') throw new Error('Invalid contact response');
        const template = document.createElement('template');
        template.innerHTML = await response.text();
        const replacement = template.content.querySelector('[data-contact-panel]');
        if (!replacement) throw new Error('Missing contact form');
        const widgetId = form.querySelector('[data-widget-id]')?.dataset.widgetId;
        if (widgetId !== undefined) {
            try { window.grecaptcha?.reset(Number(widgetId)); } catch {
                // Continue rendering the server response if the widget has already stopped.
            }
        }
        panel.replaceWith(replacement);
        initializeGoogle(replacement);
        (replacement.querySelector('[data-contact-focus]') ??
            replacement.querySelector('[name="CaptchaAnswer"]'))?.focus();
    } catch {
        status.textContent = form.dataset.requestError;
        buttons.forEach(button => { button.disabled = false; });
        form.removeAttribute('aria-busy');
    }
});
