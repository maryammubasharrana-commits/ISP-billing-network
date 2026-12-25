var portal = document.getElementById("portal");
    document.querySelectorAll("[data-open]").forEach(function (b) { b.onclick = function () { portal.showModal(); }; });
    portal.querySelector("[data-close]").onclick = function () { portal.close(); };
    portal.onclick = function (e) { if (e.target === portal) portal.close(); };

    var faqs = document.querySelectorAll(".faq");
    var chips = document.querySelectorAll(".chip");
    var empty = document.getElementById("faqEmpty");
    var input = document.getElementById("faqSearch");
    var category = "all";

    function applyFilter() {
        var text = input.value.trim().toLowerCase();
        var shown = 0;
        faqs.forEach(function (f) {
            var ok = (category === "all" || f.dataset.cat === category) && (!text || f.textContent.toLowerCase().indexOf(text) > -1);
            f.hidden = !ok;
            if (ok) shown++;
        });
        empty.hidden = shown > 0;
    }
    function setCat(cat) {
        category = cat;
        chips.forEach(function (c) { c.classList.toggle("on", c.dataset.cat === cat); });
        applyFilter();
    }
    function goFaq() { document.getElementById("faq").scrollIntoView({ behavior: "smooth" }); }

    chips.forEach(function (c) { c.onclick = function () { setCat(c.dataset.cat); }; });
    input.oninput = applyFilter;
    document.getElementById("heroSearch").onsubmit = function (e) { e.preventDefault(); setCat("all"); goFaq(); };
    document.getElementById("searchForm").onsubmit = function (e) {
        e.preventDefault();
        input.value = document.getElementById("searchInput").value;
        setCat("all");
        goFaq();
    };

    document.querySelectorAll(".ttab").forEach(function (t) {
        t.onclick = function () {
            document.querySelectorAll(".ttab").forEach(function (x) { x.classList.remove("on"); x.setAttribute("aria-selected", "false"); });
            document.querySelectorAll(".tsteps").forEach(function (x) { x.classList.remove("on"); });
            t.classList.add("on");
            t.setAttribute("aria-selected", "true");
            document.getElementById(t.dataset.t).classList.add("on");
        };
    });
