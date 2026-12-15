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
