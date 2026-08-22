document.addEventListener("DOMContentLoaded", function () {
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

    let variants = [];
    let selectedColor = "";
    let currentProduct = null;
    const productCache = new Map();

    document.addEventListener("click", async function (event) {
        const cardColor = event.target.closest("[data-card-color]");
        if (cardColor) {
            event.preventDefault();
            event.stopPropagation();
            await previewCardColor(cardColor);
            return;
        }

        const trigger = event.target.closest("[data-quick-view-product]");
        if (trigger) {
            event.preventDefault();
            event.stopPropagation();
            await openQuickView(trigger.dataset.quickViewProduct, trigger.dataset.selectedColor);
            return;
        }

        if (event.target.closest("[data-quick-view-close]")) {
            closeQuickView();
            return;
        }

        const colorButton = event.target.closest("[data-quick-view-color]");
        if (colorButton) {
            selectColor(colorButton.dataset.quickViewColor);
            return;
        }

        const sizeButton = event.target.closest("[data-quick-view-variant]");
        if (sizeButton && !sizeButton.disabled) {
            selectVariant(Number(sizeButton.dataset.quickViewVariant));
            return;
        }

        const qtyButton = event.target.closest("[data-quick-view-qty]");
        if (qtyButton) {
            const delta = Number(qtyButton.dataset.quickViewQty);
            const max = Number(quantityInput.max || 99);
            quantityInput.value = Math.min(max, Math.max(1, Number(quantityInput.value || 1) + delta));
        }
    });

    document.addEventListener("keydown", event => {
        if (event.key === "Escape" && modal.classList.contains("is-open")) closeQuickView();
    });

    async function getProduct(productId) {
        const key = String(productId);
        if (productCache.has(key)) return productCache.get(key);

        const response = await fetch(`/Home/QuickView?id=${encodeURIComponent(productId)}`, {
            headers: { "Accept": "application/json" }
        });
        if (!response.ok) throw new Error("Không thể tải thông tin sản phẩm.");

        const product = await response.json();
        productCache.set(key, product);
        return product;
    }

    async function previewCardColor(button) {
        const card = button.closest(".product-card");
        if (!card) return;

        try {
            const product = await getProduct(button.dataset.productId);
            const colorName = button.dataset.colorName;
            const colorVariants = (product.variants || []).filter(v => v.colorName === colorName);
            const previewVariant = colorVariants.find(v => v.stockQuantity > 0) || colorVariants[0];
            const previewImages = uniqueImages(colorVariants.flatMap(v => v.images || []));
            const previewImage = previewImages[0] || previewVariant?.imageUrl || product.imageUrl;

            if (previewImage) {
                const primaryImage = card.querySelector(".product-card__image--primary");
                if (primaryImage) {
                    primaryImage.src = previewImage;
                    primaryImage.alt = `${product.productName} - ${colorName}`;
                }

                const secondaryImage = card.querySelector(".product-card__image--secondary");
                if (secondaryImage) {
                    const secondaryPreview = previewImages[1];
                    if (secondaryPreview) {
                        secondaryImage.src = secondaryPreview;
                        secondaryImage.hidden = false;
                    } else {
                        secondaryImage.hidden = true;
                    }
                }
            }

            card.querySelectorAll("[data-card-color]").forEach(swatch => {
                swatch.classList.toggle("is-active", swatch === button);
            });

            const variantInputElement = card.querySelector("[data-card-variant-input]");
            if (variantInputElement && previewVariant) {
                variantInputElement.value = previewVariant.variantID;
            }

            const quickViewTrigger = card.querySelector("[data-quick-view-product]");
            if (quickViewTrigger) quickViewTrigger.dataset.selectedColor = colorName;
        } catch (error) {
            console.error(error);
        }
    }

    async function openQuickView(productId, preferredColor) {
        setLoading(true);
        modal.classList.add("is-open");
        modal.setAttribute("aria-hidden", "false");
        document.body.classList.add("aw-quick-view-open");

        try {
            const product = await getProduct(productId);
            currentProduct = product;
            variants = product.variants || [];
            title.textContent = product.productName;
            category.textContent = `Shop All / ${product.categoryName || "Sản phẩm"}`;
            description.textContent = product.description || "";
            detailLink.href = `/Home/Details/${product.productID}`;

            const firstAvailable = variants.find(v => v.stockQuantity > 0) || variants[0];
            selectedColor = variants.some(v => v.colorName === preferredColor)
                ? preferredColor
                : (firstAvailable?.colorName || "");
            renderColors();
            selectColor(selectedColor);
        } catch (error) {
            closeQuickView();
            alert(error.message || "Không thể tải thông tin sản phẩm.");
        } finally {
            setLoading(false);
        }
    }

    function closeQuickView() {
        modal.classList.remove("is-open");
        modal.setAttribute("aria-hidden", "true");
        document.body.classList.remove("aw-quick-view-open");
    }

    function renderColors() {
        const uniqueColors = [...new Map(variants.map(v => [v.colorName, v])).values()];
        colors.innerHTML = uniqueColors.map(v => `
            <button type="button"
                    class="${v.colorName === selectedColor ? "is-active" : ""}"
                    data-quick-view-color="${escapeAttribute(v.colorName)}"
                    title="${escapeAttribute(v.colorName)}"
                    aria-label="Chọn màu ${escapeAttribute(v.colorName)}"
                    style="--swatch:${escapeAttribute(v.hexCode || "#ffffff")}">
                <span></span>
            </button>
        `).join("");
    }

    function selectColor(colorName) {
        selectedColor = colorName;
        colorLabel.textContent = colorName;
        renderColors();

        const colorVariants = variants.filter(v => v.colorName === colorName);
        const colorImages = uniqueImages(colorVariants.flatMap(v => v.images || []));
        renderGallery(
            colorImages.length ? colorImages : (currentProduct?.images || [currentProduct?.imageUrl]),
            currentProduct?.productName || ""
        );

        sizes.innerHTML = colorVariants.map(v => `
            <button type="button"
                    data-quick-view-variant="${v.variantID}"
                    ${v.stockQuantity <= 0 ? "disabled" : ""}>
                ${escapeHtml(v.sizeCode)}
            </button>
        `).join("");

        const firstAvailable = colorVariants.find(v => v.stockQuantity > 0) || colorVariants[0];
        if (firstAvailable) selectVariant(firstAvailable.variantID);
    }

    function selectVariant(variantId) {
        const variant = variants.find(v => v.variantID === variantId);
        if (!variant) return;

        variantInput.value = variant.variantID;
        sizeLabel.textContent = variant.sizeCode;
        quantityInput.value = 1;
        quantityInput.max = Math.max(1, variant.stockQuantity);
        stock.textContent = variant.stockQuantity > 0
            ? `Còn ${variant.stockQuantity} sản phẩm`
            : "Hết hàng";
        stock.classList.toggle("is-out", variant.stockQuantity <= 0);
        addButton.disabled = variant.stockQuantity <= 0;
        addButton.textContent = variant.stockQuantity > 0 ? "Add to cart" : "Sold out";
        price.innerHTML = variant.hasDiscount
            ? `<strong>${formatCurrency(variant.effectivePrice)}</strong><del>${formatCurrency(variant.sellingPrice)}</del>`
            : `<strong>${formatCurrency(variant.effectivePrice)}</strong>`;

        sizes.querySelectorAll("[data-quick-view-variant]").forEach(button => {
            button.classList.toggle("is-active", Number(button.dataset.quickViewVariant) === variantId);
        });
    }

    function renderGallery(images, productName) {
        const safeImages = uniqueImages((images || []).filter(Boolean));
        const finalImages = safeImages.length ? safeImages : ["/images/placeholder.jpg"];
        gallery.innerHTML = finalImages.map((src, index) => `
            <div class="aw-quick-view__slide">
                <img src="${escapeAttribute(src)}"
                     alt="${escapeAttribute(productName)} - ảnh ${index + 1}"
                     loading="${index === 0 ? "eager" : "lazy"}">
            </div>
        `).join("");
        gallery.parentElement.scrollTop = 0;
    }

    function uniqueImages(images) {
        return [...new Set((images || []).filter(Boolean))];
    }

    function setLoading(loading) {
        modal.classList.toggle("is-loading", loading);
    }

    function formatCurrency(value) {
        return new Intl.NumberFormat("vi-VN").format(Number(value) || 0) + "₫";
    }

    function escapeHtml(value) {
        const div = document.createElement("div");
        div.textContent = value || "";
        return div.innerHTML;
    }

    function escapeAttribute(value) {
        return String(value || "")
            .replaceAll("&", "&amp;")
            .replaceAll('"', "&quot;")
            .replaceAll("<", "&lt;")
            .replaceAll(">", "&gt;");
    }
});
