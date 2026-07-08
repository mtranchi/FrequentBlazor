// Deliberately doesn't hand-roll image compression — instead loads the well-established,
// widely-used browser-image-compression library from jsDelivr (a CDN mirror of npm), the same
// way you'd pull in Bootstrap or jQuery from a CDN, rather than shipping/maintaining custom
// canvas code for a well-solved problem. Pinned to an exact version so this component never
// silently breaks if a newer release changes shape.
//
// This file also never sends the original (multi-MB) file across the Blazor interop boundary —
// the <input> element is read directly here in JS via the native File object, compressed
// entirely in the browser, and only the final small result crosses back to .NET. The original
// design routed the full-size file through .NET first (IBrowserFile.OpenReadStream(), then back
// out to JS via DotNetStreamReference) which was both wasteful and the suspected source of an
// unresolved hang in that version — this design has half as many interop hops for the large
// payload, and none at all for it in the C#-bound direction.
const LIBRARY_CDN_URL = 'https://cdn.jsdelivr.net/npm/browser-image-compression@2.0.2/dist/browser-image-compression.min.js';

let libraryLoadPromise = null;

// Guards against injecting a duplicate <script> tag if more than one instance of this component
// is on the same page, or if some other part of the app already loaded this same library.
function ensureLibraryLoaded() {
    if (window.imageCompression) return Promise.resolve();

    libraryLoadPromise ??= new Promise((resolve, reject) => {
        const script = document.createElement('script');
        script.src = LIBRARY_CDN_URL;
        script.onload = resolve;
        script.onerror = () => reject(new Error(`Failed to load ${LIBRARY_CDN_URL}`));
        document.head.appendChild(script);
    });

    return libraryLoadPromise;
}

export function attach(inputElement, dotNetRef, maxSizeMb) {
    inputElement.addEventListener('change', async () => {
        const file = inputElement.files[0];
        if (!file) return;

        await ensureLibraryLoaded();

        const compressed = await window.imageCompression(file, { maxSizeMB: maxSizeMb, useWebWorker: true });
        const bytes = new Uint8Array(await compressed.arrayBuffer());
        await dotNetRef.invokeMethodAsync('OnCompressedFromJs', bytes);
    });
}
