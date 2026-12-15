import highlight from 'highlight.js/lib/core';
import bash from 'highlight.js/lib/languages/bash';
import csharp from 'highlight.js/lib/languages/csharp';
import css from 'highlight.js/lib/languages/css';
import javascript from 'highlight.js/lib/languages/javascript';
import json from 'highlight.js/lib/languages/json';
import powershell from 'highlight.js/lib/languages/powershell';
import python from 'highlight.js/lib/languages/python';
import sql from 'highlight.js/lib/languages/sql';
import typescript from 'highlight.js/lib/languages/typescript';
import xml from 'highlight.js/lib/languages/xml';
import yaml from 'highlight.js/lib/languages/yaml';
import 'highlight.js/styles/github-dark.css';

for (const [name, grammar] of Object.entries({
    bash, csharp, css, javascript, json, powershell, python, sql, typescript, xml, yaml
})) {
    highlight.registerLanguage(name, grammar);
}

const fa = document.documentElement.lang === 'fa';
const readingBody = document.querySelector('[data-reading-article]');
const progress = document.querySelector('[data-reading-progress]');
const header = document.querySelector('#site-header');
const collapsedLines = 20;

if (readingBody && progress && header) {
    progress.hidden = false;
    let frame;
    const update = () => {
        frame = undefined;
        const bounds = readingBody.closest('article').getBoundingClientRect();
        const readableHeight = bounds.height - innerHeight * 0.65;
        const ratio = readableHeight <= 0 ? 1 : Math.max(0, Math.min(1, (header.offsetHeight - bounds.top) / readableHeight));
        const percent = Math.round(ratio * 100);
        progress.style.width = `${percent}%`;
        progress.setAttribute('aria-valuenow', String(percent));
    };
    const schedule = () => {
        frame ??= requestAnimationFrame(update);
    };
    const articleSize = new ResizeObserver(schedule);
    articleSize.observe(readingBody.closest('article'));
    articleSize.observe(header);
    addEventListener('scroll', schedule, { passive: true });
    addEventListener('resize', schedule);
    addEventListener('pageshow', schedule);
    schedule();
}

function bindCopy(button, status, value) {
    button.addEventListener('click', async () => {
        status.textContent = '';
        try {
            await navigator.clipboard.writeText(value);
            status.textContent = fa ? 'کپی شد' : 'Copied';
        } catch {
            status.textContent = fa ? 'کپی انجام نشد' : 'Could not copy';
        }
    });
}

function hideCodeTail(code, offset) {
    // Split the highlighted DOM at the newline to preserve spans crossing line 20.
    const nodes = document.createTreeWalker(code, NodeFilter.SHOW_TEXT);
    for (let node = nodes.nextNode(); node; node = nodes.nextNode()) {
        if (offset >= node.length) {
            offset -= node.length;
            continue;
        }
        const range = document.createRange();
        range.setStart(node, offset);
        range.setEnd(code, code.childNodes.length);
        const tail = document.createElement('span');
        tail.hidden = true;
        tail.append(range.extractContents());
        code.append(tail);
        return tail;
    }
}

for (const [index, code] of document.querySelectorAll('.article-prose pre > code').entries()) {
    const block = code.parentElement;
    const source = code.textContent;
    const lines = source.replace(/\n$/, '').split('\n');
    const languageClass = [...code.classList].find(name => name.startsWith('language-'));
    const language = languageClass?.slice('language-'.length).toLowerCase();
    if (language && highlight.getLanguage(language)) {
        code.innerHTML = highlight.highlight(source, { language, ignoreIllegals: true }).value;
        code.classList.add('hljs');
    }

    const card = document.createElement('div');
    card.className = 'code-block-card';
    block.replaceWith(card);
    card.append(block);
    block.classList.add('code-scroll-area');
    block.id = `blog-code-${index + 1}`;
    block.tabIndex = 0;
    block.setAttribute('role', 'region');
    block.setAttribute('aria-label', fa ? 'بلوک کد' : 'Code block');
    const numbers = document.createElement('span');
    numbers.className = 'code-line-num';
    numbers.setAttribute('aria-hidden', 'true');
    const labels = lines.map((_, line) => String(line + 1));
    numbers.textContent = labels.slice(0, collapsedLines).join('\n');
    code.classList.add('code-line-text');
    const codeLines = document.createElement('span');
    codeLines.className = 'code-lines';
    codeLines.append(numbers, code);
    block.append(codeLines);

    const toolbar = document.createElement('div');
    toolbar.className = 'code-block-toolbar';
    const languageLabel = document.createElement('span');
    languageLabel.textContent = language ?? (fa ? 'کد' : 'Code');
    toolbar.append(languageLabel);
    const copy = document.createElement('button');
    copy.type = 'button';
    copy.className = 'code-copy-btn';
    copy.textContent = fa ? 'کپی کد' : 'Copy code';
    const status = document.createElement('span');
    status.setAttribute('role', 'status');
    bindCopy(copy, status, source);
    toolbar.append(copy);

    if (lines.length > collapsedLines) {
        const tail = hideCodeTail(code, lines.slice(0, collapsedLines).join('\n').length);
        const numberTail = document.createElement('span');
        numberTail.textContent = '\n' + labels.slice(collapsedLines).join('\n');
        numberTail.hidden = true;
        numbers.append(numberTail);

        const toggle = document.createElement('button');
        toggle.type = 'button';
        toggle.className = 'code-expand-btn';
        toggle.setAttribute('aria-controls', block.id);
        const setExpanded = expanded => {
            tail.hidden = numberTail.hidden = !expanded;
            toggle.setAttribute('aria-expanded', String(expanded));
            toggle.textContent = expanded
                ? (fa ? 'جمع کردن کد' : 'Collapse code')
                : (fa ? 'نمایش همهٔ کد' : 'Expand code');
        };
        toggle.addEventListener('click', () => setExpanded(tail.hidden));
        setExpanded(false);
        const footer = document.createElement('div');
        footer.className = 'code-block-footer';
        footer.append(toggle);
        card.append(footer);
    }

    toolbar.insertBefore(status, copy);
    block.before(toolbar);
}

const share = document.querySelector('[data-copy-url]');
if (share) {
    share.hidden = false;
    bindCopy(share, document.querySelector('[data-copy-url-status]'), share.dataset.copyUrl);
}
