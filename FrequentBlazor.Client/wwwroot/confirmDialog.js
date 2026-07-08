// JS interop backing ConfirmDialog — the native <dialog> element's showModal()/close() are
// imperative DOM methods with no first-class Blazor binding, so this is the minimal glue.

export function showModal(dialogElement) {
    dialogElement.showModal();
}

export function close(dialogElement) {
    dialogElement.close();
}
