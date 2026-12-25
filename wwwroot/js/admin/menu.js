const $ = id => document.getElementById(id);
// ===== ICONS =====
const PATHS = {
    home: "M3 11l9-8 9 8M5 10v10h14V10",
    users: "M16 20v-2a4 4 0 00-4-4H6a4 4 0 00-4 4v2M9 10a4 4 0 100-8 4 4 0 000 8M22 20v-2a4 4 0 00-3-3.9M16 2.1a4 4 0 010 7.8",
    card: "M3 6h18v13H3zM3 10h18M7 15h4",
    box: "M21 8l-9-5-9 5v8l9 5 9-5zM3 8l9 5 9-5M12 13v8",
    wifi: "M2 9a15 15 0 0120 0M5 13a10 10 0 0114 0M8.5 16.5a5 5 0 017 0M12 20h.01",
    chat: "M21 12a8 8 0 01-8 8H4l2-3a8 8 0 1115-5zM12 8v4M12 15h.01",
    chart: "M4 20V10M10 20V4M16 20v-7M22 20H2",
    shield: "M12 3l8 3v6c0 5-3.5 8-8 9-4.5-1-8-4-8-9V6z",
    menu: "M4 6h16M4 12h16M4 18h16",
    back: "M19 12H5M12 19l-7-7 7-7"
};
document.querySelectorAll("[data-i]").forEach(el => el.insertAdjacentHTML("afterbegin",
    `<svg class="i" viewBox="0 0 24 24" aria-hidden="true"><path d="${PATHS[el.dataset.i]}"/></svg>`));

// ===== MENU (phones) =====
const closeMenu = () => { $("side").classList.remove("on"); $("scrim").classList.remove("on"); };
$("menu").onclick = () => { $("side").classList.add("on"); $("scrim").classList.add("on"); };
$("scrim").onclick = closeMenu;
document.addEventListener("keydown", e => { if (e.key === "Escape") closeMenu(); });

