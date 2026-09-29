// JS interop backing NullableCheckboxInput's tri-state display -- there is no HTML attribute
// for a checkbox's indeterminate state, only a DOM property, so this has to be set from script.
// Bootstrap's own CSS already styles :indeterminate distinctly (a dash instead of a checkmark),
// no extra styling needed here.

export function setIndeterminate(element, isIndeterminate) {
    if (element) {
        element.indeterminate = isIndeterminate;
    }
}
