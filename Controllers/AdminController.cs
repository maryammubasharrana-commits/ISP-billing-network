using ISPBilling.Models;
using ISPBilling.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
namespace ISPBilling.Controllers;

// Every page here is for signed-in admins only.
public class AdminController : Controller
{
    private CustomerService customers;
    private PaymentService payments;
    private ComplaintService complaints;
    private BillingService billing;

    public AdminController(CustomerService customers, PaymentService payments, ComplaintService complaints, BillingService billing)
    {
        this.customers = customers;
        this.payments = payments;
        this.complaints = complaints;
        this.billing = billing;
    }

    public IActionResult Requests()
    {
        ViewBag.Payments = payments;
        return View(customers.All().Where(c => c.Role == "Customer").ToList());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Decide(string email, bool allow)
    {
        Customer c = customers.FindByEmail(email ?? "");
        if (c != null && c.Role == "Customer")
        {
            PaymentRequest paid = payments.LatestWith(c.Email, "Paid");
            if (paid != null && allow && !payments.Approve(paid.Id))
            {
                TempData["Error"] = "No stock for " + paid.PlanName + ". Add stock first.";
                return Redirect("/admin/packages");
            }
            if (paid != null && !allow) { paid.Status = "Rejected"; payments.Save(paid); }
            if (paid == null && allow) { c.Approved = true; customers.Save(c); }
        }
        return Redirect("/admin/requests");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Resolve(int id)
    {
        complaints.Resolve(id);
        return Redirect("/admin/complaints");
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (HttpContext.Session.GetString("Role") != "Admin")
            context.Result = Redirect("/admin-login");
        base.OnActionExecuting(context);
    }

    public IActionResult Dashboard() { return View(); }
    public IActionResult Complaints() { return View(complaints.All()); }
    public IActionResult Reports() { return View(); }

    public IActionResult Customers()
    {
        ViewBag.Payments = payments;
        return View(customers.All().Where(c => c.Role == "Customer").ToList());
    }

    // Admin adds a customer by hand. No email code is needed and access is allowed at once.
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult AddCustomer(string name, string phone, string email, string address, string city, string password)
    {
        name = (name ?? "").Trim(); phone = (phone ?? "").Trim(); email = (email ?? "").Trim();
        address = (address ?? "").Trim(); city = (city ?? "").Trim(); password = password ?? "";

        if (name == "" || phone == "" || email == "" || address == "" || city == "") TempData["Error"] = "Please fill in every field.";
        else if (!email.Contains("@")) TempData["Error"] = "Enter a valid email.";
        else if (password.Length < 6) TempData["Error"] = "Password must be at least 6 characters.";
        else if (customers.FindByEmail(email) != null) TempData["Error"] = "This email is already registered.";
        else if (customers.PhoneExists(phone)) TempData["Error"] = "This phone number is already registered.";
        else
        {
            Customer c = new Customer(name, phone, email, address, city, password, "Customer");
            c.Approved = true;
            customers.Add(c);
            TempData["Ok"] = name + " was added.";
        }
        return Redirect("/admin/customers");
    }

    public IActionResult Billing()
    {
        billing.Generate();
        ViewBag.Customers = customers.All().Where(c => c.Role == "Customer").ToList();
        return View(billing.Bills());
    }

    public IActionResult Packages() { return View(billing.Packages()); }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult AddStock(string planId, int quantity, int unitCost)
    {
        if (Plan.Find(planId) == null || quantity < 1 || unitCost < 0) TempData["Error"] = "Enter a valid quantity and cost.";
        else { billing.AddStock(planId, quantity, unitCost); TempData["Ok"] = "Stock added."; }
        return Redirect("/admin/packages");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Assign(int customerId, string planId)
    {
        if (billing.Assign(customerId, planId)) TempData["Ok"] = "Package assigned.";
        else TempData["Error"] = "No stock for this package.";
        return Redirect("/admin/billing");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Cancel(int customerId) { billing.Cancel(customerId); return Redirect("/admin/billing"); }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult MarkPaid(int id) { billing.MarkPaid(id); return Redirect("/admin/billing"); }
}
