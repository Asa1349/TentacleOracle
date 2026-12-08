window.tentacleOracle = window.tentacleOracle || {};

window.tentacleOracle.autoSizeRecipeVersionTextareas = function () {
    const textareas = document.querySelectorAll("textarea[data-autosize-group]");
    const groups = new Set();

    const resizeGroup = (groupName) => {
        if (!groupName) {
            return;
        }

        const selector = 'textarea[data-autosize-group="' + groupName + '"]';
        const groupTextareas = document.querySelectorAll(selector);
        const scrollContainer = groupTextareas.length > 0
            ? groupTextareas[0].closest(".recipe-version-text-scroll")
            : null;
        const previousScrollTop = scrollContainer ? scrollContainer.scrollTop : 0;
        let maxHeight = 0;

        groupTextareas.forEach((textarea) => {
            textarea.style.height = "auto";
            maxHeight = Math.max(maxHeight, textarea.scrollHeight);
        });

        groupTextareas.forEach((textarea) => {
            textarea.style.height = maxHeight + "px";
        });

        if (scrollContainer) {
            scrollContainer.scrollTop = previousScrollTop;
        }
    };

    textareas.forEach((textarea) => {
        const dialogRoot = textarea.closest(".recipe-dialog");
        if (dialogRoot) {
            dialogRoot.classList.add("js-focus-overlay-enabled");
        }

        const groupName = textarea.dataset.autosizeGroup;
        if (groupName) {
            groups.add(groupName);
        }

        if (textarea.dataset.autosizeBound === "1") {
            return;
        }

        textarea.addEventListener("focus", () => {
            const focusFrame = textarea.closest(".recipe-version-text-scroll-frame");
            if (!focusFrame) {
                return;
            }

            focusFrame.classList.remove("focus-ingredients", "focus-instructions");
            if (textarea.dataset.focusColumn === "instructions") {
                focusFrame.classList.add("focus-instructions");
            } else {
                focusFrame.classList.add("focus-ingredients");
            }
        });

        textarea.addEventListener("blur", () => {
            const focusFrame = textarea.closest(".recipe-version-text-scroll-frame");
            if (!focusFrame) {
                return;
            }

            requestAnimationFrame(() => {
                if (!focusFrame.contains(document.activeElement)) {
                    focusFrame.classList.remove("focus-ingredients", "focus-instructions");
                }
            });
        });

        textarea.addEventListener("input", () => {
            resizeGroup(textarea.dataset.autosizeGroup);
        });

        textarea.dataset.autosizeBound = "1";
    });

    groups.forEach((groupName) => resizeGroup(groupName));
};

window.tentacleOracle.printRecipeVersion = function () {
    window.print();
};
