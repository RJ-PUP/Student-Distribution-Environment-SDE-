// The inbox is the source of truth across reloads, missed checks and multiple tabs.
const config = document.currentScript.dataset;
const inbox = document.getElementById("inbox");
const notice = document.querySelector(".live-notice");
const badge = document.getElementById("noticeCount");
const desktop = document.getElementById("desktopAlerts");
const help = document.getElementById("alertHelp");
const title = document.title;
const preference = "sde.desktop." + config.user;
let lastId;
let dismissTimer;
let checking = false;

function desktopEnabled() {
    return window.Notification?.permission === "granted" && localStorage.getItem(preference) === "on";
}

function showPreference() {
    if (!desktop || !window.Notification || !window.isSecureContext) return;
    desktop.hidden = Notification.permission === "denied";
    desktop.textContent = desktopEnabled() ? "Turn off desktop alerts" : "Turn on desktop alerts";
    if (desktop.hidden) help.textContent = "Desktop alerts are blocked in your browser. In-app alerts still work.";
}

desktop?.addEventListener("click", async () => {
    if (desktopEnabled()) localStorage.removeItem(preference);
    else if (await Notification.requestPermission() === "granted") localStorage.setItem(preference, "on");
    showPreference();
});
showPreference();

notice.querySelector(".btn-close").addEventListener("click", () => notice.hidden = true);

function announce(item) {
    notice.querySelector("[name=id]").value = item.id;
    notice.hidden = false;
    notice.querySelector("strong").textContent = item.summary;
    clearTimeout(dismissTimer);
    dismissTimer = setTimeout(() => {
        if (!notice.contains(document.activeElement)) notice.hidden = true;
    }, 12000);

    if (document.hidden && desktopEnabled()) {
        // Only the generic summary leaves the page, even for anonymous conversations.
        try {
            const alert = new Notification("SDE", { body: item.summary, tag: "sde-" + item.id });
            alert.onclick = () => {
                window.focus();
                notice.querySelector("[name=id]").value = item.id;
                notice.querySelector("form").requestSubmit(notice.querySelector("[name=open]"));
                alert.close();
            };
        } catch { /* Some mobile browsers only support service worker notifications. */ }
    }
}

async function checkInbox() {
    if (checking) return;
    checking = true;
    try {
        const response = await fetch(config.live, { cache: "no-store", redirect: "error" });
        if (!response.ok) return;
        const item = await response.json();
        if (item.user !== config.user) return;
        badge.hidden = !item.count;
        badge.textContent = item.count;
        badge.setAttribute("aria-label", item.count + " unread notifications");
        document.title = item.count ? "(" + item.count + ") " + title : title;
        const isNew = lastId !== undefined && item.id > lastId;
        if (!item.count || item.id < lastId) notice.hidden = true;
        if (isNew) announce(item);
        lastId = Math.max(lastId ?? 0, item.id);

        if (inbox && (isNew || Number(inbox.dataset.count) !== item.count)) {
            const list = await fetch(inbox.dataset.url, { cache: "no-store", redirect: "error" });
            if (list.ok) {
                inbox.innerHTML = await list.text();
                inbox.dataset.count = item.count;
            }
        }
    } catch { /* Keep the existing page usable offline. Retry on the next check. */ }
    finally { checking = false; }
}

checkInbox();
setInterval(checkInbox, 4000);
document.addEventListener("visibilitychange", () => { if (!document.hidden) checkInbox(); });
