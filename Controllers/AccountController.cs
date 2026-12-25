using ISPBilling.Models;
using ISPBilling.Services;
using Microsoft.AspNetCore.Mvc;
namespace ISPBilling.Controllers;

public class AccountController : Controller
{
    private CustomerService customers;
    private OtpService otp;
    private IConfiguration config;

    public AccountController(CustomerService customers, OtpService otp, IConfiguration config)
    {
        this.customers = customers;
        this.otp = otp;
        this.config = config;
    }

    private string OtpEmail() { return HttpContext.Session.GetString("OtpEmail") ?? ""; }

    private IActionResult Fail(string message)
    {
        TempData["Error"] = message;
        return View();
    }

    private string Home(string role) { return role == "Admin" ? "/admin/dashboard" : "/customer/dashboard"; }

    // Signs the person in and sends them to their own page.
    private IActionResult SignIn(Customer c)
    {
        HttpContext.Session.Clear();
        HttpContext.Session.SetString("CustomerName", c.Name);
        HttpContext.Session.SetString("CustomerEmail", c.Email);
        HttpContext.Session.SetString("Role", c.Role);
        return Redirect(Home(c.Role));
    }

    private string RoleName(string role) { return role == "Admin" ? "Admin" : "Customer"; }

    // Checks what every sign up needs. Returns an error text, or null when all is fine.
    private string CheckBasics(string name, string phone, string email, string password, string confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(phone)
            || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return "Please fill in every field.";
        if (!email.Contains("@")) return "Enter a valid email.";
        if (password.Length < 6) return "Password must be at least 6 characters.";
        if (password != confirmPassword) return "The two passwords do not match.";
        if (customers.FindByEmail(email.Trim()) != null) return "This email is already registered.";
        if (customers.PhoneExists(phone.Trim())) return "This phone number is already registered.";
        return null;
    }

    // The account is NOT saved yet. It waits until the code is verified.
    private IActionResult StartVerification(Customer pending)
    {
        otp.Start(pending.Email, "SignUp", pending);
        HttpContext.Session.SetString("OtpEmail", pending.Email);
        return RedirectToAction("Verify");
    }

    // ---------- Sign up: choose admin or customer ----------
    public IActionResult Join() { return View(); }

    // ---------- Customer sign up ----------
    public IActionResult SignUp() { return View(); }

    [HttpPost]
    public IActionResult SignUp(string name, string phone, string email, string address, string city, string password, string confirmPassword)
    {
        string problem = CheckBasics(name, phone, email, password, confirmPassword);
        if (problem != null) return Fail(problem);
        if (string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(city)) return Fail("Please fill in every field.");

        Customer pending = new Customer(name.Trim(), phone.Trim(), email.Trim(), address.Trim(), city.Trim(), password, "Customer");
        return StartVerification(pending);
    }

    // ---------- Admin sign up (needs the access code from appsettings.json) ----------
    public IActionResult AdminSignUp() { return View(); }

    [HttpPost]
    public IActionResult AdminSignUp(string name, string phone, string email, string password, string confirmPassword, string accessCode)
    {
        string problem = CheckBasics(name, phone, email, password, confirmPassword);
        if (problem != null) return Fail(problem);

        string code = config["Admin:AccessCode"] ?? "";
        if (code == "" || (accessCode ?? "").Trim() != code) return Fail("Wrong admin access code.");

        Customer pending = new Customer(name.Trim(), phone.Trim(), email.Trim(), "-", "-", password, "Admin");
        return StartVerification(pending);
    }

    // ---------- Verify the code ----------
    public IActionResult Verify()
    {
        OtpRequest r = otp.Get(OtpEmail());
        if (r == null) return Redirect("/signup");
        if (r.PendingCustomer != null && r.PendingCustomer.Role == "Admin") ViewData["Role"] = "Admin";
        string e = r.Email;
        int at = e.IndexOf('@');
        ViewBag.Email = at < 3 ? e : e.Substring(0, 2) + "***" + e.Substring(at);
        ViewBag.SecondsLeft = r.SecondsLeft();
        ViewBag.ResendWait = r.SecondsUntilResend();
        return View();
    }

    [HttpPost]
    public IActionResult Verify(string code)
    {
        OtpRequest r = otp.Get(OtpEmail());
        if (r == null) return Redirect("/signup");

        string result = r.Check((code ?? "").Trim());
        if (result == "ok")
        {
            otp.Remove(r.Email);
            if (r.Purpose == "SignUp")
            {
                customers.Add(r.PendingCustomer);
                return SignIn(r.PendingCustomer);
            }
            if (r.Purpose == "SignIn") return SignIn(r.PendingCustomer);
            HttpContext.Session.SetString("ResetEmail", r.Email);
            return RedirectToAction("ResetPassword");
        }
        if (result == "wrong") TempData["Error"] = "Wrong code. Try again.";
        else if (result == "expired") TempData["Error"] = "This code has expired. Press Resend.";
        else TempData["Error"] = "Too many wrong tries. Press Resend for a new code.";
        return RedirectToAction("Verify");
    }

    [HttpPost]
    public IActionResult Resend()
    {
        if (otp.Resend(OtpEmail())) TempData["Ok"] = "A new code was sent.";
        else TempData["Error"] = "Please wait a little before asking for another code.";
        return RedirectToAction("Verify");
    }

    // "Change email": throw away this request and start again.
    public IActionResult ChangeEmail()
    {
        OtpRequest r = otp.Get(OtpEmail());
        string back = "/signup";
        if (r != null && r.Purpose == "Reset") back = "/Account/ForgotPassword";
        else if (r != null && r.Purpose == "SignIn") back = r.PendingCustomer.Role == "Admin" ? "/admin-login" : "/customer-login";
        else if (r != null && r.PendingCustomer.Role == "Admin") back = "/admin-signup";
        else if (r != null) back = "/customer-signup";
        otp.Remove(OtpEmail());
        HttpContext.Session.Remove("OtpEmail");
        return Redirect(back);
    }

    // ---------- Sign in (the address decides the role: /customer-login or /admin-login) ----------
    public IActionResult Login(string role)
    {
        ViewBag.Role = RoleName(role);
        return View();
    }

    [HttpPost]
    public IActionResult Login(string role, string email, string password)
    {
        role = RoleName(role);
        ViewBag.Role = role;
        Customer c = customers.FindByEmail((email ?? "").Trim());
        if (c == null || !c.CheckPassword(password ?? "")) return Fail("Wrong email or password.");
        if (c.Role != role)
            return Fail(role == "Admin" ? "This is a customer account. Use Customer sign in." : "This is an admin account. Use Admin sign in.");

        // Password is correct: now email a code before signing in.
        otp.Start(c.Email, "SignIn", c);
        HttpContext.Session.SetString("OtpEmail", c.Email);
        return RedirectToAction("Verify");
    }

    public IActionResult Welcome() { return Redirect("/customer/dashboard"); }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return Redirect("/");
    }

    // ---------- Forgot password ----------
    public IActionResult ForgotPassword() { return View(); }

    [HttpPost]
    public IActionResult ForgotPassword(string email)
    {
        Customer c = customers.FindByEmail((email ?? "").Trim());
        if (c == null) return Fail("No account found with this email.");
        otp.Start(c.Email, "Reset", null);
        HttpContext.Session.SetString("OtpEmail", c.Email);
        return RedirectToAction("Verify");
    }

    public IActionResult ResetPassword()
    {
        if (HttpContext.Session.GetString("ResetEmail") == null) return Redirect("/customer-login");
        return View();
    }

    [HttpPost]
    public IActionResult ResetPassword(string password, string confirmPassword)
    {
        string email = HttpContext.Session.GetString("ResetEmail");
        if (email == null) return Redirect("/customer-login");
        if (string.IsNullOrEmpty(password) || password.Length < 6) return Fail("Password must be at least 6 characters.");
        if (password != confirmPassword) return Fail("The two passwords do not match.");

        Customer c = customers.FindByEmail(email);
        c.SetPassword(password);
        customers.Save(c);
        HttpContext.Session.Remove("ResetEmail");
        return SignIn(c);
    }
}