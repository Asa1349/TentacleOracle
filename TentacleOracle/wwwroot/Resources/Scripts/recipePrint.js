window.tentacleOracle ??= {};

window.tentacleOracle.printRecipeVersion = async function (data) {
    const printFrame = createRecipePrintFrame();
    const cleanup = () => printFrame.remove();

    try {
        const frameLoaded = new Promise((resolve) => {
            printFrame.addEventListener("load", resolve, {once: true});
        });
        document.body.appendChild(printFrame);
        await frameLoaded;

        const printWindow = printFrame.contentWindow;
        const printDocument = printWindow.document;

        const recipeTitle = data.recipeName || "Recipe";
        printDocument.title = recipeTitle;
        await loadRecipePrintStyles(printDocument);

        const root = createRecipePrintElement(printDocument, "main", "recipe-print-document");
        const title = createRecipePrintElement(printDocument, "h1", "recipe-print-title", recipeTitle);
        const columns = createRecipePrintElement(printDocument, "div", "recipe-print-columns");
        columns.append(createPrintColumn(printDocument, "Ingredients"), createPrintColumn(printDocument, "Instructions"));
        const recipeEnd = createRecipePrintEnd(printDocument, data);
        const pictures = createRecipePrintPictures(printDocument, data.additionalImageUrls);

        printDocument.body.appendChild(root);
        // Load detached images before measuring the pages. Failed images retain their alt text.
        const images = [recipeEnd, pictures].flatMap((section) => section ? Array.from(section.querySelectorAll("img")) : []);
        await Promise.allSettled(images.map((image) => image.decode()));
        await printDocument.fonts.ready;
        const pages = paginateRecipePrint(root, title, columns, [data.ingredients, data.instructions], recipeEnd, pictures);
        const printedAt = data.includePrintDate ? formatLocalPrintDate(new Date()) : null;
        addRecipePrintFooters(pages, printedAt, data.includePageNumbers);

        printWindow.addEventListener("afterprint", cleanup, {once: true});
        printWindow.focus();
        printWindow.print();
    } catch (error) {
        cleanup();
        throw error;
    }
};

function createRecipePrintFrame() {
    const a4Width = "210mm";
    const a4Height = "297mm";
    const printFrame = document.createElement("iframe");
    printFrame.title = "Recipe print document";
    printFrame.tabIndex = -1;
    printFrame.srcdoc = '<!doctype html><html lang="en"><head><meta charset="utf-8"><title></title></head><body></body></html>';
    Object.assign(printFrame.style, {
        position: "fixed",
        left: `-${a4Width}`,
        top: "0",
        width: a4Width,
        height: a4Height,
        border: "0",
        opacity: "0",
        pointerEvents: "none"
    });
    return printFrame;
}

function loadRecipePrintStyles(printDocument) {
    const stylesheet = printDocument.createElement("link");
    stylesheet.rel = "stylesheet";
    stylesheet.href = "/Resources/Styles/RecipePrint.css";
    return new Promise((resolve, reject) => {
        stylesheet.addEventListener("load", resolve, {once: true});
        stylesheet.addEventListener("error", () => reject(new Error("Could not load the recipe print stylesheet.")), {once: true});
        printDocument.head.appendChild(stylesheet);
    });
}

function createRecipePrintEnd(printDocument, data) {
    const metadataItems = [
        data.servings == null ? null : `Servings: ${data.servings}`,
        data.caloriesPerServing == null ? null : `Kcal per serving: ${data.caloriesPerServing}`,
        data.preparationTimeMinutes == null ? null : `Preparation time: ${data.preparationTimeMinutes} min`
    ].filter(Boolean);
    if (!data.firstImageUrl && !metadataItems.length) return null;

    const recipeEnd = createRecipePrintElement(printDocument, "footer", "recipe-print-end");
    if (data.firstImageUrl) {
        const image = createRecipePrintImage(printDocument, data.firstImageUrl, "Recipe cover image");
        image.className = "recipe-print-first-image";
        recipeEnd.appendChild(image);
    }
    if (metadataItems.length) {
        const metadata = createRecipePrintElement(printDocument, "div", "recipe-print-metadata");
        metadata.append(...metadataItems.map((text) => createRecipePrintElement(printDocument, "span", "", text)));
        recipeEnd.appendChild(metadata);
    }
    return recipeEnd;
}

function createRecipePrintPictures(printDocument, imageUrls) {
    if (!Array.isArray(imageUrls) || !imageUrls.length) return null;

    const pictures = createRecipePrintElement(printDocument, "section", "recipe-print-pictures");
    const gallery = createRecipePrintElement(printDocument, "div", "recipe-print-gallery");
    gallery.append(...imageUrls.map((url) => createRecipePrintImage(printDocument, url, "Additional recipe information")));
    pictures.append(createRecipePrintElement(printDocument, "h2", "", "Pictures"), gallery);
    return pictures;
}

function createRecipePrintImage(printDocument, url, alt) {
    const image = printDocument.createElement("img");
    image.alt = alt;
    image.src = url;
    return image;
}

function createRecipePrintElement(printDocument, tagName, className, text) {
    const element = printDocument.createElement(tagName);
    if (className) element.className = className;
    if (text !== undefined) element.textContent = text;
    return element;
}

function createPrintColumn(printDocument, heading) {
    const section = createRecipePrintElement(printDocument, "section", "recipe-print-column");
    const title = createRecipePrintElement(printDocument, "h2", "", heading);
    const content = createRecipePrintElement(printDocument, "p", "recipe-print-text");
    section.append(title, content);
    return section;
}

function paginateRecipePrint(root, title, columns, texts, recipeEnd, pictures) {
    const roundingTolerancePx = 1;
    const printDocument = root.ownerDocument;
    const pages = [];
    const addPage = () => {
        const sheet = createRecipePrintElement(printDocument, "section", "recipe-print-page");
        const content = createRecipePrintElement(printDocument, "div", "recipe-print-page-content");
        sheet.appendChild(content);
        root.appendChild(sheet);
        pages.push(sheet);
        return content;
    };

    const fits = (page, block) => block.getBoundingClientRect().bottom <= page.getBoundingClientRect().bottom;
    const continuation = columns.cloneNode(true);
    continuation.classList.add("recipe-print-continuation");
    continuation.querySelectorAll("h2").forEach((heading) => heading.remove());

    let page = addPage();
    page.append(title, columns);
    let remaining = texts.map((text) => Array.from((text || "").replace(/\r\n?/g, "\n")));
    let pageColumns = columns;
    do {
        const fields = pageColumns.querySelectorAll(".recipe-print-text");
        const previous = remaining;
        remaining = previous.map((text, index) => fitRecipePrintText(text, fields[index], () => fits(page, pageColumns)));
        if (remaining.every((text) => !text.length)) break;
        if (remaining.every((text, index) => text.length === previous[index].length) && pageColumns !== columns) {
            throw new Error("Recipe text does not fit on an empty print page.");
        }
        page = addPage();
        pageColumns = continuation.cloneNode(true);
        page.appendChild(pageColumns);
    } while (true);

    if (recipeEnd) {
        const availableHeight = page.getBoundingClientRect().bottom - pageColumns.getBoundingClientRect().bottom;
        page.appendChild(recipeEnd);
        // Compare heights, not the bottom edge moved by the flex auto margin.
        // A subpixel rounding difference fits safely inside the reserved footer gap.
        if (recipeEnd.getBoundingClientRect().height > availableHeight + roundingTolerancePx) {
            addPage().appendChild(recipeEnd);
        }
    }

    if (pictures) addPage().appendChild(pictures);

    return pages;
}

function formatLocalPrintDate(date) {
    const twoDigits = (value) => String(value).padStart(2, "0");
    const day = twoDigits(date.getDate());
    const month = twoDigits(date.getMonth() + 1);
    const hours = twoDigits(date.getHours());
    const minutes = twoDigits(date.getMinutes());
    return `${day}.${month}.${date.getFullYear()} ${hours}:${minutes}`;
}

function addRecipePrintFooters(pages, printedAt, includePageNumbers) {
    const showPageNumbers = includePageNumbers && pages.length > 1;
    if (!printedAt && !showPageNumbers) return;

    pages.forEach((sheet, index) => {
        const printDocument = sheet.ownerDocument;
        const footer = createRecipePrintElement(printDocument, "div", "recipe-print-page-footer");
        if (printedAt) {
            footer.appendChild(createRecipePrintElement(printDocument, "span", "recipe-print-date", `Printed: ${printedAt}`));
        }
        if (showPageNumbers) {
            const number = createRecipePrintElement(printDocument, "div", "recipe-print-page-number", `Page ${index + 1}/${pages.length}`);
            footer.appendChild(number);
        }
        sheet.appendChild(footer);
    });
}

function fitRecipePrintText(text, field, fits) {
    let low = 0;
    let high = text.length;
    while (low < high) {
        const middle = Math.ceil((low + high) / 2);
        field.textContent = text.slice(0, middle).join("");
        if (fits()) low = middle;
        else high = middle - 1;
    }

    // Prefer moving an incomplete word to the next sheet, but still split long unbroken text.
    let end = low;
    if (end < text.length && !/\s/.test(text[end])) {
        while (end > 0 && !/\s/.test(text[end - 1])) end--;
    }
    end ||= low;
    field.textContent = text.slice(0, end).join("");
    return text.slice(end);
}


