using Microsoft.AspNetCore.Mvc;
namespace ISPBilling.Controllers;

// The public website pages: Home, About, Plans, Support, Help.
public class HomeController : Controller
{
    public IActionResult Index() { return View(); }
    public IActionResult About() { return View(); }
    public IActionResult Plans() { return View(); }
    public IActionResult Support() { return View(); }
    public IActionResult Help() { return View(); }
}
