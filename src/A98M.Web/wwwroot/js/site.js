(() => {
    const root = document.documentElement;
    const dark = matchMedia('(prefers-color-scheme: dark)');
    const desktop = matchMedia('(min-width: 56rem)');
    const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)');
    const preferences = ['system', 'light', 'dark'];
    let preference = 'system';

    try {
        const saved = sessionStorage.getItem('a98m.theme');
        if (preferences.includes(saved)) preference = saved;
    } catch {
        // Storage can be disabled. The current page still supports theme changes.
    }

    function applyTheme() {
        const theme = preference === 'system' ? (dark.matches ? 'dark' : 'light') : preference;
        root.dataset.theme = theme;
        root.dataset.bsTheme = theme;
    }

    applyTheme();
    dark.addEventListener('change', applyTheme);

    document.addEventListener('DOMContentLoaded', () => {
        const themeSelect = document.querySelector('[data-site-theme]');
        themeSelect.value = preference;
        themeSelect.hidden = false;
        themeSelect.addEventListener('change', () => {
            preference = themeSelect.value;
            applyTheme();
            try {
                sessionStorage.setItem('a98m.theme', preference);
            } catch {
                // Keep the theme active for this page.
            }
        });

        const header = document.querySelector('.site-header');
        const backTop = document.querySelector('.site-back-top');
        const updateScroll = () => {
            header.classList.toggle('is-compact', window.scrollY > 24);
            backTop.hidden = window.scrollY <= 500;
        };
        updateScroll();
        window.addEventListener('scroll', updateScroll, { passive: true });
        window.addEventListener('pageshow', updateScroll);
        backTop.addEventListener('click', event => {
            event.preventDefault();
            header.querySelector('.site-brand').focus({ preventScroll: true });
            window.scrollTo({ top: 0, behavior: reducedMotion.matches ? 'instant' : 'smooth' });
        });

        const menu = document.getElementById('site-menu');
        const toggle = document.querySelector('.site-menu-toggle');
        if (typeof menu.showModal === 'function') {
            root.classList.add('has-site-menu');
            toggle.addEventListener('click', () => {
                menu.showModal();
                toggle.setAttribute('aria-expanded', 'true');
            });
            menu.addEventListener('click', event => {
                if (event.target === menu || event.target.closest('a')) menu.close();
            });
            menu.addEventListener('close', () => {
                toggle.setAttribute('aria-expanded', 'false');
                (desktop.matches ? header.querySelector('.site-brand') : toggle).focus({ preventScroll: true });
            });
            desktop.addEventListener('change', event => {
                if (event.matches && menu.open) menu.close();
            });
        }

        const language = document.querySelector('.site-language');
        language.addEventListener('keydown', event => {
            if (event.key === 'Escape' && language.open) {
                language.open = false;
                language.querySelector('summary').focus();
            }
        });
        document.addEventListener('click', event => {
            if (!language.contains(event.target)) language.open = false;
        });
    });
})();
