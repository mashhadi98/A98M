for (const form of document.querySelectorAll('[data-experience-edit]')) {
    const language = form.querySelector('[name="Culture"]');
    const calendar = form.querySelector('[data-experience-calendar]');
    const months = form.querySelectorAll('[data-experience-month]');
    const years = form.querySelectorAll('[data-experience-year]');
    let previous = language.value;

    language.addEventListener('change', () => {
        if (language.value === previous) return;
        previous = language.value;
        const locale = previous === 'fa' ? 'fa' : 'en';
        calendar.textContent = locale === 'fa' ? 'Persian (Solar Hijri) calendar' : 'Gregorian calendar';
        for (const select of months) {
            for (const option of select.options) {
                if (option.value) option.textContent = option.dataset[locale];
            }
            select.value = '';
        }
        for (const input of years) input.value = '';
    });
}
