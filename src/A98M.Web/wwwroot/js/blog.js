const fa = document.documentElement.lang === 'fa';
const content = document.querySelector('[data-reading-article]');
const progress = document.querySelector('[data-reading-progress]');

if (content && progress) {
    const update = () => {
        const bounds = content.getBoundingClientRect();
        const length = Math.max(1, bounds.height - innerHeight);
        const ratio = Math.max(0, Math.min(1, -bounds.top / length));
        progress.style.width = (ratio * 100) + '%';
    };
    addEventListener('scroll', update, { passive: true });
    addEventListener('resize', update);
    update();
}

for (const block of document.querySelectorAll('.blog-prose pre')) {
    const toolbar = document.createElement('div');
    toolbar.className = 'blog-meta';
    const copy = document.createElement('button');
    copy.type = 'button';
    copy.textContent = fa ? 'کپی کد' : 'Copy code';
    copy.addEventListener('click', async () => {
        await navigator.clipboard.writeText(block.textContent);
        copy.textContent = fa ? 'کپی شد' : 'Copied';
    });
    toolbar.append(copy);
    if (block.textContent.trimEnd().split('\n').length > 20) {
        const toggle = document.createElement('button');
        toggle.type = 'button';
        toggle.textContent = fa ? 'نمایش همهٔ کد' : 'Expand code';
        toggle.setAttribute('aria-expanded', 'false');
        block.classList.add('is-collapsed');
        toggle.addEventListener('click', () => {
            const collapsed = block.classList.toggle('is-collapsed');
            toggle.setAttribute('aria-expanded', String(!collapsed));
            toggle.textContent = collapsed ? (fa ? 'نمایش همهٔ کد' : 'Expand code') : (fa ? 'جمع کردن کد' : 'Collapse code');
        });
        toolbar.append(toggle);
    }
    block.before(toolbar);
}

for (const button of document.querySelectorAll('[data-copy-url]')) {
    button.addEventListener('click', async () => {
        await navigator.clipboard.writeText(button.dataset.copyUrl);
        button.textContent = button.dataset.copied;
    });
}
