// Shared scripts for non-store pages. Storefront cart behavior lives in fly-to-cart.js.
document.addEventListener("DOMContentLoaded", function () {
    if (document.body?.classList.contains("aw-store")) {
        return;
    }

    const ajaxForms = document.querySelectorAll(".ajax-add-to-cart");

    ajaxForms.forEach(form => {
        form.addEventListener("submit", function (event) {
            event.preventDefault();
            event.stopPropagation();

            const submitBtn = this.querySelector('button[type="submit"]');
            const originalText = submitBtn?.innerHTML ?? "";
            if (submitBtn) {
                submitBtn.innerHTML = "Đang thêm...";
                submitBtn.disabled = true;
            }

            const formData = new FormData(this);
            fetch(this.action, {
                method: this.method,
                body: formData,
                headers: {
                    "X-Requested-With": "XMLHttpRequest",
                    "Accept": "application/json"
                }
            })
                .then(res => res.json())
                .then(data => {
                    if (data.success) {
                        if (submitBtn) submitBtn.innerHTML = "Đã thêm!";
                        const badge = document.getElementById("cart-badge");
                        if (badge) {
                            badge.textContent = data.totalItems;
                            badge.classList.remove("hidden");
                            badge.classList.add("scale-125");
                            setTimeout(() => badge.classList.remove("scale-125"), 300);
                        }
                        setTimeout(() => {
                            if (!submitBtn) return;
                            submitBtn.innerHTML = originalText;
                            submitBtn.disabled = false;
                        }, 2000);
                    } else {
                        alert(data.message || "Có lỗi xảy ra!");
                        if (submitBtn) {
                            submitBtn.innerHTML = originalText;
                            submitBtn.disabled = false;
                        }
                    }
                })
                .catch(err => {
                    console.error(err);
                    alert("Lỗi kết nối mạng!");
                    if (submitBtn) {
                        submitBtn.innerHTML = originalText;
                        submitBtn.disabled = false;
                    }
                });
        });
    });
});
