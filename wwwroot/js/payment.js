// COPY BUTTONS (copy the account number or the amount)
document.querySelectorAll("[data-copy]").forEach(function (button) {
    button.onclick = function () {
        var text = button.getAttribute("data-copy");

        function copied() { showToast("Copied: " + text); }

        // old way, works on any page even without https
        function oldWay() {
            var box = document.createElement("textarea");
            box.value = text;
            box.style.position = "fixed";
            box.style.opacity = "0";
            document.body.appendChild(box);
            box.select();
            try {
                document.execCommand("copy");
                copied();
            } catch (e) {
                showToast("Could not copy. Please type it by hand.");
            }
            document.body.removeChild(box);
        }

        if (navigator.clipboard && window.isSecureContext) {
            navigator.clipboard.writeText(text).then(copied, oldWay);
        } else {
            oldWay();
        }
    };
});


// VERIFY FORM (quick check before it is sent, the server checks again)
var form = document.getElementById("verifyForm");
var formError = document.getElementById("formError");

function showFormError(message) {
    formError.textContent = message;
    formError.hidden = false;
}

form.onsubmit = function (event) {

    formError.hidden = true;

    var tid = form.transactionId.value.trim();
    var digits = form.payerNumber.value.replace(/\D/g, "");

    if (!/^[A-Za-z0-9]{6,20}$/.test(tid)) {
        event.preventDefault();
        showFormError("Enter the Transaction ID from your JazzCash message (6 to 20 letters or numbers).");
        form.transactionId.focus();
        return;
    }

    if (digits.length !== 11 || digits.indexOf("03") !== 0) {
        event.preventDefault();
        showFormError("Enter the JazzCash number you paid from, like 03XX XXXXXXX.");
        form.payerNumber.focus();
        return;
    }

    // stop a double click from sending it twice
    var button = form.querySelector("button[type=submit]");
    button.disabled = true;
    button.textContent = "Checking...";
};
