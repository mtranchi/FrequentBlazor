// Quill 2 (BSD-3, vendored in /_content/FrequentBlazor.Client/lib/quill) is added to the page only when an editor is shown,
// and only if it is not already there: the <head> is checked for its script and stylesheet tags first, so two editors
// (or another component that loaded Quill itself) never load it twice, and a page with no editor never loads it at all.
const BASE = '/_content/FrequentBlazor.Client/lib/quill/';
const QUILL_JS = BASE + 'quill.min.js';
const STYLES = [BASE + 'quill.snow.css', BASE + 'rich-text-editor.css'];

function ensureStylesheet(href) {
    if (document.head.querySelector(`link[rel="stylesheet"][href="${href}"]`)) return;
    const link = document.createElement('link');
    link.rel = 'stylesheet';
    link.href = href;
    document.head.appendChild(link);
}

function loadQuill() {
    STYLES.forEach(ensureStylesheet);
    if (window.Quill) return Promise.resolve(window.Quill);

    // A tag may already be in the head but still downloading: wait on it instead of adding a second one.
    let script = document.head.querySelector(`script[src="${QUILL_JS}"]`);
    if (!script) {
        script = document.createElement('script');
        script.src = QUILL_JS;
        document.head.appendChild(script);
    }
    return new Promise((resolve, reject) => {
        script.addEventListener('load', () => resolve(window.Quill), { once: true });
        script.addEventListener('error', () => {
            script.remove(); // so the next editor tries again
            reject(new Error('Quill did not load'));
        }, { once: true });
    });
}

const editors = new WeakMap();

// getSemanticHTML (not root.innerHTML) so bullet lists come out as <ul>, not Quill's <ol data-list="bullet">.
function currentHtml(quill) {
    return quill.getText().trim() === '' && quill.root.querySelectorAll('img').length === 0 ? '' : quill.getSemanticHTML();
}

// Quill's toolbar buttons are icons with no text; give each an accessible name and a tooltip.
const BUTTON_NAMES = {
    'ql-bold': 'Bold', 'ql-italic': 'Italic', 'ql-underline': 'Underline', 'ql-link': 'Link', 'ql-blockquote': 'Quote',
    'ql-clean': 'Clear formatting',
};

function nameToolbar(toolbar) {
    for (const button of toolbar.querySelectorAll('button')) {
        let name = Object.entries(BUTTON_NAMES).find(([cls]) => button.classList.contains(cls))?.[1];
        if (!name && button.classList.contains('ql-list')) name = button.value === 'ordered' ? 'Numbered list' : 'Bulleted list';
        if (name) {
            button.setAttribute('aria-label', name);
            button.setAttribute('title', name);
        }
    }
    // The heading dropdown: a real labelled control instead of an unnamed span.
    const picker = toolbar.querySelector('.ql-header');
    if (picker) {
        picker.setAttribute('aria-label', 'Text style');
        const label = toolbar.querySelector('.ql-picker.ql-header .ql-picker-label');
        if (label) {
            label.setAttribute('aria-label', 'Text style');
            label.setAttribute('role', 'button');
        }
        toolbar.querySelectorAll('.ql-picker.ql-header .ql-picker-item').forEach((item) => {
            const value = item.getAttribute('data-value');
            item.setAttribute('aria-label', value === '2' ? 'Large heading' : value === '3' ? 'Small heading' : 'Normal text');
        });
    }
}

export async function init(host, labelId, html, dotNetRef, required, invalid, describedByValidation, describedByHelp) {
    const Quill = await loadQuill();
    const quill = new Quill(host, {
        theme: 'snow',
        modules: {
            toolbar: [
                [{ header: [2, 3, false] }],
                ['bold', 'italic', 'underline'],
                [{ list: 'ordered' }, { list: 'bullet' }],
                ['link', 'blockquote'],
                ['clean']
            ]
        }
    });

    const toolbar = host.parentElement.querySelector('.ql-toolbar');
    if (toolbar) nameToolbar(toolbar);

    quill.root.setAttribute('role', 'textbox');
    quill.root.setAttribute('aria-multiline', 'true');
    if (labelId) quill.root.setAttribute('aria-labelledby', labelId);
    if (required) quill.root.setAttribute('aria-required', 'true');
    quill.root.setAttribute('aria-invalid', invalid ? 'true' : 'false');
    quill.root.setAttribute('aria-describedby', [describedByValidation, describedByHelp].filter(Boolean).join(' '));

    if (html) quill.setContents(quill.clipboard.convert({ html }), 'silent');

    let timer;
    quill.on('text-change', (delta, old, source) => {
        if (source === 'silent') return;
        clearTimeout(timer);
        timer = setTimeout(() => dotNetRef.invokeMethodAsync('OnChanged', currentHtml(quill)), 250);
    });
    quill.root.addEventListener('blur', () => {
        clearTimeout(timer);
        dotNetRef.invokeMethodAsync('OnChanged', currentHtml(quill));
    });

    editors.set(host, quill);
}

export function setHtml(host, html) {
    const quill = editors.get(host);
    if (!quill) return;
    quill.setContents(html ? quill.clipboard.convert({ html }) : [], 'silent');
}

export function setInvalid(host, invalid) {
    editors.get(host)?.root.setAttribute('aria-invalid', invalid ? 'true' : 'false');
}

export function destroy(host) {
    editors.delete(host);
}
