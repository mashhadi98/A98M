import { CONTACT_SETTINGS, SITE_CONTENT } from './data/siteContent.js';
import { escapeHtml, icons } from './utils/icons.js';
import { renderHomeView } from './views/homeView.js';
import { renderAboutView } from './views/aboutView.js';
import { renderBlogArchiveView, renderBlogDetailView } from './views/blogView.js';
import { renderProjectsListView, renderProjectDetailView } from './views/projectsView.js';
import { renderResumeView } from './views/resumeView.js';
import { renderContactView } from './views/contactView.js';
import { renderErrorView } from './views/errorView.js';

const THEME_STORAGE_KEY = 'portfolio_theme';
const SESSION_VIEWS_KEY = 'portfolio_session_views';

const state = {
  lang: 'fa',
  pageType: 'home',
  themePref: 'system',
  sessionViews: loadSessionViews(),
  drawerOpen: false,
  lastFocusedBeforeDrawer: null,
};

function loadSessionViews() {
  try {
    const raw = sessionStorage.getItem(SESSION_VIEWS_KEY);
    return raw ? JSON.parse(raw) : {};
  } catch {
    return {};
  }
}

function saveSessionViews(views) {
  try {
    sessionStorage.setItem(SESSION_VIEWS_KEY, JSON.stringify(views));
  } catch {}
}

function getThemePref() {
  try {
    const val = sessionStorage.getItem(THEME_STORAGE_KEY);
    if (val === 'light' || val === 'dark' || val === 'system') return val;
  } catch {}
  return 'system';
}

function applyTheme(pref) {
  state.themePref = pref;
  try {
    sessionStorage.setItem(THEME_STORAGE_KEY, pref);
  } catch {}

  const sysDark =
    window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches;
  const isDark = pref === 'dark' || (pref === 'system' && sysDark);
  document.documentElement.classList.toggle('dark', isDark);
  document.documentElement.dataset.themePref = pref;
  updateThemeControls();
}

function detectPageContext() {
  const path = (window.location.pathname || '/').toLowerCase();
  const bodyLang = document.documentElement.lang === 'en' ? 'en' : 'fa';
  const lang = path.startsWith('/en/') || path === '/en' ? 'en' : path.startsWith('/fa/') || path === '/fa' ? 'fa' : bodyLang;
  const pageType = document.body.getAttribute('data-page') || 'home';
  return { lang, pageType };
}

function getSwitchLanguageUrl(targetLang) {
  const pageType = state.pageType;
  const currentContent = SITE_CONTENT[state.lang];
  const targetContent = SITE_CONTENT[targetLang];
  const params = new URLSearchParams(window.location.search || '');
  const slug = params.get('slug') || '';

  if (pageType === 'home') return `/${targetLang}/`;
  if (pageType === 'about') return `/${targetLang}/about/`;
  if (pageType === 'blog-list') return `/${targetLang}/blog/`;
  if (pageType === 'projects-list') return `/${targetLang}/projects/`;
  if (pageType === 'resume') return `/${targetLang}/resume/`;
  if (pageType === 'contact') return `/${targetLang}/contact/`;

  if (pageType === 'blog-detail' && slug) {
    const art = currentContent.articles.find((a) => a.slug === slug);
    if (
      art &&
      art.counterpartSlug &&
      targetContent.articles.some((t) => t.slug === art.counterpartSlug)
    ) {
      return `/${targetLang}/blog/detail.html?slug=${encodeURIComponent(art.counterpartSlug)}`;
    }
    return `/${targetLang}/`;
  }

  if (pageType === 'project-detail' && slug) {
    const proj = currentContent.projects.find((p) => p.slug === slug);
    if (
      proj &&
      proj.counterpartSlug &&
      targetContent.projects.some((t) => t.slug === proj.counterpartSlug)
    ) {
      return `/${targetLang}/projects/detail.html?slug=${encodeURIComponent(proj.counterpartSlug)}`;
    }
    return `/${targetLang}/`;
  }

  return `/${targetLang}/`;
}

function renderPage() {
  const { lang, pageType } = detectPageContext();
  state.lang = lang;
  state.pageType = pageType;

  const content = SITE_CONTENT[lang];
  document.documentElement.lang = content.lang;
  document.documentElement.dir = content.dir;

  renderChrome(content);

  const mainEl = document.getElementById('main-content');
  const progressBar = document.getElementById('reading-progress-bar');
  const params = new URLSearchParams(window.location.search || '');

  if (progressBar) {
    progressBar.setAttribute('hidden', '');
    progressBar.style.width = '0%';
  }

  if (pageType === 'home') {
    renderHomeView(mainEl, content, state.sessionViews);
  } else if (pageType === 'about') {
    renderAboutView(mainEl, content);
  } else if (pageType === 'blog-list') {
    renderBlogArchiveView(
      mainEl,
      content,
      {
        q: params.get('q') || '',
        category: params.get('category') || '',
        tag: params.get('tag') || '',
        sort: params.get('sort') || 'newest',
        page: params.get('page') || '1',
      },
      state.sessionViews
    );
  } else if (pageType === 'blog-detail') {
    const slug = params.get('slug') || content.articles[0]?.slug || '';
    const article = content.articles.find((a) => a.slug === slug);
    if (!article) {
      renderErrorView(mainEl, content, 404);
    } else {
      state.sessionViews[article.slug] = (state.sessionViews[article.slug] || 0) + 1;
      saveSessionViews(state.sessionViews);
      document.title = `${article.title} | ${content.ui.nav.blog}`;
      renderBlogDetailView(mainEl, content, article, state.sessionViews);
      if (progressBar) {
        progressBar.removeAttribute('hidden');
        updateReadingProgress();
      }
    }
  } else if (pageType === 'projects-list') {
    const pageNum = Number(params.get('page') || '1') || 1;
    renderProjectsListView(mainEl, content, pageNum);
  } else if (pageType === 'project-detail') {
    const slug = params.get('slug') || content.projects[0]?.slug || '';
    const project = content.projects.find((p) => p.slug === slug);
    if (!project) {
      renderErrorView(mainEl, content, 404);
    } else {
      document.title = `${project.title} | ${content.ui.nav.projects}`;
      renderProjectDetailView(mainEl, content, project);
    }
  } else if (pageType === 'resume') {
    renderResumeView(mainEl, content);
  } else if (pageType === 'contact') {
    renderContactView(mainEl, content);
  } else if (pageType === 'error-410') {
    renderErrorView(mainEl, content, 410);
  } else if (pageType === 'error-500') {
    renderErrorView(mainEl, content, 500);
  } else {
    renderErrorView(mainEl, content, 404);
  }
}

function renderChrome(content) {
  const { lang, ui } = content;
  const base = `/${lang}/`;
  const pageType = state.pageType;

  const skipLink = document.getElementById('skip-to-content');
  if (skipLink) skipLink.textContent = ui.skipToContent;

  const brandLogoLink = document.getElementById('brand-logo-link');
  const drawerBrandLink = document.getElementById('drawer-brand-link');
  [brandLogoLink, drawerBrandLink].forEach((el) => {
    if (el) {
      el.setAttribute('href', base);
      el.setAttribute('aria-label', ui.brandLabel);
    }
  });

  // 6 dedicated page links (Home, Blog, Projects, Resume, About Me, Contact)
  const navItems = [
    { label: ui.nav.home, href: base, active: pageType === 'home' },
    {
      label: ui.nav.blog,
      href: `${base}blog/`,
      active: pageType === 'blog-list' || pageType === 'blog-detail',
    },
    {
      label: ui.nav.projects,
      href: `${base}projects/`,
      active: pageType === 'projects-list' || pageType === 'project-detail',
    },
    { label: ui.nav.resume, href: `${base}resume/`, active: pageType === 'resume' },
    { label: ui.nav.about, href: `${base}about/`, active: pageType === 'about' },
    { label: ui.nav.contact, href: `${base}contact/`, active: pageType === 'contact' },
  ];

  const desktopNav = document.getElementById('desktop-nav');
  if (desktopNav) {
    desktopNav.innerHTML = navItems
      .map(
        (item) =>
          `<a href="${escapeHtml(item.href)}" class="nav-link${item.active ? ' is-active' : ''}">${escapeHtml(item.label)}</a>`
      )
      .join('');
  }

  const drawerNav = document.getElementById('drawer-nav');
  if (drawerNav) {
    drawerNav.innerHTML = navItems
      .map(
        (item) =>
          `<a href="${escapeHtml(item.href)}" class="drawer-nav-link${item.active ? ' is-active' : ''}">${escapeHtml(item.label)}</a>`
      )
      .join('');
  }

  const globeSlot = document.getElementById('globe-icon-slot');
  if (globeSlot) globeSlot.innerHTML = icons.globe;
  const activeLangLabel = document.getElementById('active-lang-label');
  if (activeLangLabel) activeLangLabel.textContent = lang.toUpperCase();

  document.querySelectorAll('.chevron-slot').forEach((el) => {
    el.innerHTML = icons.chevronDown;
  });

  const langMenu = document.getElementById('lang-menu');
  if (langMenu) {
    langMenu.innerHTML = `
      <button type="button" class="dropdown-item${lang === 'fa' ? ' is-selected' : ''}" data-switch-lang="fa" role="menuitem">
        <span>${escapeHtml(ui.langSwitch.fa)}</span>
        <span>FA</span>
      </button>
      <button type="button" class="dropdown-item${lang === 'en' ? ' is-selected' : ''}" data-switch-lang="en" role="menuitem">
        <span>${escapeHtml(ui.langSwitch.en)}</span>
        <span>EN</span>
      </button>
    `;
  }

  const mobileMenuIconSlot = document.getElementById('mobile-menu-icon-slot');
  if (mobileMenuIconSlot) mobileMenuIconSlot.innerHTML = icons.menu;
  const mobileMenuBtn = document.getElementById('mobile-menu-btn');
  if (mobileMenuBtn) mobileMenuBtn.setAttribute('aria-label', ui.mobileMenuOpen);

  const drawerCloseIconSlot = document.getElementById('drawer-close-icon-slot');
  if (drawerCloseIconSlot) drawerCloseIconSlot.innerHTML = icons.x;
  const drawerCloseBtn = document.getElementById('drawer-close-btn');
  if (drawerCloseBtn) drawerCloseBtn.setAttribute('aria-label', ui.mobileMenuClose);

  const drawerControls = document.getElementById('drawer-controls');
  if (drawerControls) {
    drawerControls.innerHTML = `
      <div class="drawer-control-row">
        <span class="drawer-control-label">${escapeHtml(ui.langSwitch.label)}</span>
        <div class="segmented-group">
          <button type="button" class="segmented-btn${lang === 'fa' ? ' is-active' : ''}" data-switch-lang="fa">FA</button>
          <button type="button" class="segmented-btn${lang === 'en' ? ' is-active' : ''}" data-switch-lang="en">EN</button>
        </div>
      </div>
      <div class="drawer-control-row">
        <span class="drawer-control-label">${escapeHtml(ui.theme.label)}</span>
        <div class="segmented-group">
          <button type="button" class="segmented-btn${state.themePref === 'light' ? ' is-active' : ''}" data-set-theme="light">${escapeHtml(ui.theme.light)}</button>
          <button type="button" class="segmented-btn${state.themePref === 'dark' ? ' is-active' : ''}" data-set-theme="dark">${escapeHtml(ui.theme.dark)}</button>
          <button type="button" class="segmented-btn${state.themePref === 'system' ? ' is-active' : ''}" data-set-theme="system">${escapeHtml(ui.theme.system)}</button>
        </div>
      </div>
    `;
  }

  updateThemeControls();

  const footerSocials = [
    CONTACT_SETTINGS.github && {
      label: 'GitHub',
      href: CONTACT_SETTINGS.github,
      icon: icons.github,
      external: true,
    },
    CONTACT_SETTINGS.linkedin && {
      label: 'LinkedIn',
      href: CONTACT_SETTINGS.linkedin,
      icon: icons.linkedin,
      external: true,
    },
    CONTACT_SETTINGS.email && {
      label: 'Email',
      href: `mailto:${CONTACT_SETTINGS.email}`,
      icon: icons.mail,
      external: false,
    },
    CONTACT_SETTINGS.telegram && {
      label: 'Telegram',
      href: CONTACT_SETTINGS.telegram,
      icon: icons.send,
      external: true,
    },
  ].filter(Boolean);

  const footerInner = document.getElementById('footer-inner');
  if (footerInner) {
    footerInner.innerHTML = `
      <p class="footer-copy">${escapeHtml(ui.copyright)}</p>
      ${
        footerSocials.length > 0
          ? `<div class="footer-socials">
              ${footerSocials
                .map(
                  (s) =>
                    `<a href="${escapeHtml(s.href)}" class="social-icon-link" aria-label="${escapeHtml(s.label)}" ${s.external ? 'target="_blank" rel="noopener noreferrer"' : ''}>${s.icon}</a>`
                )
                .join('')}
            </div>`
          : ''
      }
    `;
  }

  const backTopBtn = document.getElementById('back-to-top');
  const backTopIcon = document.getElementById('back-to-top-icon');
  if (backTopIcon) backTopIcon.innerHTML = icons.arrowUp;
  if (backTopBtn) backTopBtn.setAttribute('aria-label', ui.backToTop);
}

function updateThemeControls() {
  const content = SITE_CONTENT[state.lang];
  const { ui } = content;
  const pref = state.themePref;

  const themeIconSlot = document.getElementById('theme-icon-slot');
  if (themeIconSlot) {
    themeIconSlot.innerHTML =
      pref === 'light' ? icons.sun : pref === 'dark' ? icons.moon : icons.monitor;
  }

  const activeThemeLabel = document.getElementById('active-theme-label');
  if (activeThemeLabel) {
    activeThemeLabel.textContent = ui.theme[pref] || ui.theme.system;
  }

  const themeMenu = document.getElementById('theme-menu');
  if (themeMenu) {
    themeMenu.innerHTML = [
      { id: 'light', icon: icons.sun, label: ui.theme.light },
      { id: 'dark', icon: icons.moon, label: ui.theme.dark },
      { id: 'system', icon: icons.monitor, label: ui.theme.system },
    ]
      .map(
        (opt) => `
        <button type="button" class="dropdown-item${pref === opt.id ? ' is-selected' : ''}" data-set-theme="${opt.id}" role="menuitem">
          <span class="dropdown-item-leading">${opt.icon}<span>${escapeHtml(opt.label)}</span></span>
        </button>
      `
      )
      .join('');
  }

  document.querySelectorAll('#drawer-controls [data-set-theme]').forEach((btn) => {
    btn.classList.toggle('is-active', btn.getAttribute('data-set-theme') === pref);
  });
}

function closeAllDropdowns() {
  document.querySelectorAll('.dropdown-menu').forEach((menu) => menu.setAttribute('hidden', ''));
  document
    .querySelectorAll('.dropdown [aria-expanded]')
    .forEach((btn) => btn.setAttribute('aria-expanded', 'false'));
}

function openMobileDrawer() {
  const drawer = document.getElementById('mobile-drawer');
  const backdrop = document.getElementById('drawer-backdrop');
  const menuBtn = document.getElementById('mobile-menu-btn');
  if (!drawer || !backdrop) return;

  state.drawerOpen = true;
  state.lastFocusedBeforeDrawer = document.activeElement;
  backdrop.removeAttribute('hidden');
  drawer.removeAttribute('hidden');
  if (menuBtn) menuBtn.setAttribute('aria-expanded', 'true');

  window.requestAnimationFrame(() => {
    backdrop.classList.add('is-open');
    drawer.classList.add('is-open');
    const closeBtn = document.getElementById('drawer-close-btn');
    if (closeBtn) closeBtn.focus();
  });
}

function closeMobileDrawer(restoreFocus = true) {
  if (!state.drawerOpen) return;
  const drawer = document.getElementById('mobile-drawer');
  const backdrop = document.getElementById('drawer-backdrop');
  const menuBtn = document.getElementById('mobile-menu-btn');
  state.drawerOpen = false;

  if (drawer) drawer.classList.remove('is-open');
  if (backdrop) backdrop.classList.remove('is-open');
  if (menuBtn) menuBtn.setAttribute('aria-expanded', 'false');

  window.setTimeout(() => {
    if (!state.drawerOpen) {
      if (drawer) drawer.setAttribute('hidden', '');
      if (backdrop) backdrop.setAttribute('hidden', '');
    }
  }, 260);

  if (restoreFocus && state.lastFocusedBeforeDrawer && state.lastFocusedBeforeDrawer.focus) {
    state.lastFocusedBeforeDrawer.focus();
  }
}

function updateReadingProgress() {
  const bar = document.getElementById('reading-progress-bar');
  const articleEl = document.getElementById('article-body');
  if (!bar || !articleEl || bar.hasAttribute('hidden')) return;

  const rect = articleEl.getBoundingClientRect();
  const totalHeight = articleEl.offsetHeight - window.innerHeight * 0.65;
  if (totalHeight <= 0) {
    bar.style.width = '100%';
    bar.setAttribute('aria-valuenow', '100');
    return;
  }

  const scrolled = Math.max(0, 80 - rect.top);
  const pct = Math.min(100, Math.max(0, Math.round((scrolled / totalHeight) * 100)));
  bar.style.width = `${pct}%`;
  bar.setAttribute('aria-valuenow', String(pct));
}

function handleScroll() {
  const header = document.getElementById('site-header');
  const backTopBtn = document.getElementById('back-to-top');
  const y = window.scrollY || window.pageYOffset || 0;

  if (header) {
    const compact = y > 20;
    header.classList.toggle('is-scrolled', compact);
    document.body.classList.toggle('header-compact', compact);
  }

  if (backTopBtn) {
    if (y > 500) {
      backTopBtn.removeAttribute('hidden');
      window.requestAnimationFrame(() => backTopBtn.classList.add('is-visible'));
    } else {
      backTopBtn.classList.remove('is-visible');
      backTopBtn.setAttribute('hidden', '');
    }
  }

  updateReadingProgress();
}

function bindGlobalEvents() {
  document.addEventListener('click', (e) => {
    const target = e.target;
    if (!(target instanceof Element)) return;

    const langSwitchBtn = target.closest('[data-switch-lang]');
    if (langSwitchBtn) {
      const targetLang = langSwitchBtn.getAttribute('data-switch-lang');
      if (targetLang && targetLang !== state.lang) {
        window.location.href = getSwitchLanguageUrl(targetLang);
      } else {
        closeAllDropdowns();
      }
      return;
    }

    const themeSetBtn = target.closest('[data-set-theme]');
    if (themeSetBtn) {
      const nextTheme = themeSetBtn.getAttribute('data-set-theme');
      if (nextTheme) applyTheme(nextTheme);
      closeAllDropdowns();
      return;
    }

    const dropdownTrigger = target.closest('.dropdown [aria-expanded]');
    if (dropdownTrigger) {
      const dropdown = dropdownTrigger.closest('.dropdown');
      const menu = dropdown ? dropdown.querySelector('.dropdown-menu') : null;
      if (menu) {
        const wasHidden = menu.hasAttribute('hidden');
        closeAllDropdowns();
        if (wasHidden) {
          menu.removeAttribute('hidden');
          dropdownTrigger.setAttribute('aria-expanded', 'true');
        }
      }
      return;
    }

    if (!target.closest('.dropdown')) {
      closeAllDropdowns();
    }
  });

  const mobileMenuBtn = document.getElementById('mobile-menu-btn');
  const drawerCloseBtn = document.getElementById('drawer-close-btn');
  const drawerBackdrop = document.getElementById('drawer-backdrop');
  const mobileDrawer = document.getElementById('mobile-drawer');

  if (mobileMenuBtn) mobileMenuBtn.addEventListener('click', openMobileDrawer);
  if (drawerCloseBtn) drawerCloseBtn.addEventListener('click', () => closeMobileDrawer(true));
  if (drawerBackdrop) drawerBackdrop.addEventListener('click', () => closeMobileDrawer(true));

  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') {
      closeAllDropdowns();
      if (state.drawerOpen) closeMobileDrawer(true);
    }

    if (e.key === 'Tab' && state.drawerOpen && mobileDrawer) {
      const focusables = mobileDrawer.querySelectorAll(
        'a[href], button:not([disabled]), [tabindex]:not([tabindex="-1"])'
      );
      if (focusables.length === 0) return;
      const first = focusables[0];
      const last = focusables[focusables.length - 1];
      if (e.shiftKey && document.activeElement === first) {
        e.preventDefault();
        last.focus();
      } else if (!e.shiftKey && document.activeElement === last) {
        e.preventDefault();
        first.focus();
      }
    }
  });

  const backTopBtn = document.getElementById('back-to-top');
  if (backTopBtn) {
    backTopBtn.addEventListener('click', () => {
      const prefersReduced =
        window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
      window.scrollTo({ top: 0, behavior: prefersReduced ? 'auto' : 'smooth' });
    });
  }

  if (window.matchMedia) {
    window
      .matchMedia('(prefers-color-scheme: dark)')
      .addEventListener('change', () => {
        if (state.themePref === 'system') applyTheme('system');
      });
  }

  window.addEventListener('scroll', handleScroll, { passive: true });
  window.addEventListener('resize', updateReadingProgress, { passive: true });
}

function init() {
  state.themePref = getThemePref();
  applyTheme(state.themePref);
  bindGlobalEvents();
  renderPage();
  handleScroll();
}

init();
