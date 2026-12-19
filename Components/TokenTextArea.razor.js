export function getSelection(input) {
    return [input.selectionStart, input.selectionEnd];
}

export function restoreCaret(input, position) {
    input.focus();
    input.setSelectionRange(position, position);
}
