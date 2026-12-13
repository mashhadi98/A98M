import { Crepe } from '@milkdown/crepe';
import '@milkdown/crepe/theme/common/style.css';
import '@milkdown/crepe/theme/frame.css';

for (const form of document.querySelectorAll('[data-blog-edit], [data-project-edit], [data-experience-edit]')) {
    connectForm(form);
}

function connectForm(form) {
    const assets = form.querySelector('[data-image-list]');
    const uploadInput = form.querySelector('[data-image-upload]');
    const feedback = form.querySelector('[data-editor-feedback]');
    const source = form.querySelector('[data-markdown]');
    const visual = form.querySelector('[data-visual-editor]');
    const toggle = form.querySelector('[data-editor-toggle]');
    const preview = form.querySelector('[data-preview]');
    const refresh = form.querySelector('[data-preview-refresh]');
    const token = form.querySelector('[name="__RequestVerificationToken"]');
    const editToken = form.querySelector('[name="EditToken"]');
    const culture = form.querySelector('[name="Culture"]');
    const project = form.hasAttribute('data-project-edit');
    const experience = form.hasAttribute('data-experience-edit');
    const uploadPath = project ? '/Admin/Projects/Media/Upload' : '/Admin/Blog/Media/Upload';
    const previewPath = experience ? '/Admin/Experiences/Preview' :
        project ? '/Admin/Projects/Preview' : '/Admin/Blog/Articles/Preview';
    let editor = null;
    let pending = 0;
    let previewActive = false;
    let previewTimer;
    let previewRequest;

    function sync() {
        if (editor) source.value = editor.getMarkdown();
    }

    async function upload(file) {
        const payload = new FormData();
        payload.set('__RequestVerificationToken', token.value);
        payload.set('editToken', editToken.value);
        payload.set('file', file);
        pending++;
        feedback.textContent = 'Uploading image…';
        try {
            const response = await fetch(uploadPath, { method: 'POST', body: payload });
            if (response.redirected) {
                window.location.assign(response.url);
                throw new Error('Sign in before uploading.');
            }
            const result = await response.json();
            if (!response.ok) throw new Error(result.message || 'Image upload failed.');
            addImage(result);
            feedback.textContent = 'Image uploaded. Add its alternative text before saving.';
            return result.url;
        } catch (error) {
            feedback.textContent = error.message || 'Image upload failed.';
            throw error;
        } finally {
            pending--;
        }
    }

    function addImage(item) {
        const row = document.createElement('div');
        row.className = 'border rounded p-2 mb-2';
        row.dataset.imageId = item.id;
        const img = document.createElement('img');
        img.src = item.url;
        img.alt = '';
        img.width = 100;
        row.append(img);
        for (const [field, label, max] of [
            ['Alt', 'Alternative text', 250], ['Caption', 'Caption', 500]
        ]) {
            const group = document.createElement('label');
            group.className = 'd-block';
            group.textContent = label;
            const input = document.createElement('input');
            input.className = 'form-control';
            input.name = 'Images[' + item.id + '].' + field;
            input.maxLength = max;
            group.append(input);
            row.append(group);
        }
        assets.prepend(row);
        for (const select of form.querySelectorAll('[data-image-picker]')) {
            select.add(new Option('Image ' + item.id.slice(0, 8), item.id));
        }
        updateSeo();
    }

    async function openEditor() {
        const initial = source.value.replace(/(!\[[^\]\n]*\]\(<?)\/media\/blog\/([a-f0-9-]{36})/gi,
            '$1/Admin/Blog/Media/$2');
        const instance = new Crepe({
            root: visual,
            defaultValue: initial,
            features: { [Crepe.Feature.Latex]: false, [Crepe.Feature.ImageBlock]: !project && !experience },
            featureConfigs: { [Crepe.Feature.ImageBlock]: { onUpload: upload } }
        });
        instance.on(listener => listener.markdownUpdated((_, value) => {
            source.value = value;
            queuePreview();
        }));
        visual.hidden = false;
        try {
            await instance.create();
        } catch {
            visual.hidden = true;
            feedback.textContent = 'Visual editor could not start. Markdown editing is available below.';
            return;
        }
        editor = instance;
        source.hidden = true;
        toggle.textContent = 'Edit Markdown';
    }

    uploadInput?.addEventListener('change', async () => {
        for (const file of uploadInput.files) {
            try { await upload(file); }
            catch { break; }
        }
        uploadInput.value = '';
    });

    culture?.addEventListener('change', setCulture);
    setCulture();

    function setCulture() {
        if (visual) visual.dir = culture?.value === 'fa' ? 'rtl' : 'ltr';
        if (source) source.dir = culture?.value === 'fa' ? 'rtl' : 'ltr';
        if (preview) preview.dir = culture?.value === 'fa' ? 'rtl' : 'ltr';
        for (const select of form.querySelectorAll('[data-article-language]')) {
            const opposite = select.dataset.articleLanguage === 'opposite';
            for (const option of select.options) {
                if (!option.dataset.culture) continue;
                option.hidden = opposite === (option.dataset.culture === culture?.value);
                if (option.hidden) option.selected = false;
            }
        }
    }

    if (source && visual) {
        if (project || experience) {
            const stopInlineFiles = event => {
                const files = event.clipboardData?.files ?? event.dataTransfer?.files;
                if (!files?.length) return;
                event.preventDefault();
                event.stopImmediatePropagation();
                feedback.textContent = project ? 'Use the cover and social-image fields for project images.' :
                    'Work experience details support text and links.';
            };
            visual.addEventListener('paste', stopInlineFiles, true);
            visual.addEventListener('drop', stopInlineFiles, true);
        }
        openEditor();
        toggle.addEventListener('click', async () => {
            if (pending) return;
            if (editor) {
                sync();
                const current = editor;
                editor = null;
                await current.destroy();
                visual.hidden = true;
                source.hidden = false;
                toggle.textContent = 'Visual editor';
            } else {
                await openEditor();
            }
        });
    }

    form.addEventListener('submit', event => {
        if (pending) {
            event.preventDefault();
            feedback.textContent = 'Wait for pending uploads before saving.';
        } else {
            sync();
        }
    });

    function queuePreview() {
        if (!previewActive) return;
        clearTimeout(previewTimer);
        previewTimer = setTimeout(renderPreview, 600);
    }

    async function renderPreview() {
        sync();
        previewRequest?.abort();
        previewRequest = new AbortController();
        try {
            const response = await fetch(previewPath, {
                method: 'POST', body: new FormData(form), signal: previewRequest.signal
            });
            if (response.redirected) {
                window.location.assign(response.url);
                return;
            }
            if (!response.ok) throw new Error();
            preview.innerHTML = await response.text();
        } catch (error) {
            if (error.name !== 'AbortError') feedback.textContent = 'Preview could not be loaded.';
        }
    }

    refresh?.addEventListener('click', () => {
        previewActive = true;
        renderPreview();
    });

    const seoPreview = form.querySelector('[data-seo-preview]');
    const socialPreview = form.querySelector('[data-social-preview]');
    function updateSeo() {
        if (!seoPreview) return;
        const field = name => form.elements.namedItem(name)?.value.trim();
        const title = field('SeoTitle') || field('Title') || field('Name') || 'Blog';
        const description = field('SeoDescription') || field('Summary') || '';
        seoPreview.querySelector('strong').textContent = title;
        seoPreview.querySelector('p').textContent = description;
        if (socialPreview) {
            socialPreview.querySelector('strong').textContent = field('SocialTitle') || title;
            socialPreview.querySelector('p').textContent = field('SocialDescription') || description;
            const id = field('SocialImageId') || field('CoverId');
            const row = [...assets.children].find(item => item.dataset.imageId === id);
            const image = socialPreview.querySelector('img');
            image.hidden = !row;
            image.classList.toggle('d-block', !!row);
            if (row) {
                image.src = row.querySelector('img').src;
                image.alt = row.querySelector('input').value;
            } else {
                image.removeAttribute('src');
                image.alt = '';
            }
        }
    }
    form.addEventListener('input', updateSeo);
    form.addEventListener('input', queuePreview);
    updateSeo();

    const techInput = form.querySelector('[data-technology-input]');
    const techList = form.querySelector('[name="Technologies"]');
    function addTechnology() {
        const name = techInput.value.trim();
        if (!name) return;
        techList.value = [techList.value.trimEnd(), name].filter(Boolean).join('\n');
        techInput.value = '';
        techInput.focus();
    }

    form.querySelector('[data-add-technology]')?.addEventListener('click', addTechnology);
    techInput?.addEventListener('keydown', event => {
        if (event.key === 'Enter') {
            event.preventDefault();
            addTechnology();
        }
    });
}
