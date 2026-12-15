// Deliberately doesn't hand-roll image compression: it uses browser-image-compression 2.0.2 (MIT),
// served from this package's own wwwroot/lib so uploads do not depend on a third-party CDN. The web
// worker imports the library again by URL, and would default to jsDelivr, so libURL is passed too.
//
// This file also never sends the original (multi-MB) file across the Blazor interop boundary —
// the <input> element is read directly here in JS via the native File object, compressed
// entirely in the browser, and only the final small result crosses back to .NET. The original
// design routed the full-size file through .NET first (IBrowserFile.OpenReadStream(), then back
// out to JS via DotNetStreamReference) which was both wasteful and the suspected source of an
// unresolved hang in that version — this design has half as many interop hops for the large
// payload, and none at all for it in the C#-bound direction.
const LIBRARY_URL = new URL('../lib/browser-image-compression/browser-image-compression.js', import.meta.url).href;

let libraryLoadPromise = null;

// Guards against injecting a duplicate <script> tag if more than one instance of this component
// is on the same page, or if some other part of the app already loaded this same library.
function ensureLibraryLoaded() {
    if (window.imageCompression) return Promise.resolve();

    libraryLoadPromise ??= new Promise((resolve, reject) => {
        const script = document.createElement('script');
        script.src = LIBRARY_URL;
        script.onload = resolve;
        script.onerror = () => reject(new Error(`Failed to load ${LIBRARY_URL}`));
        document.head.appendChild(script);
    });

    return libraryLoadPromise;
}

export function attach(inputElement, dotNetRef, maxSizeMb) {
    const compress = async () => {
        const file = inputElement.files[0];
        if (!file) return;

        await ensureLibraryLoaded();

        const compressed = await window.imageCompression(file, { maxSizeMB: maxSizeMb, useWebWorker: true, libURL: LIBRARY_URL });
        const bytes = new Uint8Array(await compressed.arrayBuffer());
        await dotNetRef.invokeMethodAsync('OnCompressedFromJs', bytes);
    };

    inputElement.addEventListener('change', compress);
    // Lets a browser test know the listener is attached before it picks a file.
    inputElement.dataset.ready = "true";
}
