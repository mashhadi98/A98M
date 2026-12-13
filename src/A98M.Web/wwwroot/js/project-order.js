for (const form of document.querySelectorAll('[data-project-order]')) {
    const list = form.querySelector('[data-order-list]');
    const picker = form.querySelector('[data-feature-picker]');
    const add = form.querySelector('[data-add-feature]');
    const template = form.querySelector('template');
    const status = form.querySelector('[data-order-status]');
    let dragged;

    function update(message = '') {
        const rows = [...list.children];
        rows.forEach((row, index) => {
            row.querySelector('[data-move="up"]').disabled = index === 0;
            row.querySelector('[data-move="down"]').disabled = index === rows.length - 1;
        });
        if (picker) {
            const selected = new Set(rows.map(row => row.querySelector('input').value));
            for (const option of picker.options)
                option.disabled = selected.has(option.value);
            if (picker.selectedOptions[0]?.disabled)
                picker.value = '';
            add.disabled = !picker.value || rows.length >= 3;
        }
        status.textContent = message;
    }

    list.addEventListener('click', event => {
        const button = event.target.closest('button');
        const row = button?.closest('li');
        if (!row) return;
        const title = row.querySelector('[data-order-title]').textContent;
        if (button.hasAttribute('data-remove-feature')) {
            row.remove();
            update(title + ' removed.');
            picker.focus();
            return;
        }
        if (button.dataset.move === 'up' && row.previousElementSibling)
            list.insertBefore(row, row.previousElementSibling);
        else if (button.dataset.move === 'down' && row.nextElementSibling)
            list.insertBefore(row.nextElementSibling, row);
        else
            return;
        update(title + ' moved.');
        (button.disabled ? row.querySelector('button:not(:disabled)') : button)?.focus();
    });

    list.addEventListener('dragstart', event => {
        dragged = event.target.closest('li');
        if (dragged) event.dataTransfer.setData('text/plain', dragged.querySelector('input').value);
    });
    list.addEventListener('dragover', event => {
        const target = event.target.closest('li');
        if (!dragged || !target || target === dragged) return;
        event.preventDefault();
        const bounds = target.getBoundingClientRect();
        list.insertBefore(dragged, event.clientY < bounds.top + bounds.height / 2 ? target : target.nextElementSibling);
    });
    list.addEventListener('drop', event => {
        if (dragged) event.preventDefault();
    });
    list.addEventListener('dragend', () => {
        if (dragged) update(dragged.querySelector('[data-order-title]').textContent + ' moved.');
        dragged = null;
    });

    picker?.addEventListener('change', () => update());
    add?.addEventListener('click', () => {
        const option = picker.selectedOptions[0];
        if (!option?.value || option.disabled || list.children.length >= 3) return;
        const row = template.content.firstElementChild.cloneNode(true);
        row.querySelector('input').value = option.value;
        row.querySelector('[data-order-title]').textContent = option.textContent;
        list.append(row);
        update(option.textContent + ' added.');
        row.querySelector('[data-remove-feature]').focus();
    });
    update();
}
