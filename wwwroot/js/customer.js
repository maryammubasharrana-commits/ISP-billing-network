// BACK LINK (goes to the page before, or Home if there is none)
document.querySelectorAll("[data-back]").forEach(function (link) {
    link.onclick = function (event) {
        event.preventDefault();
        if (history.length > 1) {
            history.back();
        } else {
            location.href = "/";
        }
    };
});


// SMALL MESSAGE AT THE BOTTOM OF THE SCREEN
var toast = document.getElementById("toast");
var toastTimer = null;

function showToast(message) {
    toast.textContent = message;
    toast.hidden = false;
    clearTimeout(toastTimer);
    toastTimer = setTimeout(function () { toast.hidden = true; }, 2500);
}


// SEARCH (jumps to the first matching part of the page)
document.getElementById("searchForm").onsubmit = function (event) {

    event.preventDefault();

    var text = document.getElementById("searchInput").value.trim().toLowerCase();
    if (!text) return;

    var parts = document.querySelectorAll("[data-searchable]");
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
        showToast("No results for \u201C" + text + "\u201D");
    }
};
