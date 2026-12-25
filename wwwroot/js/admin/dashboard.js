// ================= HELPERS =================

    const $ = id => document.getElementById(id);

    const esc = text => String(text).replace(/[&<>"]/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[c]));

    const fmt = n => Math.round(+n || 0).toLocaleString("en-US");

    const change = c => (c < 0 ? "▼ " : "▲ ") + Math.abs(c) + "%";

    const money = n => n >= 1e6 ? "Rs. " + (n / 1e6).toFixed(2) + "M" : "Rs. " + fmt(n);

    function toast(message) {
        const box = $("toast");
        box.textContent = message;
        box.classList.add("on");
        clearTimeout(box.timer);
        box.timer = setTimeout(() => box.classList.remove("on"), 1600);
    }


    // ================= ICONS =================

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

    const icon = name => `<svg class="i" viewBox="0 0 24 24" aria-hidden="true"><path d="${PATHS[name]}"/></svg>`;

    $("menu").innerHTML = icon("menu");
    $("sicon").innerHTML = icon("search");
    $("back").innerHTML = icon("back") + '<span class="hide">Back</span>';


    // ================= DATABASE SETTINGS =================
    //
    // Connect your database in ONE of two ways:
    //   1) Make your server answer GET /api/data with JSON:
    //      { dashboard:{...}, packages:[{name, speedMbps, price, subscribers}], tables:{ billing:[[header],[row]], ... } }
    //   2) Call NetFlow.update(thatSameObject) at any time.
    // Anything you leave out keeps its sample value below.

    const SIGNUP_URL = "/";   // page the Back button opens when there is nothing left to go back to
    const NF_API = "/api/data";         // endpoint that returns the JSON above
    const NF_REFRESH = 0;               // seconds between reloads, 0 = load once


    // ================= SAMPLE DATA =================

    // Dashboard numbers
    const DASH = {
        monthLabel: "", revenue: { value: 0, change: 0 }, activeChange: 0,
        pendingBills: { value: 0, change: 0 }, openComplaints: { value: 0, change: 0 }, collectionRate: 0,
        subscribers: { total: 0, active: 0, suspended: 0, disconnected: 0, change: 0 },
        months: [], billed: [], collected: []
    };

    // Adds the icon to each sidebar item
    document.querySelectorAll("[data-i]").forEach(el => el.insertAdjacentHTML("afterbegin", icon(el.dataset.i)));


    // ================= TABLES =================

    const TAGS = /^(Paid|Unpaid|Due|Overdue|New|Active|Suspended|Online|Busy|Down|Open|Resolved|High|Medium|Low)$/;

    function table(rows) {
        const head = rows[0].map(cell => `<th>${cell}</th>`).join("");

        const body = rows.slice(1).map(row =>
            `<tr>${row.map(cell => `<td>${TAGS.test(cell) ? `<span class="tag ${cell}">${cell}</span>` : cell}</td>`).join("")}</tr>`
        ).join("") || `<tr><td colspan="5">No matching records.</td></tr>`;

        return `<table><thead><tr>${head}</tr></thead><tbody>${body}</tbody></table>`;
    }

    // Draws every table, filtered by the search box
    function renderTables() {
        const text = $("q").value.toLowerCase();
        const filter = rows => rows.filter((row, i) => !i || row.join(" ").toLowerCase().includes(text));

        $("recent").innerHTML = table(filter(D.billing).slice(0, 5));
    }


    // ================= DASHBOARD: SUMMARY BLOCKS =================

    function drawKpis() {
        const S = DASH.subscribers;

        // [label, icon, value, change, note, bad when rising, page, search text]
        const blocks = [
            ["Monthly revenue", "card", money(DASH.revenue.value), DASH.revenue.change, "billed in " + esc(DASH.monthLabel), 0, "billing", ""],
            ["Active lines", "wifi", fmt(S.active), DASH.activeChange, "of " + fmt(S.total) + " subscribers", 0, "customers", "Active"],
            ["Pending bills", "chart", fmt(DASH.pendingBills.value), DASH.pendingBills.change, "need follow-up", 1, "billing", "due"],
            ["Open complaints", "chat", fmt(DASH.openComplaints.value), DASH.openComplaints.change, "not resolved yet", 0, "complaints", "Open"]
        ];

        $("kpis").innerHTML = blocks.map(b =>
            `<div class="card k" data-v="${b[6]}" data-q="${b[7]}" tabindex="0" role="button" title="Open ${b[6]}">` +
                `<small>${b[0]}<b>${icon(b[1])}</b></small>` +
                `<strong>${b[2]}</strong>` +
                `<p><em class="${b[5] ? "bad" : ""}">${change(b[3])}</em>${b[4]}</p>` +
            `</div>`
        ).join("");
    }

    function drawStatus() {
        const S = DASH.subscribers;
        const total = S.total || 1;
        const share = n => (n / total * 100).toFixed(1);

        $("status").innerHTML = `
            <h3>Subscriber status</h3>
            <span class="sub">Total subscribers</span>
            <div class="big">${fmt(S.total)}</div>
            <span class="sub">${change(S.change)} compared with last month</span>
            <div class="split">
                <i data-v="customers" data-q="Active" title="Active ${share(S.active)}%" style="width:${share(S.active)}%;background:var(--hi)"></i>
                <i data-v="customers" data-q="Suspended" title="Suspended ${share(S.suspended)}%" style="width:${share(S.suspended)}%;background:#3DDC84"></i>
                <i data-v="customers" data-q="Disconnected" title="Disconnected ${share(S.disconnected)}%" style="width:${share(S.disconnected)}%;background:#FF5A52"></i>
            </div>
            <div class="row" data-v="customers" data-q="Active" tabindex="0" role="button"><span><i class="dot" style="background:var(--hi)"></i>Active</span><b>${fmt(S.active)}</b></div>
            <div class="row" data-v="customers" data-q="Suspended" tabindex="0" role="button"><span><i class="dot" style="background:#3DDC84"></i>Suspended</span><b>${fmt(S.suspended)}</b></div>
            <div class="row" data-v="customers" data-q="Disconnected" tabindex="0" role="button"><span><i class="dot" style="background:#FF5A52"></i>Disconnected</span><b>${fmt(S.disconnected)}</b></div>
            <div class="row" data-v="reports" tabindex="0" role="button"><span>Collection rate</span><b>${DASH.collectionRate}%</b></div>`;
    }


    // ================= DASHBOARD: REVENUE GRAPH =================

    const SHOW = { billed: true, collected: true };

    // Rounds a number up to 1, 2, 5 or 10 times a power of ten (clean axis steps)
    function niceStep(value) {
        const power = Math.pow(10, Math.floor(Math.log10(value)));
        const part = value / power;
        return (part <= 1 ? 1 : part <= 2 ? 2 : part <= 5 ? 5 : 10) * power;
    }

    function drawRevenue() {
        const months = DASH.months;
        const billed = DASH.billed.map(Number);
        const collected = DASH.collected.map(Number);
        const count = Math.min(months.length, billed.length, collected.length);
        const svg = $("line");
        const tip = $("tip");

        tip.hidden = true;

        if (!count) {
            svg.innerHTML = '<text x="300" y="120" text-anchor="middle">No revenue data yet</text>';
            return;
        }

        // Scale
        const max = Math.max(...billed.slice(0, count), ...collected.slice(0, count), 0.1);
        const step = niceStep(max / 5);
        const top = Math.ceil(max / step - 1e-9) * step;
        const x = i => count > 1 ? 38 + i * (550 / (count - 1)) : 313;
        const y = value => 205 - value / top * 190;
        const line = list => list.slice(0, count).map((v, i) => (i ? "L" : "M") + x(i).toFixed(1) + " " + y(v).toFixed(1)).join("");

        // Grid lines and left labels
        let grid = "";
        for (let k = 0; k * step <= top + 1e-9; k++) {
            const value = k * step;
            grid += `<line x1="30" x2="596" y1="${y(value).toFixed(1)}" y2="${y(value).toFixed(1)}" style="stroke:var(--line)"/>` +
                    `<text x="0" y="${(y(value) + 3).toFixed(1)}">${+value.toFixed(2)}</text>`;
        }

        // Lines
        const billedLine = !SHOW.billed ? "" :
            `<path d="${line(billed)}L${x(count - 1).toFixed(1)} 205L${x(0).toFixed(1)} 205Z" fill="url(#fade)"/>` +
            `<path d="${line(billed)}" fill="none" style="stroke:var(--c1);stroke-width:2.5"/>`;

        const collectedLine = !SHOW.collected ? "" :
            `<path d="${line(collected)}" fill="none" style="stroke:var(--c2);stroke-width:2.5;stroke-dasharray:6 4"/>`;

        // Month labels and dots
        const every = Math.ceil(count / 12);
        const points = months.slice(0, count).map((month, i) =>
            (i % every ? "" : `<text x="${x(i).toFixed(1)}" y="226" text-anchor="middle">${esc(month.slice(0, 3))}</text>`) +
            (SHOW.billed ? `<circle cx="${x(i).toFixed(1)}" cy="${y(billed[i]).toFixed(1)}" r="3.5" style="fill:var(--card);stroke:var(--c1);stroke-width:2"/>` : "") +
            (SHOW.collected ? `<circle cx="${x(i).toFixed(1)}" cy="${y(collected[i]).toFixed(1)}" r="3.5" style="fill:var(--card);stroke:var(--c2);stroke-width:2"/>` : "")
        ).join("");

        svg.innerHTML =
            `<defs><linearGradient id="fade" x1="0" y1="0" x2="0" y2="1"><stop offset="0" style="stop-color:var(--c1);stop-opacity:.2"/><stop offset="1" style="stop-color:var(--c1);stop-opacity:0"/></linearGradient></defs>` +
            grid + billedLine + collectedLine + points +
            `<line id="guide" y1="10" y2="205" style="stroke:var(--c2);stroke-dasharray:3 3" visibility="hidden"/>`;

        // Hover / touch tooltip
        const guide = $("guide");

        function monthAt(event) {
            const box = svg.getBoundingClientRect();
            const px = (event.clientX - box.left) / box.width * 600;
            return count > 1 ? Math.max(0, Math.min(count - 1, Math.round((px - 38) / (550 / (count - 1))))) : 0;
        }

        svg.onpointermove = svg.onpointerdown = event => {
            const i = monthAt(event);
            const rate = billed[i] ? Math.round(collected[i] / billed[i] * 100) : 0;

            guide.setAttribute("x1", x(i));
            guide.setAttribute("x2", x(i));
            guide.setAttribute("visibility", "visible");

            tip.innerHTML = `<b>${esc(months[i])}</b>` +
                (SHOW.billed ? `Billed: Rs. ${billed[i]}K<br>` : "") +
                (SHOW.collected ? `Collected: Rs. ${collected[i]}K<br>` : "") +
                (SHOW.billed && SHOW.collected ? `Collection: ${rate}%` : "");

            tip.style.left = Math.min(Math.max(x(i) / 600 * 100, 14), 86) + "%";
            tip.hidden = false;
        };

        svg.onpointerleave = () => {
            guide.setAttribute("visibility", "hidden");
            tip.hidden = true;
        };

        svg.onclick = () => openView("billing");
    }

    // Billed / Collected legend buttons
    function toggleSeries(button) {
        const key = button.dataset.s;

        SHOW[key] = !SHOW[key];

        // never hide both lines
        if (!SHOW.billed && !SHOW.collected) {
            SHOW[key === "billed" ? "collected" : "billed"] = true;
        }

        document.querySelectorAll(".lgb").forEach(b => b.setAttribute("aria-pressed", SHOW[b.dataset.s]));
        drawRevenue();
    }


    // ================= DASHBOARD: PIE GRAPH =================

    const PIE_COLORS = ["var(--c1)", "var(--acc)", "#8E96A5", "#F7B267", "#C96A12", "#5B6478"];

    function drawPie() {
        const total = PK.reduce((sum, p) => sum + (+p[3] || 0), 0);
        const radius = 70;
        const circle = 2 * Math.PI * radius;
        let used = 0;

        $("pieSub").textContent = total ? "Share of " + fmt(total) + " subscribers per plan" : "";

        if (!total) {
            $("pie").innerHTML = '<text x="100" y="104" text-anchor="middle" style="fill:var(--sub);font-size:13px">No package data yet</text>';
            $("pielg").innerHTML = "";
            return;
        }

        // Slices and centre text
        $("pie").innerHTML = PK.map((p, i) => {
            const length = p[3] / total * circle;
            const offset = used;
            used += length;

            return `<circle data-i="${i}" data-v="customers" data-q="${esc(p[0])}" cx="100" cy="100" r="${radius}" fill="none" style="stroke:${PIE_COLORS[i % PIE_COLORS.length]}" stroke-width="34" stroke-dasharray="${length.toFixed(2)} ${(circle - length).toFixed(2)}" stroke-dashoffset="${(-offset).toFixed(2)}" transform="rotate(-90 100 100)"><title>${esc(p[0])}: ${p[3]} subscribers</title></circle>`;
        }).join("") +
            `<text id="pieN" x="100" y="100" text-anchor="middle" style="fill:var(--txt);font-size:24px;font-weight:800">${fmt(total)}</text>` +
            `<text id="pieL" x="100" y="118" text-anchor="middle" style="fill:var(--sub);font-size:12px">subscribers</text>`;

        // Legend
        $("pielg").innerHTML = PK.map((p, i) =>
            `<div data-i="${i}" data-v="customers" data-q="${esc(p[0])}" tabindex="0" role="button"><i style="background:${PIE_COLORS[i % PIE_COLORS.length]}"></i>${esc(p[0])}<b>${p[3]} · ${(p[3] / total * 100).toFixed(1)}%</b></div>`
        ).join("");

        // Highlight a slice and its legend row together
        function highlight(index) {
            const on = index !== null;

            $("pie").classList.toggle("hov", on);
            document.querySelectorAll("#pie circle").forEach(c => c.classList.toggle("on", +c.dataset.i === index));
            document.querySelectorAll("#pielg div").forEach(c => c.classList.toggle("on", +c.dataset.i === index));

            $("pieN").textContent = on ? PK[index][3] : fmt(total);
            $("pieL").textContent = on ? PK[index][0] : "subscribers";
        }

        [$("pie"), $("pielg")].forEach(box => {
            const pick = event => {
                const part = event.target.closest("[data-i]");
                if (part) highlight(+part.dataset.i);
            };

            box.onpointerover = pick;
            box.onfocusin = pick;
            box.onpointerleave = () => highlight(null);
            box.onfocusout = () => highlight(null);
        });
    }


    function drawAll() {
        drawKpis();
        drawStatus();
        drawRevenue();
        drawPie();
    }


    // ================= NAVIGATION =================

    function closeMenu() {
        $("side").classList.remove("on");
        $("scrim").classList.remove("on");
    }

    // Every other page has its own address, e.g. /admin/billing
    function openView(key) {
        location.href = "/admin/" + key;
    }


    // ================= EVENTS =================

    // Clicks on blocks, graphs, sidebar and buttons
    document.addEventListener("click", event => {
        const target = event.target.closest("[data-v]");

        if (target) {
            openView(target.dataset.v, target.dataset.q);
            return;
        }

        const button = event.target.closest("button");
        if (!button) return;

        if (button.dataset.go) {
            openView(button.dataset.go);
        }

        if (button.dataset.s) {
            toggleSeries(button);
        }
    });

    // Enter or Space opens a focused block
    document.addEventListener("keydown", event => {
        const target = event.target;

        if ((event.key === "Enter" || event.key === " ") && target.matches && target.matches("[data-v][tabindex]")) {
            event.preventDefault();
            openView(target.dataset.v, target.dataset.q);
        }

        if (event.key === "Escape") closeMenu();
    });

    // Mobile menu
    $("menu").onclick = () => {
        $("side").classList.add("on");
        $("scrim").classList.add("on");
    };

    $("scrim").onclick = closeMenu;

    // Search box filters the recent invoices
    $("q").oninput = renderTables;

    // Back button opens the sign up page
    $("back").onclick = () => {
        location.href = SIGNUP_URL;
    };


    // ================= DATABASE LOADING =================

    window.NetFlow = {
        update(data) {
            data = data || {};

            if (data.tables) Object.assign(D, data.tables);
            if (data.packages) PK = data.packages.map(p => [p.name, p.speedMbps, p.price, p.subscribers]);
            if (data.dashboard) Object.assign(DASH, data.dashboard);

            renderTables();
            drawAll();
        }
    };

    function loadData() {
        fetch(NF_API)
            .then(response => response.ok ? response.json() : Promise.reject())
            .then(window.NetFlow.update)
            .catch(() => {});
    }


    // ================= START =================

    renderTables();
    drawAll();
    const hour = new Date().getHours();
    $("h1").textContent = `Good ${hour < 12 ? "morning" : hour < 17 ? "afternoon" : "evening"}, Admin`;
    $("hp").textContent = "Your ISP performance summary.";
    $("v-dashboard").classList.add("on");
    $("back").title = "Back to home";

    loadData();
    if (NF_REFRESH > 0) setInterval(loadData, NF_REFRESH * 1000);
