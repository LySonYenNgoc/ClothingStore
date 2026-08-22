document.addEventListener("DOMContentLoaded", function () {
    const cartBadge = document.getElementById("cart-badge");
    const drawer = document.getElementById("cart-drawer");
    const overlay = document.getElementById("cart-drawer-overlay");
    const openButton = document.getElementById("cart-drawer-button");
    const closeButton = document.getElementById("cart-drawer-close");
    const drawerItems = document.getElementById("cart-drawer-items");
    const drawerSubtotal = document.getElementById("cart-drawer-subtotal");

    openButton?.addEventListener("click", openDrawer);
    closeButton?.addEventListener("click", closeDrawer);
    overlay?.addEventListener("click", closeDrawer);
    document.addEventListener("keydown", event => {
        if (event.key === "Escape") closeDrawer();
    });

    document.addEventListener("submit", async function (event) {
        const form = event.target.closest("form[action='/Cart/Add']");
        if (!form) return;

        event.preventDefault();
        const submitButton = form.querySelector("button[type='submit']");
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

            const result = await response.json();
            if (!response.ok || !result.success) {
                throw new Error(result.message || "Không thể thêm sản phẩm vào giỏ.");
            }

            updateCart(result);
            document.getElementById("quick-view-modal")?.classList.remove("is-open");
            document.body.classList.remove("aw-quick-view-open");
            openDrawer();
        } catch (error) {
            console.error("Error adding to cart:", error);
            alert(error.message || "Đã có lỗi xảy ra. Vui lòng thử lại.");
        } finally {
            setButtonLoading(submitButton, false);
        }
    });

    drawerItems?.addEventListener("submit", async function (event) {
        const form = event.target.closest(".aw-cart-drawer__remove-form");
        if (!form) return;

        event.preventDefault();
        const button = form.querySelector("button[type='submit']");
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
            const result = await response.json();
            if (!response.ok || !result.success) throw new Error("Không thể xóa sản phẩm.");
            updateCart(result);
        } catch (error) {
            console.error("Error removing cart item:", error);
            alert(error.message || "Không thể xóa sản phẩm.");
            if (button) button.disabled = false;
        }
    });

    function openDrawer() {
        drawer?.classList.add("is-open");
        overlay?.classList.add("is-open");
        drawer?.setAttribute("aria-hidden", "false");
        overlay?.setAttribute("aria-hidden", "false");
        document.body.classList.add("aw-cart-drawer-open");
    }

    function closeDrawer() {
        drawer?.classList.remove("is-open");
        overlay?.classList.remove("is-open");
        drawer?.setAttribute("aria-hidden", "true");
        overlay?.setAttribute("aria-hidden", "true");
        document.body.classList.remove("aw-cart-drawer-open");
    }

    function updateCart(cart) {
        updateCartBadge(cart.totalItems || 0);
        if (drawerSubtotal) {
            drawerSubtotal.textContent = formatCurrency(cart.subTotal || 0);
        }
        if (!drawerItems) return;

        const items = cart.items || [];
        if (!items.length) {
            drawerItems.innerHTML = '<p class="aw-cart-drawer__empty">Giỏ hàng của bạn đang trống.</p>';
            return;
        }

        drawerItems.innerHTML = items.map(item => `
            <article class="aw-cart-drawer__item" data-cart-item-id="${item.cartItemID}">
                <img src="${escapeAttribute(item.thumbnailUrl || "/images/placeholder.jpg")}" alt="${escapeAttribute(item.productName)}">
                <div>
                    <h3>${escapeHtml(item.productName)}</h3>
                    <p>${escapeHtml(item.colorName)} · ${escapeHtml(item.sizeCode)}</p>
                    <p>${item.quantity} × ${formatCurrency(item.unitPrice)}</p>
                </div>
                <form action="/Cart/Remove" method="post" class="aw-cart-drawer__remove-form">
                    ${getAntiForgeryInput()}
                    <input type="hidden" name="cartItemId" value="${item.cartItemID}">
                    <button type="submit" aria-label="Xóa ${escapeAttribute(item.productName)}">×</button>
                </form>
            </article>
        `).join("");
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
                ? "<span aria-hidden=\"true\">…</span>"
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
