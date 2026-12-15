(() => {
    const motion = matchMedia('(prefers-reduced-motion: reduce)');
    const terminal = document.querySelector('[data-home-terminal]');
    if (!terminal || typeof terminal.animate !== 'function') return;

    const active = new Set();
    function animate(element, frames, options) {
        const animation = element.animate(frames, options);
        active.add(animation);
        animation.onfinish = animation.oncancel = () => active.delete(animation);
    }

    function clearAnimations() {
        for (const animation of active) animation.cancel();
        active.clear();
    }

    function animateTerminal() {
        if (motion.matches || terminal.contains(document.activeElement)) return;

        let delay = 0;
        for (const stage of terminal.querySelectorAll('.terminal-body > *')) {
            if (stage.offsetHeight === 0) continue;

            animate(stage, [{ opacity: 0 }, { opacity: 1 }], {
                delay, duration: 170, fill: 'backwards'
            });
            delay += 140;
            for (const line of stage.querySelectorAll('[data-hero-cmd-1], [data-hero-cmd-2]')) {
                const rightToLeft = getComputedStyle(line).direction === 'rtl';
                const duration = Math.min(290, line.textContent.length * 15);
                animate(line, [
                    { clipPath: rightToLeft ? 'inset(0 0 0 100%)' : 'inset(0 100% 0 0)' },
                    { clipPath: 'inset(0 0 0 0)' }
                ], {
                    delay, duration, easing: 'steps(16, end)', fill: 'backwards'
                });
                delay += duration;
                if (delay > 1000) break;
            }
        }
    }

    motion.addEventListener('change', clearAnimations);
    terminal.addEventListener('focusin', clearAnimations);
    animateTerminal();
    window.addEventListener('pageshow', event => {
        if (event.persisted) {
            clearAnimations();
            animateTerminal();
        }
    });

    if (typeof IntersectionObserver === 'function') {
        const observer = new IntersectionObserver(entries => {
            for (const entry of entries) {
                if (!entry.isIntersecting) continue;

                observer.unobserve(entry.target);
                if (motion.matches || entry.target.contains(document.activeElement)) continue;

                animate(entry.target, [
                    { opacity: 0.9, transform: 'translateY(12px)' },
                    { opacity: 1, transform: 'none' }
                ], { duration: 350, easing: 'ease-out' });
            }
        });
        document.querySelectorAll('[data-home-reveal]').forEach(section => {
            observer.observe(section);
            section.addEventListener('focusin', clearAnimations);
        });
    }
})();
