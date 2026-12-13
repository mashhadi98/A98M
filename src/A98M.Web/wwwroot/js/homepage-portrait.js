const form = document.querySelector('[data-homepage-portrait]');
const file = form.querySelector('[data-portrait-file]');
const upload = form.querySelector('[data-portrait-upload]');
const remove = form.querySelector('[data-portrait-remove]');
const save = form.querySelector('[data-portrait-save]');
const fields = form.querySelector('[data-portrait-fields]');
const preview = form.querySelector('[data-portrait-preview]');
const status = form.querySelector('[data-portrait-status]');
const portraitId = form.elements.PortraitId;
const alt = form.elements.Alt;
const caption = form.elements.Caption;

alt.addEventListener('input', () => {
    preview.alt = alt.value;
});

remove.addEventListener('click', () => {
    portraitId.value = '';
    alt.value = '';
    alt.required = false;
    caption.value = '';
    preview.removeAttribute('src');
    preview.hidden = true;
    fields.hidden = true;
    status.textContent = 'Save to remove the image from the homepage.';
});

upload.addEventListener('click', async () => {
    if (!file.files.length) {
        status.textContent = 'Choose an image to upload.';
        file.focus();
        return;
    }

    const request = new FormData();
    request.set('file', file.files[0]);
    request.set('editToken', form.elements.EditToken.value);
    request.set('__RequestVerificationToken', form.elements.__RequestVerificationToken.value);
    upload.disabled = true;
    remove.disabled = true;
    save.disabled = true;
    status.textContent = 'Uploading image…';
    try {
        const response = await fetch(form.dataset.uploadUrl, { method: 'POST', body: request });
        const result = await response.json().catch(() => null);
        if (!response.ok || !result?.id || !result?.url) {
            status.textContent = result?.message ?? 'The image could not be uploaded.';
            return;
        }

        portraitId.value = result.id;
        preview.src = result.url;
        preview.alt = '';
        preview.hidden = false;
        fields.hidden = false;
        alt.value = '';
        alt.required = true;
        caption.value = '';
        file.value = '';
        status.textContent = 'Enter alt text, then save to update the homepage.';
        alt.focus();
    } catch {
        status.textContent = 'The image could not be uploaded.';
    } finally {
        upload.disabled = false;
        remove.disabled = false;
        save.disabled = false;
    }
});
