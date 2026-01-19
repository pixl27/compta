window.setupGlobalShortcuts = (dotNetHelper) => {
    document.addEventListener('keydown', function (event) {
        if (event.ctrlKey && (event.key === 'e' || event.key === 'E')) {
            event.preventDefault();
            dotNetHelper.invokeMethodAsync('ToggleEditMode');
        }
    });
};
