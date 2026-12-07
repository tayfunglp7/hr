using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using HR.Data;
using HR.Models;
using System.Text;

namespace HR.Controllers;

public class DepartmanController : Controller
{
    private readonly DepartmanRepository _repo;
    private readonly PersonelRepository _personelRepo;

    public DepartmanController(
        DepartmanRepository repo,
        PersonelRepository personelRepo)
    {
        _repo = repo;
        _personelRepo = personelRepo;
    }

    private long KullaniciIdGetir()
    {
        return Convert.ToInt64(
            User.FindFirstValue(ClaimTypes.NameIdentifier)
        );
    }

    private void BenzersizlikHatasiniIsle(SqlException ex)
    {
        if (ex.Number == 2627 || ex.Number == 2601)
        {
            if (ex.Message.Contains("departman"))
            {
                ModelState.AddModelError("DepartmanAd",
                    "Bu departman adı zaten kayıtlı.");
            }
        }
        else
        {
            ModelState.AddModelError("",
                "Kayıt sırasında bir sorun oluştu. Lütfen tekrar deneyin.");
        }
    }

    public IActionResult Index(string? arama)
    {
        long kullaniciId = KullaniciIdGetir();

        arama = string.IsNullOrWhiteSpace(arama)
            ? null
            : arama.Trim();

        ViewBag.Arama = arama;

        return View(_repo.TumunuGetir(kullaniciId, arama));
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(Departman departman)
    {
        if (!ModelState.IsValid)
            return View(departman);

        try
        {
            long kullaniciId = KullaniciIdGetir();

            _repo.Ekle(departman, kullaniciId);

            TempData["Basarili"] =
                $"\"{departman.DepartmanAd}\" departmanı eklendi.";

            return RedirectToAction("Index");
        }
        catch (SqlException ex)
        {
            BenzersizlikHatasiniIsle(ex);
            return View(departman);
        }
    }

    public IActionResult Edit(long id)
    {
        long kullaniciId = KullaniciIdGetir();

        var departman = _repo.IdIleGetir(id, kullaniciId);

        if (departman == null)
            return NotFound();

        return View(departman);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(Departman departman)
    {
        if (!ModelState.IsValid)
            return View(departman);

        try
        {
            long kullaniciId = KullaniciIdGetir();

            bool sonuc = _repo.Guncelle(departman, kullaniciId);

            if (!sonuc)
            {
                TempData["Uyari"] =
                    "Departman güncellenemedi. Kayıt bulunamadı veya pasif durumda.";

                return RedirectToAction("Index");
            }

            TempData["Basarili"] =
                $"\"{departman.DepartmanAd}\" departmanı güncellendi.";

            return RedirectToAction("Index");
        }
        catch (SqlException ex)
        {
            BenzersizlikHatasiniIsle(ex);
            return View(departman);
        }
    }

    public IActionResult Delete(long id)
    {
        long kullaniciId = KullaniciIdGetir();

        var departman = _repo.IdIleGetir(id, kullaniciId);

        if (departman == null)
            return NotFound();

        ViewBag.PersonelSayisi =
            _repo.AktifPersonelSayisi(id, kullaniciId);

        return View(departman);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(long id)
    {
        long kullaniciId = KullaniciIdGetir();

        var departman = _repo.IdIleGetir(id, kullaniciId);

        if (departman == null)
            return NotFound();

        int personelSayisi =
            _repo.AktifPersonelSayisi(id, kullaniciId);

        if (personelSayisi > 0)
        {
            TempData["Uyari"] =
                $"Bu departmanda {personelSayisi} personel var. " +
                "Önce personelleri silmeli veya başka departmana taşımalısınız.";

            return RedirectToAction("Index");
        }

        _repo.PasifYap(id, kullaniciId);

        TempData["Basarili"] = "Departman silindi.";

        return RedirectToAction("Index");
    }

    public IActionResult Details(long id)
    {
        long kullaniciId = KullaniciIdGetir();

        var departman = _repo.IdIleGetir(id, kullaniciId);

        if (departman == null)
            return NotFound();

        departman.PersonelSayisi =
            _repo.AktifPersonelSayisi(id, kullaniciId);

        var personeller = _personelRepo.DepartmanaGoreGetir(
            id,
            kullaniciId
        );

        ViewBag.Personeller = personeller;

        return View(departman);
    }

    public IActionResult Pasifler()
    {
        long kullaniciId = KullaniciIdGetir();

        var departmanlar = _repo.PasifleriGetir(kullaniciId);

        return View(departmanlar);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult GeriYukle(long id)
    {
        long kullaniciId = KullaniciIdGetir();

        _repo.AktifYap(id, kullaniciId);

        TempData["Basarili"] = "Departman yeniden aktifleştirildi.";

        return RedirectToAction("Pasifler");
    }


    [HttpGet]
    public IActionResult DepartmanlariIndir()
    {
        long kullaniciId = KullaniciIdGetir();

        var departmanlar = _repo.TumunuGetir(kullaniciId);

        StringBuilder sb = new StringBuilder();

        sb.Append('\uFEFF');

        sb.AppendLine("Departman Adı;Açıklama;Personel Sayısı;Kayıt Tarihi");

        foreach (var departman in departmanlar)
        {
            sb.AppendLine(
                $"{CsvAlani(departman.DepartmanAd)};" +
                $"{CsvAlani(departman.Aciklama)};" +
                $"{departman.PersonelSayisi};" +
                $"{departman.CreatedDate:dd.MM.yyyy HH:mm}"
            );
        }

        return File(
            Encoding.UTF8.GetBytes(sb.ToString()),
            "text/csv",
            "departman_listesi.csv"
        );
    }


    private string CsvAlani(string? deger)
    {
        return "\"" + (deger ?? "").Replace("\"", "\"\"") + "\"";
    }

}
