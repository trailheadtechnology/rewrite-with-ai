// Shown while the page has lost the server. When it comes back, the page picks up where it was if it can, and reloads if not.
const box = document.getElementById("components-reconnect-modal");
box.addEventListener("components-reconnect-state-changed", e => {
    if (e.detail.state === "show") box.showModal();
    else if (e.detail.state === "hide") box.close();
    else if (e.detail.state === "rejected") location.reload();
});
document.getElementById("components-reconnect-button").addEventListener("click", () => location.reload());

// Enter in a box presses the first button on the page, or the one named by data-enter around the box, as in the old app
document.addEventListener("keydown", e => {
    const box = e.target;
    if (e.key !== "Enter" || box.tagName !== "INPUT" || box.closest("form")) return;
    const near = box.closest("[data-enter]");
    const button = near ? document.getElementById(near.dataset.enter) : box.closest("[data-seq]")?.querySelector("button:not(.link)");
    e.preventDefault();
    if (!button) return;
    box.blur(); // sends what was typed
    box.focus();
    button.click();
});

// Buttons with data-confirm ask first. If the answer is no, the click goes no further.
window.addEventListener("click", e => {
    const button = e.target.closest?.("[data-confirm]");
    if (button && !confirm(button.dataset.confirm)) e.stopImmediatePropagation();
}, true);
