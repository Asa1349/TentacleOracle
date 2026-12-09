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

window.tentacleOracle.printRecipeVersion = function (printedAt, recipeName) {
    const body = document.body;
    if (!body) {
        window.print();
        return;
    }

    const printClass = "printing-recipe-version";
    const footerClass = "recipe-version-print-footer recipe-version-print-footer--detached";
    const footer = document.createElement("div");
    footer.className = footerClass;

    const dateSpan = document.createElement("span");
    dateSpan.className = "recipe-version-print-date";
    dateSpan.textContent = "Printed: " + printedAt;

    const nameSpan = document.createElement("span");
    nameSpan.className = "recipe-version-print-name";
    nameSpan.textContent = recipeName || "";

    const pageSpan = document.createElement("span");
    pageSpan.className = "recipe-version-print-page";

    footer.appendChild(dateSpan);
    footer.appendChild(nameSpan);
    footer.appendChild(pageSpan);

    const cleanup = function () {
        body.classList.remove(printClass);
        if (footer.parentNode) {
            footer.parentNode.removeChild(footer);
        }
    };

    body.appendChild(footer);
    body.classList.add(printClass);
    window.addEventListener("afterprint", cleanup, {once: true});

    // Let the browser apply print-only styles before opening print preview.
    requestAnimationFrame(function () {
        requestAnimationFrame(function () {
            window.print();
        });
    });
};
