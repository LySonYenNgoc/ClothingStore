(function () {
    function setCardImages(card, swatch, commit) {
        const primaryImage = card.querySelector('.product-card__image--primary');
        const secondaryImage = card.querySelector('.product-card__image--secondary');
        const variantInput = card.querySelector('[data-card-variant-input]');

        if (primaryImage && swatch.dataset.primaryImage) {
            primaryImage.src = swatch.dataset.primaryImage;
        }

        if (secondaryImage) {
            secondaryImage.src = swatch.dataset.secondaryImage || swatch.dataset.primaryImage || secondaryImage.src;
        }

        if (commit && variantInput && swatch.dataset.variantId) {
            variantInput.value = swatch.dataset.variantId;
        }

        if (commit) {
            card.querySelectorAll('.product-card__color-swatch, .product-card__color').forEach(button => {
                button.classList.toggle('is-active', button === swatch);
                button.setAttribute('aria-pressed', String(button === swatch));
            });
        }
    }

    function initProductCards(root) {
        root.querySelectorAll('.product-card').forEach(card => {
            card.querySelectorAll('.product-card__color-swatch, .product-card__color').forEach(swatch => {
                swatch.setAttribute('aria-pressed', String(swatch.classList.contains('is-active')));
                swatch.addEventListener('mouseenter', () => setCardImages(card, swatch, false));
                swatch.addEventListener('focus', () => setCardImages(card, swatch, false));
                swatch.addEventListener('click', event => {
                    event.preventDefault();
                    setCardImages(card, swatch, true);
                });
            });
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', () => initProductCards(document));
    } else {
        initProductCards(document);
    }
})();
