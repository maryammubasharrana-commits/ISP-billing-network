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
    document.querySelectorAll("[data-i]").forEach(e=>e.insertAdjacentHTML("afterbegin",`<svg class="i" viewBox="0 0 24 24" aria-hidden="true"><path d="${PATHS[e.dataset.i]}"/></svg>`));
    const $=id=>document.getElementById(id);

    let months=[], billed=[], paid=[];

    let data=[], total=[];
    fetch("/api/data").then(r => r.json()).then(d => {
    ({ months, billed, collected: paid } = d.dashboard);
    $("rate").textContent = d.dashboard.collectionRate + "%";
    $("active").textContent = d.dashboard.subscribers.active + " of " + d.dashboard.subscribers.total;
    // ===== TABLE =====
    const rs=n=>Math.round(n*1000).toLocaleString("en-US");
    const row=(m,b,c)=>[m,rs(b),rs(c),rs(b-c),(b?c/b*100:0).toFixed(1)+"%"];
    const sum=a=>a.reduce((x,y)=>x+y,0);
    data=months.map((m,i)=>row(m,billed[i],paid[i])); total=row("Total",sum(billed),sum(paid));
    const tr=r=>"<tr>"+r.map(c=>"<td>"+c+"</td>").join("")+"</tr>";
    $("rows").innerHTML=data.map(tr).join("");
    $("total").innerHTML=tr(total);

    // ===== GRAPH =====
    const rate = billed.map((b, i) => b ? paid[i] / b * 100 : 0);
    const top = Math.ceil(Math.max(...billed, 6) / 6) * 6;
    const y = v => 300 - v / top * 270;
    const yr = v => 300 - v / 100 * 270;
    let out = "";

    for (let k = 0; k <= 6; k++) {
        const line = 300 - k * 45;
        out += `<line x1="45" x2="855" y1="${line}" y2="${line}" style="stroke:var(--line)"/>` +
            `<text x="36" y="${line + 4}" text-anchor="end">${(k * top / 6).toFixed(0)}</text>`;
    }
    [0, 25, 50, 75, 100].forEach(v => out += `<text x="864" y="${yr(v) + 4}">${v}%</text>`);

    months.forEach((month, i) => {
        const x = 52 + i * 67;
        [[billed[i], "#1F4E8C", "Billed"], [paid[i], "#F28C28", "Collected"], [billed[i] - paid[i], "#D64545", "Outstanding"]].forEach(([v, color, name], j) => {
            out += `<rect x="${x + j * 18}" y="${y(v)}" width="16" height="${300 - y(v)}" rx="3" fill="${color}"><title>${month} ${name}: Rs. ${v.toFixed(1)}K</title></rect>`;
        });
        out += `<text x="${x + 26}" y="322" text-anchor="middle">${month.slice(0, 3)}</text>` +
            `<text x="${x + 26}" y="338" text-anchor="middle">${month.slice(-4)}</text>`;
    });

    out += `<polyline points="${rate.map((v, i) => `${78 + i * 67},${yr(v)}`).join(" ")}" fill="none" stroke="#1E9E6A" stroke-width="3"/>`;
    rate.forEach((v, i) => {
        out += `<circle cx="${78 + i * 67}" cy="${yr(v)}" r="4.5" fill="#1E9E6A"><title>${months[i]} collection rate: ${v.toFixed(1)}%</title></circle>`;
    });
    $("chart").innerHTML = out;
    });

    $("print").onclick = () => window.print();

    // ===== EXPORT AND MENU =====
    $("csv").onclick=()=>{const a=document.createElement("a");a.href="data:text/csv;charset=utf-8,"+encodeURIComponent([["Month","Billed","Collected","Outstanding","Rate"],...data,total].map(r=>r.map(c=>`"${c}"`).join(",")).join("\n"));a.download="netflow-report.csv";a.click();};
    const menu=on=>{$("side").classList.toggle("on",on);
    $("scrim").classList.toggle("on",on)};
    $("menu").onclick=()=>menu(true);
    $("scrim").onclick=()=>menu(false);
