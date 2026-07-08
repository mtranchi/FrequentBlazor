// JS interop backing EditFormEnhanced's auto-focus and scroll-to-invalid features.
// Kept minimal and specific to those two jobs rather than a general-purpose utility grab-bag.

export function focusFirstInput(formElement) {
    const firstInput = formElement.querySelector('input, select, textarea');
    firstInput?.focus();
}

export function scrollToFirstInvalid(formElement) {
    const firstInvalid = formElement.querySelector('.invalid');
    firstInvalid?.scrollIntoView({ behavior: 'smooth', block: 'center' });
}
