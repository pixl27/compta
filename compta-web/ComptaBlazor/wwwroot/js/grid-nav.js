// Navigation clavier pour la saisie d'écritures
window.setupGridNavigation = function (dotNetHelper) {
    console.log("✅ Grid navigation setup initialized");

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Enter') {
            const activeElement = document.activeElement;
            console.log("🔑 Enter pressed, active element:", activeElement?.id);

            if (activeElement && activeElement.id && activeElement.id.startsWith('cell-')) {
                e.preventDefault();
                e.stopPropagation();

                // Extraire row et col de l'id "cell-0-2"
                const parts = activeElement.id.split('-');
                const row = parseInt(parts[1]);
                const col = parseInt(parts[2]);

                console.log("➡️ Navigating from row:", row, "col:", col);
                dotNetHelper.invokeMethodAsync('NavigateToNextCell', row, col);
            }
        }

        // ArrowDown: Copy from above or auto-balance
        if (e.key === 'ArrowDown') {
            const activeElement = document.activeElement;
            if (activeElement && activeElement.id && activeElement.id.startsWith('cell-')) {
                const parts = activeElement.id.split('-');
                const row = parseInt(parts[1]);
                const col = parseInt(parts[2]);

                // Only if not on first row
                if (row > 0) {
                    e.preventDefault();
                    e.stopPropagation();

                    if (col <= 5) {
                        // Copy from row above for columns 0-5
                        console.log("⬇️ Copy from above: row", row, "col", col);
                        dotNetHelper.invokeMethodAsync('CopyFromAbove', row, col);
                    } else {
                        // Auto-balance for columns 6-7 (Debit/Credit)
                        console.log("⚖️ Auto-balance: row", row, "col", col);
                        dotNetHelper.invokeMethodAsync('AutoBalance', row, col);
                    }
                }
            }
        }
    });
};

window.focusElement = function (elementId) {
    console.log("🎯 Focusing on:", elementId);
    setTimeout(function () {
        const el = document.getElementById(elementId);
        if (el) {
            el.focus();
            if (el.select) el.select();
            console.log("✅ Focused successfully");
        } else {
            console.log("❌ Element not found:", elementId);
        }
    }, 100);
};
