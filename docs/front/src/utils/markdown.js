import { escapeHtml, icons } from './icons.js';

/**
 * Lightweight, safe syntax highlighter for fenced code blocks.
 * Escapes HTML first, then wraps tokens cleanly.
 */
function highlightCodeLine(rawLine) {
  let line = escapeHtml(rawLine);

  // Comments (// ... or # ...)
  const commentMatch = line.match(/(\/\/.*$|#.*$)/);
  let commentHtml = '';
  if (commentMatch) {
    const idx = commentMatch.index;
    commentHtml = `<span class="tok-com">${line.slice(idx)}</span>`;
    line = line.slice(0, idx);
  }

  // Strings
  line = line.replace(
    /(&quot;.*?&quot;|&#39;.*?&#39;|`.*?`)/g,
    '<span class="tok-str">$1</span>'
  );

  // Keywords
  line = line.replace(
    /\b(public|private|protected|class|interface|record|struct|async|await|return|const|let|var|function|export|import|from|if|else|for|while|switch|case|using|namespace|new|try|catch|throw|true|false|null|SELECT|FROM|WHERE|CREATE|INDEX|ORDER|BY)\b/g,
    '<span class="tok-kw">$1</span>'
  );

  // Numbers
  line = line.replace(/\b(\d+)\b/g, '<span class="tok-num">$1</span>');

  return (line + commentHtml) || ' ';
}

function renderInlineMarkdown(rawText) {
  let text = escapeHtml(rawText);

  // Inline code
  text = text.replace(/`([^`]+)`/g, '<code class="mono" style="background:var(--bg-subtle);padding:2px 6px;border-radius:4px;font-size:0.88em">$1</code>');

  // Bold
  text = text.replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>');

  // Links: external vs internal
  text = text.replace(/\[([^\]]+)\]\(([^)]+)\)/g, (_m, label, href) => {
    const cleanHref = href.trim();
    if (/^javascript:/i.test(cleanHref)) {
      return label;
    }
    const isExternal = /^https?:\/\//i.test(cleanHref);
    if (isExternal) {
      return `<a href="${cleanHref}" class="external-link" target="_blank" rel="noopener noreferrer">${label}${icons.externalLink}</a>`;
    }
    return `<a href="${cleanHref}" data-route-link>${label}</a>`;
  });

  return text;
}

/**
 * Renders rich Markdown safely into HTML and extracts H2/H3 headings for TOC.
 */
export function renderMarkdown(markdown, uiCopy) {
  const lines = String(markdown || '').replace(/\r\n/g, '\n').split('\n');
  const htmlParts = [];
  const headings = [];
  let i = 0;
  let headingCounter = 0;
  let codeBlockCounter = 0;

  while (i < lines.length) {
    const line = lines[i];

    // Fenced Code Block
    const fenceMatch = line.match(/^```([a-zA-Z0-9_+-]*)\s*$/);
    if (fenceMatch) {
      const lang = fenceMatch[1] || 'code';
      const codeLines = [];
      i += 1;
      while (i < lines.length && !/^```\s*$/.test(lines[i])) {
        codeLines.push(lines[i]);
        i += 1;
      }
      i += 1;

      const totalLines = codeLines.length;
      const isLong = totalLines > 20;
      const blockId = `code-block-${++codeBlockCounter}`;
      const rawCode = codeLines.join('\n');

      const linesHtml = codeLines
        .map((codeLine, idx) => {
          const lineNum = idx + 1;
          const collapsedClass = isLong && lineNum > 20 ? ' is-collapsed-line' : '';
          return `<div class="code-line${collapsedClass}"><span class="code-line-num" aria-hidden="true">${lineNum}</span><span class="code-line-text">${highlightCodeLine(codeLine)}</span></div>`;
        })
        .join('');

      const expandFooter = isLong
        ? `<div class="code-block-footer"><button type="button" class="code-expand-btn" data-expand-target="${blockId}" data-total-lines="${totalLines}" aria-expanded="false">${escapeHtml(uiCopy.expandCode)} (${totalLines})</button></div>`
        : '';

      htmlParts.push(`
        <div class="code-block-card" id="${blockId}">
          <div class="code-block-toolbar">
            <span>${escapeHtml(lang)}</span>
            <button type="button" class="code-copy-btn" data-copy-code="${escapeHtml(rawCode)}">
              ${icons.copy}
              <span>${escapeHtml(uiCopy.copyCode)}</span>
            </button>
          </div>
          <div class="code-scroll-area" tabindex="0">
            <div class="code-lines">${linesHtml}</div>
          </div>
          ${expandFooter}
        </div>
      `);
      continue;
    }

    // Headings (## and ###)
    const hMatch = line.match(/^(#{2,3})\s+(.+)$/);
    if (hMatch) {
      const level = hMatch[1].length;
      const title = hMatch[2].trim();
      const id = `sec-${++headingCounter}`;
      headings.push({ id, title, level });
      htmlParts.push(`<h${level} id="${id}">${renderInlineMarkdown(title)}</h${level}>`);
      i += 1;
      continue;
    }

    // Image with optional caption: ![alt](src "caption")
    const imgMatch = line.match(/^!\[([^\]]*)\]\(([^)\s]+)(?:\s+"([^"]*)")?\)\s*$/);
    if (imgMatch) {
      const alt = escapeHtml(imgMatch[1] || '');
      const src = escapeHtml(imgMatch[2] || '');
      const caption = imgMatch[3] ? `<figcaption>${escapeHtml(imgMatch[3])}</figcaption>` : '';
      htmlParts.push(
        `<figure><img src="${src}" alt="${alt}" loading="lazy" referrerpolicy="no-referrer" />${caption}</figure>`
      );
      i += 1;
      continue;
    }

    // Table block
    if (line.trim().startsWith('|') && i + 1 < lines.length && /^\|[\s:|-]+\|/.test(lines[i + 1].trim())) {
      const headerCells = line
        .trim()
        .slice(1, -1)
        .split('|')
        .map((c) => c.trim());
      i += 2; // Skip separator row
      const bodyRows = [];
      while (i < lines.length && lines[i].trim().startsWith('|')) {
        const rowCells = lines[i]
          .trim()
          .slice(1, -1)
          .split('|')
          .map((c) => c.trim());
        bodyRows.push(rowCells);
        i += 1;
      }

      const thead = `<thead><tr>${headerCells.map((h) => `<th>${renderInlineMarkdown(h)}</th>`).join('')}</tr></thead>`;
      const tbody = `<tbody>${bodyRows
        .map((row) => `<tr>${row.map((cell) => `<td>${renderInlineMarkdown(cell)}</td>`).join('')}</tr>`)
        .join('')}</tbody>`;
      htmlParts.push(`<div class="table-scroll-wrapper" tabindex="0"><table>${thead}${tbody}</table></div>`);
      continue;
    }

    // Blockquote
    if (line.startsWith('> ')) {
      const quoteLines = [];
      while (i < lines.length && lines[i].startsWith('> ')) {
        quoteLines.push(lines[i].slice(2));
        i += 1;
      }
      htmlParts.push(`<blockquote>${renderInlineMarkdown(quoteLines.join(' '))}</blockquote>`);
      continue;
    }

    // Unordered list
    if (/^[-*]\s+/.test(line)) {
      const items = [];
      while (i < lines.length && /^[-*]\s+/.test(lines[i])) {
        items.push(`<li>${renderInlineMarkdown(lines[i].replace(/^[-*]\s+/, ''))}</li>`);
        i += 1;
      }
      htmlParts.push(`<ul>${items.join('')}</ul>`);
      continue;
    }

    // Blank line
    if (!line.trim()) {
      i += 1;
      continue;
    }

    // Paragraph
    const paraLines = [];
    while (
      i < lines.length &&
      lines[i].trim() &&
      !lines[i].startsWith('#') &&
      !lines[i].startsWith('```') &&
      !lines[i].startsWith('> ') &&
      !/^[-*]\s+/.test(lines[i]) &&
      !(lines[i].trim().startsWith('|') && i + 1 < lines.length && /^\|[\s:|-]+\|/.test(lines[i + 1].trim()))
    ) {
      paraLines.push(lines[i].trim());
      i += 1;
    }
    htmlParts.push(`<p>${renderInlineMarkdown(paraLines.join(' '))}</p>`);
  }

  return {
    html: htmlParts.join('\n'),
    headings,
  };
}
