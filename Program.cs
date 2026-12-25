using ISPBilling.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromHours(8);   // stay signed in while browsing
    o.Cookie.IsEssential = true;
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<ComplaintService>();
builder.Services.AddSingleton<EmailService>();
builder.Services.AddSingleton<CustomerService>();
builder.Services.AddSingleton<OtpService>();
builder.Services.AddSingleton<PaymentService>();
builder.Services.AddSingleton<BillingService>();

var app = builder.Build();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();

// ---------- Sign up and sign in addresses ----------
app.MapControllerRoute("signup", "signup", new { controller = "Account", action = "Join" });
app.MapControllerRoute("customer-signup", "customer-signup", new { controller = "Account", action = "SignUp" });
app.MapControllerRoute("admin-signup", "admin-signup", new { controller = "Account", action = "AdminSignUp" });
app.MapControllerRoute("customer-login", "customer-login", new { controller = "Account", action = "Login", role = "Customer" });
app.MapControllerRoute("admin-login", "admin-login", new { controller = "Account", action = "Login", role = "Admin" });
app.MapControllerRoute("logout", "logout", new { controller = "Account", action = "Logout" });

// ---------- Public pages: /about /plans /support /help ----------
string[] publicPages = { "About", "Plans", "Support", "Help" };
foreach (string page in publicPages)
    app.MapControllerRoute(page.ToLower(), page.ToLower(), new { controller = "Home", action = page });

// ---------- Admin pages: /admin/dashboard /admin/customers /admin/billing ... ----------
app.MapControllerRoute("admin", "admin/{action=Dashboard}", new { controller = "Admin" });

// ---------- Live data for the admin dashboard and reports (admins only) ----------
app.MapGet("/api/data", (HttpContext context, CustomerService customers, BillingService billing, ComplaintService complaints) =>
{
    if (context.Session.GetString("Role") != "Admin") return Results.Unauthorized();
    billing.Generate();
    var people = customers.All().Where(c => c.Role == "Customer").ToList();
    var bills = billing.Bills().Where(b => b.Status != "Cancelled").ToList();   // newest first
    var start = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
    var months = Enumerable.Range(0, 12).Select(i => start.AddMonths(i - 11)).ToList();
    double Sum(DateTime m, bool paidOnly) => bills.Where(b => b.CreatedAt.Year == m.Year && b.CreatedAt.Month == m.Month
        && (!paidOnly || b.Status == "Paid")).Sum(b => b.Amount);
    var billed = months.Select(m => Sum(m, false)).ToList();
    var collected = months.Select(m => Sum(m, true)).ToList();
    int active = people.Count(c => c.Approved);
    double all = bills.Sum(b => b.Amount), got = bills.Where(b => b.Status == "Paid").Sum(b => b.Amount);

    var customerRows = new List<string[]> { new[] { "ID", "Name", "Area", "Package", "Status" } };
    customerRows.AddRange(people.Select(c => new[] { "NF-" + (1000 + c.Id), c.Name, c.City,
        ISPBilling.Models.Plan.Find(c.PlanId)?.Name ?? "Not chosen", c.Approved ? "Active" : "Pending" }));
    var billRows = new List<string[]> { new[] { "Invoice", "Customer", "Package", "Amount", "Status" } };
    billRows.AddRange(bills.Select(b => new[] { "INV-" + b.Id, System.Net.WebUtility.HtmlEncode(b.CustomerName), b.PlanName, "Rs. " + b.Amount.ToString("N0"), b.Status }));

    return Results.Json(new
    {
        tables = new { customers = customerRows, billing = billRows },
        packages = billing.Packages().Select(p => new { name = p.Name, speedMbps = ISPBilling.Models.Plan.Find(p.Id)?.Speed, price = p.Price, subscribers = p.Users }),
        dashboard = new
        {
            monthLabel = start.ToString("MMMM yyyy"),
            revenue = new { value = billed[11], change = 0 },
            activeChange = 0,
            pendingBills = new { value = bills.Count(b => b.Status == "Unpaid"), change = 0 },
            openComplaints = new { value = complaints.All().Count(c => c.Status == "Open"), change = 0 },
            collectionRate = all == 0 ? 0 : (int)Math.Round(got / all * 100),
            subscribers = new { total = people.Count, active, suspended = 0, disconnected = people.Count - active, change = 0 },
            months = months.Select(m => m.ToString("MMM yyyy")),
            billed = billed.Select(v => v / 1000),       // Rs. thousands
            collected = collected.Select(v => v / 1000)
        }
    });
});
app.MapControllerRoute("customer-dashboard", "customer/dashboard",
    new { controller = "Customer", action = "Dashboard" });
app.MapControllerRoute("payment-verify", "payment/verify",
    new { controller = "Package", action = "Verify" });

//1. PackageController ka Index action
app.MapControllerRoute("packages", "packages",
    new { controller = "Package", action = "Index" });

//PackageController ka Payment action

app.MapControllerRoute("payment", "payment",
    new { controller = "Package", action = "Payment" });

//PackageController ka Done action
app.MapControllerRoute("payment-done", "payment/done",
    new { controller = "Package", action = "Done" });

// ---------- Everything else: Home page and /Account/... ----------
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

app.Run();
