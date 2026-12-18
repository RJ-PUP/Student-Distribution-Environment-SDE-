// Apply saved preferences before the first paint.
for (const [id, attribute, fallback] of [
    ["theme", "data-bs-theme", "light"],
    ["textSize", "data-size", "medium"]
]) {
    const root = document.documentElement;
    let value = fallback;
    try { value = localStorage.getItem(id) || fallback; } catch { /* Private browsing */ }
    root.setAttribute(attribute, value);
    document.addEventListener("DOMContentLoaded", () => {
        const select = document.getElementById(id);
        if (!select) return;
        select.value = value;
        select.addEventListener("change", () => {
            root.setAttribute(attribute, select.value);
            try { localStorage.setItem(id, select.value); } catch { /* Current page only */ }
        });
    });
}
