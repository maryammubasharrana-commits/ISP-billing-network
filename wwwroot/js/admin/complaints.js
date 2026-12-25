// ===== DATA: [ticket, customer, issue, status] =====
    let tickets = [
    [318, "Usman Tariq", "No connection", "Open"],
    [317, "Sana Khan", "Slow speed in evening", "Open"],
    [316, "Ayesha Khan", "Frequent disconnects", "Open"],
    [315, "Ali Raza", "Router not working", "Open"],
    [314, "Hina Malik", "Wrong bill amount", "Open"],
    [313, "Bilal Ahmed", "Fiber cable damaged", "Open"],
    [312, "Usman Tariq", "Slow speed in evening", "Open"],
    [311, "Sana Khan", "Frequent disconnects", "Open"],
    [310, "Ayesha Khan", "Router not working", "Open"],
    [309, "Ali Raza", "Wrong bill amount", "Open"],
    [308, "Hina Malik", "Fiber cable damaged", "Open"],
    [307, "Bilal Ahmed", "No connection", "Open"],
    [306, "Usman Tariq", "Frequent disconnects", "Open"],
    [305, "Sana Khan", "Router not working", "Open"],
    [304, "Ayesha Khan", "Wrong bill amount", "Resolved"],
    [303, "Ali Raza", "Fiber cable damaged", "Resolved"],
    [302, "Hina Malik", "No connection", "Resolved"],
    [301, "Bilal Ahmed", "Slow speed in evening", "Resolved"],
    [300, "Usman Tariq", "Router not working", "Resolved"],
    [299, "Sana Khan", "Wrong bill amount", "Resolved"]
    ];

    // ===== ICONS =====
    const PATHS = {
            home:   "M3 11l9-8 9 8M5 10v10h14V10",
            users:  "M16 20v-2a4 4 0 00-4-4H6a4 4 0 00-4 4v2M9 10a4 4 0 100-8 4 4 0 000 8M22 20v-2a4 4 0 00-3-3.9M16 2.1a4 4 0 010 7.8",
            card:   "M3 6h18v13H3zM3 10h18M7 15h4",
            box:    "M21 8l-9-5-9 5v8l9 5 9-5zM3 8l9 5 9-5M12 13v8",
            wifi:   "M2 9a15 15 0 0120 0M5 13a10 10 0 0114 0M8.5 16.5a5 5 0 017 0M12 20h.01",
            chat:   "M21 12a8 8 0 01-8 8H4l2-3a8 8 0 1115-5zM12 8v4M12 15h.01",
            chart:  "M4 20V10M10 20V4M16 20v-7M22 20H2",
            shield: "M12 3l8 3v6c0 5-3.5 8-8 9-4.5-1-8-4-8-9V6z",
            menu:   "M4 6h16M4 12h16M4 18h16",
            search: "M11 19a8 8 0 100-16 8 8 0 000 16M21 21l-4-4",
            back:   "M19 12H5M12 19l-7-7 7-7"
        };

    document.querySelectorAll("[data-i]").forEach(el => el.insertAdjacentHTML("afterbegin",
        `<svg class="i" viewBox="0 0 24 24" aria-hidden="true"><path d="${PATHS[el.dataset.i]}"/></svg>`));

    // ===== TABLE =====
    const $ = id => document.getElementById(id);
    const esc = text => String(text).replace(/[&<>"]/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[c]));
    const tag = value => `<span class="tag ${value}">${value}</span>`;

    function shown() {
        const text = $("q").value.toLowerCase();
        const status = $("status").value;
        return tickets.filter(t => (!status || t[3] === status) && t.join(" ").toLowerCase().includes(text));
    }

    function draw() {
        const open = tickets.filter(t => t[3] === "Open");
        $("cOpen").textContent = open.length;
        $("cDone").textContent = tickets.length - open.length;
        $("cAll").textContent = tickets.length;

        $("list").innerHTML = shown().map(t =>
            `<div class="ticket">
                <div class="meta"><b>#${t[0]} · ${esc(t[1])}</b>${tag(t[3])}</div>
                <p>${esc(t[2])}</p>
                <button class="btn" data-id="${t[0]}">${t[3] === "Open" ? "Resolve" : "Reopen"}</button>
            </div>`
        ).join("") || `<p>No matching tickets.</p>`;
    }

    // ===== ACTIONS =====
    $("q").oninput = draw;
    $("status").onchange = draw;

    $("list").onclick = event => {
        const button = event.target.closest("[data-id]");
        if (!button) return;
        const ticket = tickets.find(t => t[0] === +button.dataset.id);
        ticket[3] = ticket[3] === "Open" ? "Resolved" : "Open";
        draw();
    };

    // ===== EXPORT AND MENU =====
    $("csv").onclick = () => {
        const cell = v => `"${String(v).replace(/^[=+\-@]/, "'$&").replace(/"/g, '""')}"`;
        const rows = [["Ticket", "Customer", "Issue", "Status"], ...shown()];
        const link = document.createElement("a");
        link.href = "data:text/csv;charset=utf-8," + encodeURIComponent(rows.map(r => r.map(cell).join(",")).join("\n"));
        link.download = "complaints.csv";
        link.click();
    };

    const menu = on => {
        $("side").classList.toggle("on", on);
        $("scrim").classList.toggle("on", on);
    };

    $("menu").onclick = () => menu(true);
    $("scrim").onclick = () => menu(false);

    draw();
