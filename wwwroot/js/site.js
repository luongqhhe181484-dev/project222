// Tương tác giao diện dùng chung cho SellerHub - Seller Center
document.addEventListener("DOMContentLoaded", () => {
    const dropdowns = document.querySelectorAll("[data-dropdown]");

    const closeAllDropdowns = (exceptDropdown = null) => {
        dropdowns.forEach((dropdown) => {
            if (dropdown !== exceptDropdown) {
                dropdown.classList.remove("is-open");
                const trigger = dropdown.querySelector("[data-dropdown-trigger]");
                if (trigger) {
                    trigger.setAttribute("aria-expanded", "false");
                }
            }
        });
    };

    dropdowns.forEach((dropdown) => {
        const trigger = dropdown.querySelector("[data-dropdown-trigger]");
        if (!trigger) return;

        trigger.addEventListener("click", (event) => {
            event.stopPropagation();
            const willOpen = !dropdown.classList.contains("is-open");
            closeAllDropdowns(dropdown);
            dropdown.classList.toggle("is-open", willOpen);
            trigger.setAttribute("aria-expanded", String(willOpen));
        });
    });

    document.addEventListener("click", () => closeAllDropdowns());
    document.addEventListener("keydown", (event) => {
        if (event.key === "Escape") {
            closeAllDropdowns();
        }
    });

    // Đóng thông báo TempData thủ công hoặc tự động sau 5 giây
    document.querySelectorAll("[data-alert-close]").forEach((btn) => {
        btn.addEventListener("click", () => {
            btn.closest(".alert")?.remove();
        });
    });

    document.querySelectorAll("[data-auto-dismiss]").forEach((alertEl) => {
        setTimeout(() => {
            alertEl.remove();
        }, 5000);
    });
});
