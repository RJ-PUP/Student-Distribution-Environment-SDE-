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

const firstSubject = document.getElementById("firstSubject");
firstSubject?.addEventListener("change", () => {
    const fields = document.getElementById("subjectFields");
    fields.disabled = fields.hidden = !firstSubject.checked;
});

document.querySelectorAll(".meeting-toggle input").forEach(box => {
    const fields = box.closest(".meeting-day").querySelector(".row");
    box.addEventListener("change", () => fields.hidden = !box.checked);
});

const joinDialog = document.querySelector('#joinDialog[data-open="true"]');
if (joinDialog) bootstrap.Modal.getOrCreateInstance(joinDialog).show();

document.querySelectorAll('input[type="password"]').forEach(input => {
    const wrap = document.createElement("div");
    wrap.className = "password-field";
    input.before(wrap);
    const button = document.createElement("button");
    button.type = "button";
    button.className = "password-toggle";
    button.setAttribute("aria-controls", input.id);
    const field = input.labels[0]?.textContent.trim().toLowerCase() ?? "password";
    button.setAttribute("aria-label", "Show " + field);
    button.innerHTML = '<svg width="21" height="21" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" aria-hidden="true"><path d="M2 12Q12 -3 22 12Q12 27 2 12Z"/><circle cx="12" cy="12" r="3"/><path class="slash" d="M3 3L21 21"/></svg>';
    button.addEventListener("click", () => {
        const show = input.type === "password";
        input.type = show ? "text" : "password";
        button.setAttribute("aria-label", (show ? "Hide " : "Show ") + field);
    });
    wrap.append(input, button);
});
