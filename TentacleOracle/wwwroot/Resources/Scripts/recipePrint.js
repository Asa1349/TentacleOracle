window.tentacleOracle = window.tentacleOracle || {};

window.tentacleOracle.printRecipeVersion = async function (data) {
    const printFrame = document.createElement("iframe");
    printFrame.setAttribute("title", "Recipe print document");
    printFrame.style.position = "fixed";
    printFrame.style.left = "-10000px";
    printFrame.style.top = "0";
    printFrame.style.width = "210mm";
    printFrame.style.height = "297mm";
    printFrame.style.border = "0";
    printFrame.style.opacity = "0";
    printFrame.style.pointerEvents = "none";
    document.body.appendChild(printFrame);

    const printWindow = printFrame.contentWindow;
    const printDocument = printWindow.document;
    printDocument.open();
    printDocument.write("<!doctype html><html lang=\"de\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><title></title></head><body></body></html>");
    printDocument.close();
    printDocument.title = data.recipeName || "Recipe";

    const stylesheet = printDocument.createElement("link");
    stylesheet.rel = "stylesheet";
    stylesheet.href = "/Resources/Styles/RecipePrint.css";
    const stylesheetLoaded = new Promise((resolve) => {
        stylesheet.addEventListener("load", resolve, {once: true});
        stylesheet.addEventListener("error", resolve, {once: true});
    });
    printDocument.head.appendChild(stylesheet);
    await stylesheetLoaded;

    const root = printDocument.createElement("main");
    root.className = "recipe-print-document";

    const title = printDocument.createElement("h1");
    title.className = "recipe-print-title";
    title.textContent = data.recipeName || "Recipe";
    root.appendChild(title);

    const columns = printDocument.createElement("div");
    columns.className = "recipe-print-columns";
    columns.append(
        createPrintColumn(printDocument, "Ingredients", data.ingredients),
        createPrintColumn(printDocument, "Instructions", data.instructions));
    root.appendChild(columns);

    const metadataItems = [
        data.servings == null ? null : `Servings: ${data.servings}`,
        data.caloriesPerServing == null ? null : `Kcal per serving: ${data.caloriesPerServing}`,
        data.preparationTimeMinutes == null ? null : `Preparation time: ${data.preparationTimeMinutes} min`
    ].filter(Boolean);
    if (data.firstImageUrl || metadataItems.length > 0) {
        const recipeEnd = printDocument.createElement("footer");
        recipeEnd.className = "recipe-print-end";
        if (data.firstImageUrl) {
            const firstImage = printDocument.createElement("img");
            firstImage.className = "recipe-print-first-image";
            firstImage.src = data.firstImageUrl;
            firstImage.alt = "Recipe cover image";
            firstImage.loading = "eager";
            recipeEnd.appendChild(firstImage);
        }

        if (metadataItems.length > 0) {
            const metadata = printDocument.createElement("div");
            metadata.className = "recipe-print-metadata";
            metadataItems.forEach((text) => {
                const item = printDocument.createElement("span");
                item.textContent = text;
                metadata.appendChild(item);
            });
            recipeEnd.appendChild(metadata);
        }
        root.appendChild(recipeEnd);
    }

    if (Array.isArray(data.additionalImageUrls) && data.additionalImageUrls.length > 0) {
        const pictures = printDocument.createElement("section");
        pictures.className = "recipe-print-pictures";
        const picturesTitle = printDocument.createElement("h2");
        picturesTitle.textContent = "Pictures";
        pictures.appendChild(picturesTitle);

        const gallery = printDocument.createElement("div");
        gallery.className = "recipe-print-gallery";
        data.additionalImageUrls.forEach((url) => {
            const image = printDocument.createElement("img");
            image.src = url;
            image.alt = "Additional recipe information";
            image.loading = "eager";
            gallery.appendChild(image);
        });
        pictures.appendChild(gallery);
        root.appendChild(pictures);
    }

    printDocument.body.appendChild(root);


    const images = Array.from(printDocument.images);
    await Promise.all(images.map((image) => {
        if (image.complete) return Promise.resolve();
        return new Promise((resolve) => {
            image.addEventListener("load", resolve, {once: true});
            image.addEventListener("error", resolve, {once: true});
        });
    }));
    await printDocument.fonts.ready;
    const recipeEnd = printDocument.querySelector(".recipe-print-end");
    if (recipeEnd) {
        const pageContentHeight = (297 - 14 - 16) * 96 / 25.4;
        const contentEnd = columns.getBoundingClientRect().bottom - root.getBoundingClientRect().top;
        const regularGap = 3 * 96 / 25.4;
        const remainingSpace = pageContentHeight - (contentEnd % pageContentHeight)
            - recipeEnd.getBoundingClientRect().height - regularGap - 2 * 96 / 25.4;
        if (remainingSpace > 0) {
            recipeEnd.style.marginTop = `${regularGap + remainingSpace}px`;
        }
    }
    await new Promise((resolve) => printWindow.requestAnimationFrame(resolve));

    const cleanup = () => printFrame.remove();
    printWindow.addEventListener("afterprint", cleanup, {once: true});
    printWindow.focus();
    printWindow.print();
};

function createPrintColumn(printDocument, heading, text) {
    const section = printDocument.createElement("section");
    section.className = "recipe-print-column";
    const title = printDocument.createElement("h2");
    title.textContent = heading;
    const content = printDocument.createElement("p");
    content.className = "recipe-print-text";
    content.textContent = text || "";
    section.append(title, content);
    return section;
}


