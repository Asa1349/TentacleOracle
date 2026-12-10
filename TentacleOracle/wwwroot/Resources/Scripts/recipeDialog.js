(function () {
    const textareaSelector = "textarea[data-autosize-group]";
    const focusFrameSelector = ".recipe-version-text-scroll-frame";
    const focusClasses = {
        ingredients: "focus-ingredients",
        instructions: "focus-instructions"
    };

    function resizeGroup(textareas) {
        if (!textareas.length) return;

        const scrollContainer = textareas[0].closest(".recipe-version-text-scroll");
        const previousScrollTop = scrollContainer?.scrollTop;

        textareas.forEach((textarea) => {
            textarea.style.height = "auto";
        });
        const height = Math.max(...textareas.map((textarea) => textarea.scrollHeight));
        textareas.forEach((textarea) => {
            textarea.style.height = `${height}px`;
        });

        if (scrollContainer) {
            scrollContainer.scrollTop = previousScrollTop;
        }
    }

    function handleInput(event) {
        const groupName = event.currentTarget.dataset.autosizeGroup;
        if (!groupName) return;

        const group = Array.from(document.querySelectorAll(textareaSelector))
            .filter((textarea) => textarea.dataset.autosizeGroup === groupName);
        resizeGroup(group);
    }

    function handleFocus(event) {
        const textarea = event.currentTarget;
        const frame = textarea.closest(focusFrameSelector);
        if (!frame) return;

        const isInstructions = textarea.dataset.focusColumn === "instructions";
        frame.classList.toggle(focusClasses.instructions, isInstructions);
        frame.classList.toggle(focusClasses.ingredients, !isInstructions);
    }

    function handleBlur(event) {
        const frame = event.currentTarget.closest(focusFrameSelector);
        if (!frame) return;

        requestAnimationFrame(() => {
            if (!frame.contains(document.activeElement)) {
                frame.classList.remove(...Object.values(focusClasses));
            }
        });
    }

    window.tentacleOracle ??= {};
    window.tentacleOracle.autoSizeRecipeVersionTextareas = function () {
        const groups = new Map();
        document.querySelectorAll(textareaSelector).forEach((textarea) => {
            const dialog = textarea.closest(".recipe-dialog");
            if (dialog !== null) {
                dialog.classList.add("js-focus-overlay-enabled");
            }

            const groupName = textarea.dataset.autosizeGroup;
            if (groupName) {
                if (!groups.has(groupName)) groups.set(groupName, []);
                groups.get(groupName).push(textarea);
            }

            // Registering the same listener again on a Blazor rerender is a no-op.
            textarea.addEventListener("focus", handleFocus);
            textarea.addEventListener("blur", handleBlur);
            textarea.addEventListener("input", handleInput);
        });

        groups.forEach(resizeGroup);
    };
})();


