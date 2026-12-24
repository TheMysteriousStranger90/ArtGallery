// Used by Shared/ConfirmDialog.razor: showModal() gives the focus trap, the backdrop and Esc for free.
export function show(dialog) {
    if (!dialog.open) {
        dialog.showModal();
    }
}

export function close(dialog) {
    if (dialog.open) {
        dialog.close();
    }
}
