document.addEventListener("DOMContentLoaded", () => {
    const modal = document.getElementById("quick-view-modal");
    if (!modal) return;

    const gallery = document.getElementById("quick-view-gallery");
    const title = document.getElementById("quick-view-title");
    const category = document.getElementById("quick-view-category");
    const price = document.getElementById("quick-view-price");
    const description = document.getElementById("quick-view-description");
    const colors = document.getElementById("quick-view-colors");
    const sizes = document.getElementById("quick-view-sizes");
    const colorLabel = document.getElementById("quick-view-color-label");
    const sizeLabel = document.getElementById("quick-view-size-label");
    const stock = document.getElementById("quick-view-stock");
    const variantInput = document.getElementById("quick-view-variant-id");
    const quantityInput = document.getElementById("quick-view-quantity");
    const addButton = document.getElementById("quick-view-add");
    const detailLink = document.getElementById("quick-view-detail-link");

    function cardData(card) {
        const colorButtons = [...card.querySelectorAll("[data-quick-view-color]")];
        const colors = colorButtons.map(button => ({
            colorId: button.dataset.colorId,
            colorName: button.dataset.colorName || "",
            hexCode: button.dataset.hexCode || "#ffffff",
            secondHexCode: button.dataset.secondHexCode || "",
            colorType: button.dataset.colorType || "Solid",
            variantId: button.dataset.variantId || card.dataset.productVariantId || "",
            primaryImage: button.dataset.primaryImage || card.dataset.productPrimaryImage || "/images/placeholder.jpg",
            secondaryImage: button.dataset.secondaryImage || card.dataset.productSecondaryImage || "",
            images: parseImages(button.dataset.images),
            isActive: button.classList.contains("is-active")
        }));
        colors.forEach(color => {
            color.images = uniqueImages(color.images.length ? color.images : [color.primaryImage, color.secondaryImage]);
        });
        const defaultColor = colors.find(color => color.isActive) || colors[0];
        return {
            id: card.dataset.productId,
            name: card.dataset.productName || "",
            category: card.dataset.productCategory || "Active Items",
            price: card.dataset.productPrice || "",
            hasStock: card.dataset.productStock === "true",
            detailUrl: card.dataset.productDetailUrl || "#",
            primaryImage: card.dataset.productPrimaryImage || "/images/placeholder.jpg",
            secondaryImage: card.dataset.productSecondaryImage || "",
            variantId: defaultColor?.variantId || card.dataset.productVariantId || "",
            defaultColorId: defaultColor?.colorId || "",
            galleryImages: defaultColor?.images || uniqueImages([card.dataset.productPrimaryImage, card.dataset.productSecondaryImage]),
            colors,
            sizes: parseSizes(card.dataset.productSizes)
        };
    }

    document.addEventListener("click", event => {
        const quickAddTrigger = event.target.closest("[data-quick-add-open]");
        if (quickAddTrigger) {
            event.preventDefault();
            event.stopPropagation();
            const card = quickAddTrigger.closest(".product-card");
            if (card) openQuickView(cardData(card), "quick-add");
            return;
        }

        const trigger = event.target.closest("[data-quick-view-open]");
        if (trigger) {
            event.preventDefault();
            event.stopPropagation();
            const card = trigger.closest(".product-card");
            if (card) openQuickView(cardData(card), "detail");
            return;
        }

        if (event.target.closest("[data-quick-view-close]")) {
            closeQuickView();
            return;
        }

        if (event.target === modal || event.target.classList.contains("aw-quick-view__backdrop")) {
            closeQuickView();
            return;
        }

        const color = event.target.closest("[data-quick-view-modal-color]");
        if (color) {
            selectColor(color);
            return;
        }

        const size = event.target.closest("[data-quick-view-modal-size]");
        if (size) {
            sizes.querySelectorAll("[data-quick-view-modal-size]").forEach(item => {
                item.classList.toggle("is-active", item === size);
            });
            sizeLabel.textContent = size.dataset.sizeCode || "";
            return;
        }

        const qty = event.target.closest("[data-quick-view-qty]");
        if (qty && quantityInput) {
            const delta = Number(qty.dataset.quickViewQty || 0);
            quantityInput.value = Math.max(1, Number(quantityInput.value || 1) + delta);
        }
    });

    document.addEventListener("keydown", event => {
        if (event.key === "Escape" && modal.classList.contains("is-open")) closeQuickView();
    });

    function openQuickView(product, mode = "detail") {
        const isQuickAdd = mode === "quick-add";
        modal.classList.toggle("is-quick-add", isQuickAdd);
        modal.classList.toggle("is-detail", !isQuickAdd);

        title.textContent = product.name;
        category.textContent = `Home / ${product.category}`;
        price.innerHTML = `<span class="label variant__label">Price</span><strong>${product.price}</strong>`;
        description.textContent = "";
        detailLink.href = product.detailUrl;
        variantInput.value = product.variantId || "";
        quantityInput.value = 1;
        addButton.disabled = !product.hasStock || !product.variantId;
        addButton.textContent = product.hasStock ? "Add to cart" : "Sold out";
        stock.innerHTML = product.hasStock
            ? `<span class="aw-quick-view__stock-dot"></span><span>Còn hàng, sẵn sàng giao</span>`
            : `<span class="aw-quick-view__stock-dot is-out"></span><span>Sold out</span>`;

        renderGallery(product.galleryImages.length ? product.galleryImages : [product.primaryImage, product.secondaryImage], product.name);
        renderColors(product, isQuickAdd);
        renderSizes(product);

        modal.classList.add("is-open");
        modal.setAttribute("aria-hidden", "false");
        document.body.classList.add("aw-quick-view-open");
    }

    function closeQuickView() {
        modal.classList.remove("is-open");
        modal.setAttribute("aria-hidden", "true");
        document.body.classList.remove("aw-quick-view-open");
    }

    function renderGallery(images, productName) {
        const unique = uniqueImages(images);
        const finalImages = unique.length ? unique : ["/images/placeholder.jpg"];
        gallery.innerHTML = `
            <div class="aw-quick-view__gallery-scroll">
                ${finalImages.map((src, index) => `
                    <figure class="aw-quick-view__image-item">
                        <img class="aw-quick-view__image"
                             src="${escapeAttr(src)}"
                             alt="${escapeAttr(index === 0 ? productName : `${productName} ${index + 1}`)}">
                    </figure>
                `).join("")}
            </div>
        `;
    }

    function renderColors(product, hideForQuickAdd = false) {
        colors.innerHTML = "";
        if (hideForQuickAdd || !product.colors.length) {
            colors.closest("fieldset").hidden = true;
            colorLabel.textContent = "";
            return;
        }
        colors.closest("fieldset").hidden = false;
        const activeIndex = Math.max(0, product.colors.findIndex(color => color.colorId === product.defaultColorId));
        colorLabel.textContent = product.colors[activeIndex]?.colorName || product.colors[0].colorName;
        colors.innerHTML = product.colors.map((color, index) => `
            <button type="button"
                    class="aw-quick-view__color-swatch ${index === activeIndex ? "is-active" : ""}"
                    style="--swatch:${escapeAttr(swatchBackground(color))}"
                    data-quick-view-modal-color
                    data-color-id="${escapeAttr(color.colorId)}"
                    data-color-name="${escapeAttr(color.colorName)}"
                    data-variant-id="${escapeAttr(color.variantId)}"
                    data-primary-image="${escapeAttr(color.primaryImage)}"
                    data-secondary-image="${escapeAttr(color.secondaryImage)}"
                    data-images='${escapeAttr(JSON.stringify(color.images || []))}'
                    title="${escapeAttr(color.colorName)}">
                <span></span>
            </button>
        `).join("");
    }

    function swatchBackground(color) {
        const primary = color.hexCode || "#ffffff";
        const secondary = color.secondHexCode || "";
        return secondary
            ? `linear-gradient(135deg, ${primary} 0 50%, ${secondary} 50% 100%)`
            : primary;
    }

    function selectColor(button) {
        const primary = button.dataset.primaryImage || "/images/placeholder.jpg";
        const secondary = button.dataset.secondaryImage || "";
        const images = uniqueImages(parseImages(button.dataset.images));
        colorLabel.textContent = button.dataset.colorName || "";
        variantInput.value = button.dataset.variantId || "";
        renderGallery(images.length ? images : [primary, secondary], title.textContent || "");
        colors.querySelectorAll("[data-quick-view-modal-color]").forEach(item => {
            item.classList.toggle("is-active", item === button);
        });
    }

    function renderSizes(product) {
        sizes.innerHTML = "";
        const productSizes = product.sizes || [];
        if (!productSizes.length) {
            sizes.closest("fieldset").hidden = true;
            sizeLabel.textContent = "";
            return;
        }

        sizes.closest("fieldset").hidden = false;
        sizeLabel.textContent = productSizes[0].sizeCode || "";
        sizes.innerHTML = productSizes.map((size, index) => `
            <button type="button"
                    class="${index === 0 ? "is-active" : ""}"
                    data-quick-view-modal-size
                    data-size-code="${escapeAttr(size.sizeCode)}">
                ${escapeAttr(size.sizeCode)}
            </button>
        `).join("");
    }

    function uniqueImages(images) {
        return [...new Set((images || []).filter(src => src && src.trim()))];
    }

    function parseImages(value) {
        if (!value) return [];
        try {
            const parsed = JSON.parse(value);
            return Array.isArray(parsed) ? parsed.map(String) : [];
        } catch {
            return value.split("|").map(item => item.trim()).filter(Boolean);
        }
    }

    function parseSizes(value) {
        if (!value) return [];
        try {
            const parsed = JSON.parse(value);
            return Array.isArray(parsed)
                ? parsed
                    .map(item => ({ sizeCode: String(item?.SizeCode || item?.sizeCode || item || "").trim() }))
                    .filter(item => item.sizeCode)
                : [];
        } catch {
            return value.split("|")
                .map(item => ({ sizeCode: item.trim() }))
                .filter(item => item.sizeCode);
        }
    }

    function escapeAttr(value) {
        return String(value || "")
            .replaceAll("&", "&amp;")
            .replaceAll('"', "&quot;")
            .replaceAll("<", "&lt;")
            .replaceAll(">", "&gt;");
    }
});
