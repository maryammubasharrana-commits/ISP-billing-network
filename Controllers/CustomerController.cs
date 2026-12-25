using ISPBilling.Models;
using ISPBilling.Services;
using Microsoft.AspNetCore.Mvc;
namespace ISPBilling.Controllers;

public class CustomerController : Controller
{
    private CustomerService customers;
    private PaymentService payments;
    private ComplaintService complaints;
    private BillingService billing;

    public CustomerController(CustomerService customers, PaymentService payments, ComplaintService complaints, BillingService billing)
    {
        this.customers = customers;
        this.payments = payments;
        this.complaints = complaints;
        this.billing = billing;
    }

    private Customer Current()
    {
        if (HttpContext.Session.GetString("Role") != "Customer") return null;
        return customers.FindByEmail(HttpContext.Session.GetString("CustomerEmail") ?? "");
    }

    public IActionResult Dashboard()
    {
        Customer c = Current();
        if (c == null) return Redirect("/customer-login");
        billing.Generate();
        ViewBag.Bills = billing.Bills(c.Id);
        ViewData["Name"] = c.Name;
        ViewBag.Plan = Plan.Find(c.PlanId);
        ViewBag.Latest = payments.LatestFor(c.Email);
        ViewBag.Complaints = complaints.For(c.Email);
        return View(c);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Complaint(string text)
    {
        Customer c = Current();
        if (c == null) return Redirect("/customer-login");
        if (!c.Approved) return Redirect("/customer/dashboard");
        text = (text ?? "").Trim();
        if (text.Length == 0 || text.Length > 500) TempData["Error"] = "Write your complaint (up to 500 characters).";
        else
        {
            complaints.Add(new Complaint { CustomerKey = c.Email, CustomerName = c.Name, Text = text });
            TempData["Ok"] = "Complaint submitted.";
        }
        return Redirect("/customer/dashboard#complaints");
    }
}
