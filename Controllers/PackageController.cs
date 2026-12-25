using ISPBilling.Models;
using ISPBilling.Services;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
namespace ISPBilling.Controllers;

// Customer pages: choose a package (/packages), pay for it (/payment) and the "payment sent" page (/payment/done).
public class PackageController : Controller
{
    private PaymentService payments;
    private IConfiguration config;
    private EmailService email;

    public PackageController(PaymentService payments, IConfiguration config, EmailService email)
    {
        this.email = email;
        this.payments = payments;
        this.config = config;
    }

    // Only a signed-in customer may open these pages.
    private bool IsCustomer() { return HttpContext.Session.GetString("Role") == "Customer"; }

    // Who is this customer? The email if the session has it, otherwise the name.
    private string CustomerKey()
    {
        return HttpContext.Session.GetString("CustomerEmail") ?? HttpContext.Session.GetString("CustomerName") ?? "";
    }

    // The name for the top bar and the JazzCash details every page shows.
    private void FillCommon()
    {
        ViewData["Name"] = HttpContext.Session.GetString("CustomerName");
        ViewBag.AccountName = config["Payment:AccountName"] ?? "NetFlow ISP";
        ViewBag.JazzNumber = config["Payment:JazzCashNumber"] ?? "03XX-XXXXXXX";
    }

    private IActionResult PaymentError(Plan plan, string message)
    {
        FillCommon();
        ViewBag.Error = message;
        return View(plan);
    }

    // ---------- Step 1: the four packages ----------
    public IActionResult Index()
    {
        if (!IsCustomer()) return Redirect("/customer-login");
        FillCommon();
        ViewBag.Latest = payments.LatestFor(CustomerKey());
        return View(Plan.All);
    }

    // ---------- Step 2: payment page for the chosen package ----------
    public IActionResult Payment(string plan)
    {
        if (!IsCustomer()) return Redirect("/customer-login");
        Plan chosen = Plan.Find(plan);
        if (chosen == null) return Redirect("/packages");
        FillCommon();
        return View(chosen);
    }

    // The customer paid with the JazzCash app and now presses "Verify".
    [HttpPost]
    public IActionResult Payment(string plan, string transactionId, string payerNumber)
    {
        if (!IsCustomer()) return Redirect("/customer-login");
        Plan chosen = Plan.Find(plan);
        if (chosen == null) return Redirect("/packages");

        string tid = (transactionId ?? "").Trim().ToUpper();
        string number = "";
        foreach (char c in payerNumber ?? "")
        {
            if (char.IsDigit(c)) number += c;
        }

        bool tidOk = tid.Length >= 6 && tid.Length <= 20;
        foreach (char c in tid)
        {
            if (!char.IsLetterOrDigit(c)) tidOk = false;
        }

        if (!tidOk) return PaymentError(chosen, "Enter the Transaction ID from your JazzCash message (6 to 20 letters or numbers).");
        if (number.Length != 11 || !number.StartsWith("03")) return PaymentError(chosen, "Enter the JazzCash number you paid from, like 03XX XXXXXXX.");
        if (payments.TransactionUsed(tid)) return PaymentError(chosen, "This Transaction ID was already submitted.");

        // The amount always comes from our own package list, never from the browser.
        PaymentRequest request = new PaymentRequest();
        request.CustomerKey = CustomerKey();
        request.CustomerName = HttpContext.Session.GetString("CustomerName");
        request.PlanId = chosen.Id;
        request.PlanName = chosen.Name;
        request.Amount = chosen.Price;
        request.TransactionId = tid;
        request.PayerNumber = number;
        request.Status = "Awaiting code";
        request.CreatedAt = DateTime.Now;
        payments.RemoveUnverified(CustomerKey());
        SendCode(request);
        payments.Add(request);

        return Redirect("/payment/verify");
    }

    private void SendCode(PaymentRequest p)
    {
        p.Code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        p.CodeSentAt = DateTime.Now;
        p.Attempts = 0;
        email.Send(p.CustomerKey, "Your NetFlow payment code",
            "Hello " + p.CustomerName + ",\n\nWe received your payment details for the " + p.PlanName +
            " package (Rs " + p.Amount + ", Transaction ID " + p.TransactionId + ").\n\nYour verification code is " +
            p.Code + ". It is valid for 10 minutes.\n\nNetFlow Team");
    }

    private PaymentRequest Unverified()
    {
        return payments.LatestWith(CustomerKey(), "Awaiting code");
    }

    // ---------- Step 3: enter the emailed code ----------
    public IActionResult Verify()
    {
        if (!IsCustomer()) return Redirect("/customer-login");
        PaymentRequest p = Unverified();
        if (p == null) return Redirect("/packages");
        FillCommon();
        return View(p);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Verify(string code)
    {
        if (!IsCustomer()) return Redirect("/customer-login");
        PaymentRequest p = Unverified();
        if (p == null) return Redirect("/packages");

        if ((DateTime.Now - p.CodeSentAt).TotalMinutes > 10) TempData["Error"] = "This code has expired. Press Resend.";
        else if (p.Attempts >= 5) TempData["Error"] = "Too many wrong tries. Press Resend.";
        else if ((code ?? "").Trim() != p.Code) { p.Attempts++; payments.Save(p); TempData["Error"] = "Wrong code. Try again."; }
        else if (payments.TransactionUsed(p.TransactionId)) TempData["Error"] = "This Transaction ID was already submitted.";
        else
        {
            p.Status = "Paid";
            payments.Save(p);
            // automatic: activate package and mark the bill paid. If off or out of stock, admin decides.
            if (config.GetValue<bool>("Billing:AutoApprove") && payments.Approve(p.Id))
                return Redirect("/customer/dashboard");
            email.Send(p.CustomerKey, "NetFlow: payment submitted",
                "Hello " + p.CustomerName + ",\n\nYour payment of Rs " + p.Amount + " for the " + p.PlanName +
                " package is verified by code and sent to our admin for approval.\n\nNetFlow Team");
            return Redirect("/payment/done");
        }
        return Redirect("/payment/verify");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult ResendCode()
    {
        if (!IsCustomer()) return Redirect("/customer-login");
        PaymentRequest p = Unverified();
        if (p == null) return Redirect("/packages");
        if ((DateTime.Now - p.CodeSentAt).TotalSeconds < 60) TempData["Error"] = "Please wait a minute before asking again.";
        else { SendCode(p); payments.Save(p); TempData["Ok"] = "A new code was sent."; }
        return Redirect("/payment/verify");
    }

    // ---------- Step 3: payment received, waiting for the admin ----------
    public IActionResult Done()
    {
        if (!IsCustomer()) return Redirect("/customer-login");
        PaymentRequest latest = payments.LatestFor(CustomerKey());
        if (latest == null) return Redirect("/packages");
        FillCommon();
        return View(latest);
    }
}
