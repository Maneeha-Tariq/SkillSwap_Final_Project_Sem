(function () {
    if (typeof signalR === "undefined") return;

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/notificationHub")
        .withAutomaticReconnect()
        .build();

    let hideTimer;
    const latest = new WeakMap();

    // Re-downloads every live list on the current page (requests, notifications).
    function refreshLiveLists() {
        document.querySelectorAll("[data-live-url]").forEach(async container => {
            const version = (latest.get(container) || 0) + 1;
            latest.set(container, version);

            try {
                const response = await fetch(container.dataset.liveUrl, { cache: "no-store" });
                // Skip login redirects, errors and responses overtaken by a newer refresh.
                if (!response.ok || response.redirected) return;
                const html = await response.text();
                if (latest.get(container) !== version) return;

                container.classList.add("no-entry"); // do not replay entrance animations
                container.innerHTML = html;
                localizeTimes(container);
            } catch (error) {
                console.error("Live refresh failed:", error);
            }
        });
    }

    connection.on("ReceiveNotification", function (notification) {
        const badge = document.getElementById("unreadBadge");
        if (badge) {
            badge.textContent = notification.unreadCount;
            badge.classList.toggle("d-none", !notification.unreadCount);
        }

        refreshLiveLists();

        const toast = document.getElementById("signalRToast");
        if (!toast) return;

        toast.textContent = notification.message || "You have a new notification.";
        toast.href = notification.link || "/Notifications";
        toast.classList.remove("d-none");

        clearTimeout(hideTimer);
        hideTimer = setTimeout(() => toast.classList.add("d-none"), 6000);
    });

    // Catch up on anything sent while the connection was being (re)established.
    connection.onreconnected(refreshLiveLists);
    connection.start()
        .then(refreshLiveLists)
        .catch(error => console.error("SignalR connection failed:", error));
})();
