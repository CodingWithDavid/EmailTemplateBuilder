export function openModal(dialog) {
    if (dialog && !dialog.open) {
        dialog.showModal();
    }
}

export function closeModal(dialog) {
    if (dialog && dialog.open) {
        dialog.close();
    }
}
