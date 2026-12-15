(() => {
    const root = document.documentElement;
    const dark = matchMedia('(prefers-color-scheme: dark)');
    const mobile = matchMedia('(max-width: 960px)');
    const reduceMotion = matchMedia('(prefers-reduced-motion: reduce)');
    const preferences = ['light', 'dark', 'system'];
    let preference = 'system';

    try {
        const saved = localStorage.getItem('portfolio_theme') ?? sessionStorage.getItem('a98m.theme');
        if (preferences.includes(saved)) preference = saved;
    } catch {
        // The current page still supports theme changes when storage is disabled.
    }

    function applyTheme() {
        root.classList.toggle('dark', preference === 'dark' || (preference === 'system' && dark.matches));
    }

    applyTheme();
    dark.addEventListener('change', applyTheme);

    document.addEventListener('DOMContentLoaded', () => {
        const dropdowns = [...document.querySelectorAll('.dropdown [aria-controls]')];
        function setExpanded(button, open) {
            button.setAttribute('aria-expanded', String(open));
            document.getElementById(button.getAttribute('aria-controls')).hidden = !open;
        }

        for (const button of dropdowns) {
            button.addEventListener('click', () => {
                const open = button.getAttribute('aria-expanded') === 'false';
                dropdowns.forEach(item => setExpanded(item, item === button && open));
            });
        }
        document.addEventListener('click', event => {
            for (const button of dropdowns) {
                if (!button.closest('.dropdown').contains(event.target)) setExpanded(button, false);
            }
        });

        const themeButtons = document.querySelectorAll('[data-set-theme]');
        function updateThemeControls() {
            for (const button of themeButtons) {
                const active = button.dataset.setTheme === preference;
                button.classList.toggle(button.classList.contains('segmented-btn') ? 'is-active' : 'is-selected', active);
                button.setAttribute('aria-pressed', String(active));
                if (active && button.dataset.themeLabel) {
                    document.getElementById('active-theme-label').textContent = button.dataset.themeLabel;
                }
            }
            document.querySelectorAll('[data-theme-icon]').forEach(icon => {
                icon.hidden = icon.dataset.themeIcon !== preference;
            });
        }
        updateThemeControls();
        for (const button of themeButtons) {
            button.addEventListener('click', () => {
                preference = button.dataset.setTheme;
                applyTheme();
                updateThemeControls();
                try {
                    localStorage.setItem('portfolio_theme', preference);
                } catch {
                    // Keep the theme active for this page.
                }
                const toggle = document.getElementById('theme-toggle-btn');
                if (button.dataset.themeLabel) {
                    setExpanded(toggle, false);
                    toggle.focus();
                }
            });
        }

        const header = document.getElementById('site-header');
        const brand = document.getElementById('brand-logo-link');
        const backTop = document.getElementById('back-to-top');
        function updateScroll() {
            header.classList.toggle('is-scrolled', scrollY > 20);
            document.body.classList.toggle('header-compact', scrollY > 20);
            backTop.hidden = scrollY <= 500;
            backTop.classList.toggle('is-visible', !backTop.hidden);
        }
        updateScroll();
        addEventListener('scroll', updateScroll, { passive: true });
        addEventListener('pageshow', updateScroll);
        backTop.addEventListener('click', () => {
            brand.focus({ preventScroll: true });
            scrollTo({ top: 0, behavior: reduceMotion.matches ? 'instant' : 'smooth' });
        });

        const drawer = document.getElementById('mobile-drawer');
        const backdrop = document.getElementById('drawer-backdrop');
        const toggle = document.getElementById('mobile-menu-btn');
        const close = document.getElementById('drawer-close-btn');
        const background = [header, document.getElementById('main-content'), document.getElementById('site-footer'),
            document.getElementById('skip-to-content'), backTop];
        let hideDrawer;
        function setDrawer(open) {
            clearTimeout(hideDrawer);
            drawer.inert = !open;
            toggle.setAttribute('aria-expanded', String(open));
            background.forEach(element => { element.inert = open; });
            document.body.classList.toggle('drawer-open', open);
            if (open) {
                drawer.hidden = backdrop.hidden = false;
                drawer.getBoundingClientRect();
                drawer.classList.add('is-open');
                backdrop.classList.add('is-open');
                close.focus();
            } else {
                drawer.classList.remove('is-open');
                backdrop.classList.remove('is-open');
                hideDrawer = setTimeout(() => { drawer.hidden = backdrop.hidden = true; }, reduceMotion.matches ? 0 : 260);
                (mobile.matches ? toggle : brand).focus({ preventScroll: true });
            }
        }
        toggle.addEventListener('click', () => setDrawer(true));
        close.addEventListener('click', () => setDrawer(false));
        backdrop.addEventListener('click', () => setDrawer(false));
        mobile.addEventListener('change', () => {
            if (!mobile.matches && toggle.getAttribute('aria-expanded') === 'true') setDrawer(false);
        });

        document.addEventListener('keydown', event => {
            if (event.key === 'Escape') {
                if (toggle.getAttribute('aria-expanded') === 'true') setDrawer(false);
                for (const button of dropdowns) {
                    if (button.getAttribute('aria-expanded') !== 'true') continue;
                    setExpanded(button, false);
                    button.focus();
                }
            }
            if (event.key === 'Tab' && toggle.getAttribute('aria-expanded') === 'true') {
                const focusable = [...drawer.querySelectorAll('a[href], button')];
                const edge = event.shiftKey ? focusable[0] : focusable.at(-1);
                if (document.activeElement === edge) {
                    event.preventDefault();
                    (event.shiftKey ? focusable.at(-1) : focusable[0]).focus();
                }
            }
        });

        document.querySelectorAll('[data-panel-toggle]').forEach(button => {
            button.addEventListener('click', () => {
                const open = button.getAttribute('aria-expanded') === 'false';
                setExpanded(button, open);
                const label = button.querySelector('span');
                if (button.dataset.openLabel && label) {
                    label.textContent = open ? button.dataset.closeLabel : button.dataset.openLabel;
                }
            });
        });

        const filters = document.getElementById('blog-filter-form');
        if (filters) {
            filters.classList.add('is-interactive');
            filters.querySelectorAll('select').forEach(select => {
                select.addEventListener('change', () => filters.requestSubmit());
            });
        }
    });
})();
