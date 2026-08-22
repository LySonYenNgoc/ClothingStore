document.addEventListener("DOMContentLoaded", function () {
    const cartBadge = document.getElementById("cart-badge");
    const drawer = document.getElementById("cartDrawer") || document.getElementById("cart-drawer");
    const overlay = document.getElementById("cartOverlay") || document.getElementById("cart-drawer-overlay");
    const openButton = document.getElementById("cart-drawer-button");
    const closeButton = document.getElementById("cart-drawer-close");
    const drawerItems = document.getElementById("cartDrawerItems") || document.getElementById("cart-drawer-items");
    const drawerSubtotal = document.getElementById("cartDrawerSubtotal") || document.getElementById("cart-drawer-subtotal");

    console.log("Cart drawer script loaded");

    openButton?.addEventListener("click", event => {
        event.preventDefault();
        openDrawer();
    });

    closeButton?.addEventListener("click", closeDrawer);
    overlay?.addEventListener("click", closeDrawer);

    document.addEventListener("keydown", event => {
        if (event.key === "Escape") {
            closeDrawer();
        }
    });

    document.addEventListener("submit", async function (event) {
        const form = event.target.closest("form.ajax-add-to-cart, form.js-add-to-cart-form, #quick-view-cart-form");
        if (!form) return;

        const action = new URL(form.action, window.location.origin).pathname.toLowerCase();
        if (!action.endsWith("/cart/add")) return;

        event.preventDefault();

        const variantInput = form.querySelector('[name="VariantID"]');
        const quantityInput = form.querySelector('[name="Quantity"]');
        const variantId = Number(variantInput?.value || form.dataset.variantId || 0);
        const productId = form.dataset.productId || form.closest("[data-product-id]")?.dataset.productId || "";
        const quantity = Number(quantityInput?.value || form.dataset.quantity || 1);

        console.log("Add to cart plus clicked", productId, variantId);

        if (!variantId || variantId <= 0) {
            alert("Vui lòng chọn màu và kích thước trước khi thêm vào giỏ hàng.");
            return;
        }

        if (!quantity || quantity <= 0) {
            alert("Số lượng sản phẩm không hợp lệ.");
            return;
        }

        const submitButton = event.submitter || form.querySelector('button[type="submit"]');
        setButtonLoading(submitButton, true);

        try {
            const response = await fetch(form.action, {
                method: "POST",
                body: new FormData(form),
                headers: {
                    "X-Requested-With": "XMLHttpRequest",
                    "Accept": "application/json"
                }
            });

            const result = await readJsonResponse(response);
            if (!response.ok || !result.success) {
                throw new Error(result.message || "Không thể thêm sản phẩm vào giỏ hàng.");
            }

            updateCart(result);
            closeQuickView();
            openDrawer();
        } catch (error) {
            console.error("Error adding to cart:", error);
            alert(error.message || "Đã có lỗi xảy ra. Vui lòng thử lại.");
        } finally {
            setButtonLoading(submitButton, false);
        }
    });

    drawerItems?.addEventListener("submit", async function (event) {
        const form = event.target.closest(".aw-cart-drawer__remove-form, .aw-cart-drawer__quantity-form");
        if (!form) return;

        event.preventDefault();
        const button = event.submitter || form.querySelector('button[type="submit"]');
        if (button) button.disabled = true;

        try {
            const response = await fetch(form.action, {
                method: "POST",
                body: new FormData(form),
                headers: {
                    "X-Requested-With": "XMLHttpRequest",
                    "Accept": "application/json"
                }
            });
            const result = await readJsonResponse(response);
            if (!response.ok || !result.success) {
                throw new Error(result.message || "Không thể cập nhật giỏ hàng.");
            }
            updateCart(result);
        } catch (error) {
            console.error("Error updating cart:", error);
            alert(error.message || "Không thể cập nhật giỏ hàng.");
            if (button) button.disabled = false;
        }
    });

    function openDrawer() {
        if (!drawer || !overlay) return;
        drawer.classList.add("is-open");
        overlay.classList.add("is-open");
        drawer.setAttribute("aria-hidden", "false");
        overlay.setAttribute("aria-hidden", "false");
        document.body.classList.add("aw-cart-drawer-open");
    }

    function closeDrawer() {
        drawer?.classList.remove("is-open");
        overlay?.classList.remove("is-open");
        drawer?.setAttribute("aria-hidden", "true");
        overlay?.setAttribute("aria-hidden", "true");
        document.body.classList.remove("aw-cart-drawer-open");
    }

    function closeQuickView() {
        document.getElementById("quick-view-modal")?.classList.remove("is-open");
        document.body.classList.remove("aw-quick-view-open");
    }

    function updateCart(cart) {
        updateCartBadge(Number(cart.totalItems || cart.cartCount || 0));

        if (drawerSubtotal) {
            drawerSubtotal.textContent = formatCurrency(cart.subTotal || 0);
        }

        if (!drawerItems) return;

        const items = cart.items || [];
        if (!items.length) {
            drawerItems.innerHTML = '<p class="aw-cart-drawer__empty">Giỏ hàng của bạn đang trống.</p>';
            return;
        }

        drawerItems.innerHTML = items.map(renderCartItem).join("");
    }

    function renderCartItem(item) {
        const quantity = Number(item.quantity || 1);
        const maxQuantity = Math.max(quantity, Number(item.availableStock || quantity));
        const lineTotal = Number(item.lineTotal || (Number(item.unitPrice || 0) * quantity));
        const productName = item.productName || "Sản phẩm";
        const productId = item.productID || item.productId || "";
        const cartItemId = item.cartItemID || item.cartItemId || "";
        const detailUrl = productId ? `/Home/Details/${productId}` : "/Cart";
        const variantText = [item.colorName, item.sizeCode].filter(Boolean).join(" · ");

        return `
            <article class="aw-cart-drawer__item cart__item" data-cart-item-id="${escapeAttribute(cartItemId)}">
                <a class="aw-cart-drawer__image cart__image" href="${detailUrl}">
                    <img src="${escapeAttribute(item.thumbnailUrl || "/images/placeholder.jpg")}" alt="${escapeAttribute(productName)}">
                </a>
                <div class="aw-cart-drawer__item-title cart__item-title">
                    <a class="cart__item-name" href="${detailUrl}">${escapeHtml(productName)}</a>
                    ${variantText ? `<p>${escapeHtml(variantText)}</p>` : ""}
                    <form action="/Cart/Update" method="post" class="aw-cart-drawer__quantity-form cart__item-quantity">
                        ${getAntiForgeryInput()}
                        <input type="hidden" name="cartItemId" value="${escapeAttribute(cartItemId)}">
                        <button type="submit" name="quantity" value="${Math.max(0, quantity - 1)}" aria-label="Giảm số lượng">-</button>
                        <input type="text" value="${quantity}" readonly aria-label="Số lượng">
                        <button type="submit" name="quantity" value="${Math.min(maxQuantity, quantity + 1)}" aria-label="Tăng số lượng">+</button>
                    </form>
                </div>
                <div class="aw-cart-drawer__item-price cart__item-price">
                    ${item.hasDiscount ? `<small>${formatCurrency(item.originalPrice)}</small>` : ""}
                    <span>${formatCurrency(lineTotal)}</span>
                </div>
                <form action="/Cart/Remove" method="post" class="aw-cart-drawer__remove-form">
                    ${getAntiForgeryInput()}
                    <input type="hidden" name="cartItemId" value="${escapeAttribute(cartItemId)}">
                    <button type="submit" aria-label="Xóa ${escapeAttribute(productName)}">×</button>
                </form>
            </article>
        `;
    }

    function updateCartBadge(count) {
        if (!cartBadge) return;
        cartBadge.textContent = count;
        cartBadge.classList.toggle("hidden", count <= 0);
        cartBadge.style.display = count > 0 ? "grid" : "none";
    }

    function setButtonLoading(button, loading) {
        if (!button) return;
        if (loading) {
            button.disabled = true;
            button.dataset.originalHtml = button.innerHTML;
            button.innerHTML = button.classList.contains("product-card__cart-button")
                ? '<span aria-hidden="true">...</span>'
                : "<span>Đang thêm...</span>";
        } else {
            button.disabled = false;
            button.innerHTML = button.dataset.originalHtml || "<span>Thêm vào giỏ</span>";
        }
    }

    function getAntiForgeryInput() {
        const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
        return token
            ? `<input type="hidden" name="__RequestVerificationToken" value="${escapeAttribute(token)}">`
            : "";
    }

    async function readJsonResponse(response) {
        const text = await response.text();
        if (!text) return {};
        try {
            return JSON.parse(text);
        } catch {
            throw new Error("Phản hồi giỏ hàng không hợp lệ.");
        }
    }

    function formatCurrency(value) {
        return new Intl.NumberFormat("vi-VN").format(Number(value) || 0) + "₫";
    }

    function escapeHtml(value) {
        const element = document.createElement("div");
        element.textContent = value || "";
        return element.innerHTML;
    }

    function escapeAttribute(value) {
        return String(value || "")
            .replaceAll("&", "&amp;")
            .replaceAll('"', "&quot;")
            .replaceAll("<", "&lt;")
            .replaceAll(">", "&gt;");
    }
});
