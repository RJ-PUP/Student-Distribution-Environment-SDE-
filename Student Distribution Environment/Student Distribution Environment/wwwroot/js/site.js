const kind = document.querySelector("[data-post-kind]");
if (kind) {
    const groups = document.querySelectorAll("[data-post-fields]");
    const showKindFields = () => groups.forEach(group => {
        group.hidden = group.dataset.postFields !== kind.value;
        group.querySelectorAll("input").forEach(input => input.disabled = group.hidden);
    });
    kind.addEventListener("change", showKindFields);
    showKindFields();
}

const errorSummary = document.querySelector(".validation-summary-errors[tabindex]");
if (errorSummary) errorSummary.focus();

document.querySelectorAll("[data-copy]").forEach(button => {
    button.addEventListener("click", async () => {
        const code = document.getElementById(button.dataset.copy);
        try {
            await navigator.clipboard.writeText(code.textContent.trim());
            button.textContent = "Copied";
        } catch {
            const range = document.createRange();
            range.selectNodeContents(code);
            const selection = window.getSelection();
            selection.removeAllRanges();
            selection.addRange(range);
        }
    });
});

document.querySelectorAll("[data-search]").forEach(search => {
    const searchInput = search.querySelector("input") ?? document.querySelector(".topbar input");
    const emptyState = search.querySelector('[role="status"]');
    const list = document.getElementById(search.dataset.search);
    search.hidden = false;

    function filterList() {
        const query = searchInput.value.trim().toLowerCase();
        let visibleCount = 0;
        for (const card of list.children) {
            const matches = (card.textContent ?? "").toLowerCase().includes(query);
            card.hidden = !matches;
            if (matches) visibleCount++;
        }
        emptyState.hidden = query.length === 0 || visibleCount > 0;
    }

    searchInput.addEventListener("input", filterList);
    filterList();
});

const signOut = document.getElementById("signOutButton");
if (signOut && window.bootstrap) {
    signOut.type = "button";
    signOut.dataset.bsToggle = "modal";
    signOut.dataset.bsTarget = "#signOutDialog";
}

document.getElementById("joinDialog")?.addEventListener("shown.bs.modal", () => {
    document.getElementById("joinCode").focus();
});
