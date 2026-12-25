// PORTAL POPUP
    var portal = document.getElementById("portal");

    document.querySelectorAll("[data-open]").forEach(function (button) {
        button.onclick = function () {
            portal.showModal();
        };
    });

    portal.querySelector("[data-close]").onclick = function () {
        portal.close();
    };

    portal.onclick = function (event) {
        if (event.target === portal) {
            portal.close();
        }
    };


    // SEARCH (jumps to the first matching part of the page)
    var toast = document.getElementById("toast");

    document.getElementById("searchForm").onsubmit = function (event) {

        event.preventDefault();

        var text = document.getElementById("searchInput").value.trim().toLowerCase();
        if (!text) return;

        var parts = document.querySelectorAll(".feature-row, .info-card, .step, .lead");
        var found = null;

        for (var i = 0; i < parts.length && !found; i++) {
            if (parts[i].textContent.toLowerCase().indexOf(text) > -1) {
                found = parts[i];
            }
        }

        if (found) {
            found.scrollIntoView({ behavior: "smooth", block: "center" });
            found.classList.add("highlight");
            setTimeout(function () { found.classList.remove("highlight"); }, 2200);
        } else {
            toast.textContent = "No results for \u201C" + text + "\u201D";
            toast.hidden = false;
            setTimeout(function () { toast.hidden = true; }, 2500);
        }
    };
