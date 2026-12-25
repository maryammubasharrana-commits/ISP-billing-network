var signupPortal = document.getElementById("signupPortal");
document.querySelectorAll("[data-open-signup]").forEach(function (b) {
    b.onclick = function () { signupPortal.showModal(); };
});
signupPortal.querySelector("[data-close]").onclick = function () { signupPortal.close(); };
signupPortal.onclick = function (e) { if (e.target === signupPortal) signupPortal.close(); };

// Already signed in: "Sign In" buttons inside pages go straight to the account.
if (document.body.dataset.account) {
    document.querySelectorAll("[data-open]").forEach(function (b) {
        b.onclick = function () { location.href = document.body.dataset.account; };
    });
}
