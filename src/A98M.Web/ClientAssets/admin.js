import 'bootstrap';
import 'admin-lte/dist/js/adminlte.js';

document.addEventListener('submit', event => {
    const message = event.target.dataset.confirm;
    if (message && !window.confirm(message)) {
        event.preventDefault();
    }
});
