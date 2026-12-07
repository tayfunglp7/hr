using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using HR.Data;
using Microsoft.AspNetCore.Authorization;

namespace HR.Controllers;

public class HomeController : Controller
{
    private readonly DashboardRepository _dashboardRepo;

    public HomeController(DashboardRepository dashboardRepo)
    {
        _dashboardRepo = dashboardRepo;
    }

    private long KullaniciIdGetir()
    {
        return Convert.ToInt64(
            User.FindFirstValue(ClaimTypes.NameIdentifier)
        );
    }

    public IActionResult Index()
    {
        long kullaniciId = KullaniciIdGetir();

        var model = new HR.Models.DashboardViewModel();

        model.ToplamPersonelSayisi =
            _dashboardRepo.ToplamPersonelSayisi(kullaniciId);

        model.ToplamDepartmanSayisi =
            _dashboardRepo.ToplamDepartmanSayisi(kullaniciId);

        model.BekleyenIzinSayisi =
            _dashboardRepo.BekleyenIzinSayisi(kullaniciId);

        model.IzindekiPersonelSayisi =
            _dashboardRepo.BugunIzindeOlanPersonelSayisi(kullaniciId);

        model.IzindeOlanPersoneller =
        _dashboardRepo.BugunIzindeOlanPersoneller(kullaniciId);

        model.DepartmanDagilimi =
            _dashboardRepo.DepartmanDagilimi(kullaniciId);

        model.BekleyenIzinler =
            _dashboardRepo.SonBesBekleyenIzin(kullaniciId);

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var model = new HR.Models.ErrorViewModel
        {
            RequestId = HttpContext.TraceIdentifier
        };

        return View(model);
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult HttpHata(int code)
    {
        Response.StatusCode = code;

        if (code == 404)
        {
            ViewBag.HataBasligi = "Sayfa bulunamadı";
            ViewBag.HataMesaji =
                "Aradığınız sayfa bulunamadı veya kaldırılmış olabilir.";
        }
        else
        {
            ViewBag.HataBasligi = "İşlem tamamlanamadı";
            ViewBag.HataMesaji =
                "İsteğiniz işlenirken bir sorun oluştu. Lütfen tekrar deneyin.";
        }

        var model = new HR.Models.ErrorViewModel
        {
            RequestId = HttpContext.TraceIdentifier
        };

        return View("Error", model);
    }
}
