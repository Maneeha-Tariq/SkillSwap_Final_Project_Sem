// Show stored UTC times in the visitor's own time zone.
function localizeTimes(root) {
    root.querySelectorAll("time[data-local]").forEach(el => {
        const date = new Date(el.getAttribute("datetime"));
        if (!isNaN(date)) {
            el.textContent = date.toLocaleString(undefined, { dateStyle: "medium", timeStyle: "short" });
        }
    });
}

// Delegated so it also covers content that is replaced live.
document.addEventListener("submit", e => {
    const message = e.target.dataset.confirm;
    if (message && !confirm(message)) e.preventDefault();
});

document.addEventListener("DOMContentLoaded", () => {
    localizeTimes(document);

    // Re-open a modal that came back with validation errors.
    document.querySelectorAll('.modal[data-show-on-load="True"]').forEach(el =>
        bootstrap.Modal.getOrCreateInstance(el).show());
});
