using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using HR.Data;
using HR.Models;
using System.Text;

namespace HR.Controllers;

public class IzinController : Controller
{
    private readonly IzinRepository _izinRepo;
    private readonly PersonelRepository _personelRepo;
    private readonly DepartmanRepository _departmanRepo;

    public IzinController(
    IzinRepository izinRepo,
    PersonelRepository personelRepo,
    DepartmanRepository departmanRepo)
    {
        _izinRepo = izinRepo;
        _personelRepo = personelRepo;
        _departmanRepo = departmanRepo;
    }

    private long KullaniciIdGetir()
    {
        return Convert.ToInt64(
            User.FindFirstValue(ClaimTypes.NameIdentifier));
    }

    private void PersonelListesiniHazirla(long? secili = null)
    {
        var personeller = _personelRepo.TumunuGetir(KullaniciIdGetir());

        ViewBag.Personeller = new SelectList(
            personeller,
            "PersonelId",
            "TamAd",
            secili
        );
    }

    public IActionResult Index(
    string? arama,
    string? departman,
    string? izinTipi,
    string? durum)
    {
        long kullaniciId = KullaniciIdGetir();

        var liste = _izinRepo.TumunuGetir(
            kullaniciId,
            arama,
            departman,
            izinTipi,
            durum);

        ViewBag.Arama = arama;
        ViewBag.Departman = departman;
        ViewBag.Departmanlar = _departmanRepo.TumunuGetir(kullaniciId);
        ViewBag.IzinTipi = izinTipi;
        ViewBag.Durum = durum;

        return View(liste);
    }

    public IActionResult Create()
    {
        PersonelListesiniHazirla();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(Izin izin)
    {

        string[] izinTipleri =
{
    "Yıllık",
    "Mazeret",
    "Hastalık",
    "Ücretsiz"
};

        if (!izinTipleri.Contains(izin.IzinTipi))
        {
            ModelState.AddModelError(
                "IzinTipi",
                "Geçerli bir izin tipi seçmelisiniz.");
        }
        if (izin.BitisTarihi < izin.BaslangicTarihi)
        {
            ModelState.AddModelError(
                "BitisTarihi",
                "Bitiş tarihi başlangıç tarihinden önce olamaz.");
        }

        if (_izinRepo.TarihAraligindaIzinVarMi(
    izin.PersonelId,
    izin.BaslangicTarihi,
    izin.BitisTarihi,
    KullaniciIdGetir()))
        {
            ModelState.AddModelError(
                "BaslangicTarihi",
                "Bu personelin seçilen tarihler arasında başka bir izni bulunuyor.");
        }

        if (!ModelState.IsValid)
        {
            PersonelListesiniHazirla(izin.PersonelId);
            return View(izin);
        }

        int hesaplananGun = 0;

        for (DateTime tarih = izin.BaslangicTarihi.Date;
             tarih <= izin.BitisTarihi.Date;
             tarih = tarih.AddDays(1))
        {
            if (tarih.DayOfWeek != DayOfWeek.Saturday &&
                tarih.DayOfWeek != DayOfWeek.Sunday)
            {
                hesaplananGun++;
            }
        }

        izin.GunSayisi = hesaplananGun;

        if (izin.IzinTipi == "Yıllık")
        {
            long kullaniciId = KullaniciIdGetir();

            Personel? personel = _personelRepo.IdIleGetir(
                izin.PersonelId,
                kullaniciId);

            if (personel == null)
            {
                ModelState.AddModelError(
                    "PersonelId",
                    "Seçilen personel bulunamadı.");

                PersonelListesiniHazirla(izin.PersonelId);
                return View(izin);
            }

            int ayrilmisIzinGun = _izinRepo.AyrilmisYillikIzinGunSayisi(
    izin.PersonelId,
    kullaniciId,
    izin.BaslangicTarihi.Year);

            int kalanIzinGun = personel.YillikIzinHakki - ayrilmisIzinGun;

            if (izin.GunSayisi > kalanIzinGun)
            {
                ModelState.AddModelError(
                    "GunSayisi",
                    $"Personelin kalan yıllık izin hakkı {Math.Max(0, kalanIzinGun)} gündür.");

                PersonelListesiniHazirla(izin.PersonelId);
                return View(izin);
            }
        }

        if (izin.GunSayisi <= 0)
        {
            ModelState.AddModelError(
                "BitisTarihi",
                "Seçilen tarih aralığında geçerli bir iş günü bulunmuyor.");

            PersonelListesiniHazirla(izin.PersonelId);
            return View(izin);
        }

        izin.Durum = "Beklemede";

        try
        {
            _izinRepo.Ekle(izin, KullaniciIdGetir());

            TempData["Basarili"] = $"\"{izin.IzinTipi}\" izni eklendi.";
            return RedirectToAction("Index");
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError("", ex.Message);
            PersonelListesiniHazirla(izin.PersonelId);
            return View(izin);
        }
    }

    public IActionResult Edit(long id)
    {
        Izin? izin = _izinRepo.IdIleGetir(id, KullaniciIdGetir());

        if (izin == null)
            return NotFound();

        PersonelListesiniHazirla(izin.PersonelId);
        return View(izin);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(Izin izin)
    {
        string[] izinTipleri =
{
    "Yıllık",
    "Mazeret",
    "Hastalık",
    "Ücretsiz"
};

        if (!izinTipleri.Contains(izin.IzinTipi))
        {
            ModelState.AddModelError(
                "IzinTipi",
                "Geçerli bir izin tipi seçmelisiniz.");
        }
        if (izin.BitisTarihi < izin.BaslangicTarihi)
        {
            ModelState.AddModelError(
                "BitisTarihi",
                "Bitiş tarihi başlangıç tarihinden önce olamaz.");
        }

        if (_izinRepo.TarihAraligindaIzinVarMi(
    izin.PersonelId,
    izin.BaslangicTarihi,
    izin.BitisTarihi,
    KullaniciIdGetir(),
    izin.IzinId))
        {
            ModelState.AddModelError(
                "BaslangicTarihi",
                "Bu personelin seçilen tarihler arasında başka bir izni bulunuyor.");
        }

        if (!ModelState.IsValid)
        {
            PersonelListesiniHazirla(izin.PersonelId);
            return View(izin);
        }

        int hesaplananGun = 0;

        for (DateTime tarih = izin.BaslangicTarihi.Date;
             tarih <= izin.BitisTarihi.Date;
             tarih = tarih.AddDays(1))
        {
            if (tarih.DayOfWeek != DayOfWeek.Saturday &&
                tarih.DayOfWeek != DayOfWeek.Sunday)
            {
                hesaplananGun++;
            }
        }

        izin.GunSayisi = hesaplananGun;

        if (izin.IzinTipi == "Yıllık")
        {
            long kullaniciId = KullaniciIdGetir();

            Personel? personel = _personelRepo.IdIleGetir(
                izin.PersonelId,
                kullaniciId);

            if (personel == null)
            {
                ModelState.AddModelError(
                    "PersonelId",
                    "Seçilen personel bulunamadı.");

                PersonelListesiniHazirla(izin.PersonelId);
                return View(izin);
            }

            int ayrilmisIzinGun = _izinRepo.AyrilmisYillikIzinGunSayisi(
    izin.PersonelId,
    kullaniciId,
    izin.BaslangicTarihi.Year,
    izin.IzinId);

            int kalanIzinGun = personel.YillikIzinHakki - ayrilmisIzinGun;

            if (izin.GunSayisi > kalanIzinGun)
            {
                ModelState.AddModelError(
                    "GunSayisi",
                    $"Personelin kalan yıllık izin hakkı {Math.Max(0, kalanIzinGun)} gündür.");

                PersonelListesiniHazirla(izin.PersonelId);
                return View(izin);
            }
        }

        if (izin.GunSayisi <= 0)
        {
            ModelState.AddModelError(
                "BitisTarihi",
                "Seçilen tarih aralığında geçerli bir iş günü bulunmuyor.");

            PersonelListesiniHazirla(izin.PersonelId);
            return View(izin);
        }

        try
        {
            _izinRepo.Guncelle(izin, KullaniciIdGetir());

            TempData["Basarili"] = "İzin güncellendi.";
            return RedirectToAction("Index");
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError("", ex.Message);
            PersonelListesiniHazirla(izin.PersonelId);
            return View(izin);
        }
    }

    public IActionResult Details(long id)
    {
        Izin? izin = _izinRepo.IdIleGetir(id, KullaniciIdGetir());

        if (izin == null)
            return NotFound();

        return View(izin);
    }

    public IActionResult Delete(long id)
    {
        Izin? izin = _izinRepo.IdIleGetir(id, KullaniciIdGetir());

        if (izin == null)
            return NotFound();

        return View(izin);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(long id)
    {
        _izinRepo.PasifYap(id, KullaniciIdGetir());

        TempData["Basarili"] = "İzin silindi.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Onayla(long id)
    {
        long kullaniciId = KullaniciIdGetir();

        Izin? izin = _izinRepo.IdIleGetir(id, kullaniciId);

        if (izin == null)
        {
            TempData["Uyari"] = "İzin bulunamadı.";
            return RedirectToAction("Index");
        }

        bool cakismaVarMi = _izinRepo.TarihAraligindaIzinVarMi(
            izin.PersonelId,
            izin.BaslangicTarihi,
            izin.BitisTarihi,
            kullaniciId,
            izin.IzinId);

        if (cakismaVarMi)
        {
            TempData["Uyari"] =
                "Bu izin onaylanamadı. Personelin aynı tarih aralığında başka bir izni bulunuyor.";

            return RedirectToAction("Index");
        }

        if (izin.IzinTipi == "Yıllık")
        {
            Personel? personel = _personelRepo.IdIleGetir(
                izin.PersonelId,
                kullaniciId);

            if (personel == null)
            {
                TempData["Uyari"] = "Personel bulunamadı.";
                return RedirectToAction("Index");
            }

            int ayrilmisIzinGun = _izinRepo.AyrilmisYillikIzinGunSayisi(
                izin.PersonelId,
                kullaniciId,
                izin.BaslangicTarihi.Year,
                izin.IzinId);

            int kalanIzinGun = personel.YillikIzinHakki - ayrilmisIzinGun;

            if (izin.GunSayisi > kalanIzinGun)
            {
                TempData["Uyari"] =
                    $"İzin onaylanamadı. Personelin kalan yıllık izin hakkı {Math.Max(0, kalanIzinGun)} gündür.";

                return RedirectToAction("Index");
            }
        }

        bool sonuc = _izinRepo.Onayla(id, kullaniciId);

        if (sonuc)
            TempData["Basarili"] = "İzin onaylandı.";
        else
            TempData["Uyari"] = "İzin bulunamadı veya beklemede değil.";

        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Reddet(long id)
    {
        bool sonuc = _izinRepo.Reddet(id, KullaniciIdGetir());

        if (sonuc)
            TempData["Basarili"] = "İzin reddedildi.";
        else
            TempData["Uyari"] = "İzin bulunamadı veya beklemede değil.";

        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult BeklemeyeAl(long id)
    {
        long kullaniciId = KullaniciIdGetir();

        Izin? izin = _izinRepo.IdIleGetir(id, kullaniciId);

        if (izin == null)
        {
            TempData["Uyari"] = "İzin bulunamadı.";
            return RedirectToAction("Index");
        }

        bool cakismaVarMi = _izinRepo.TarihAraligindaIzinVarMi(
            izin.PersonelId,
            izin.BaslangicTarihi,
            izin.BitisTarihi,
            kullaniciId,
            izin.IzinId);

        if (cakismaVarMi)
        {
            TempData["Uyari"] =
                "İzin tekrar beklemeye alınamadı. Personelin aynı tarih aralığında başka bir izni bulunuyor.";

            return RedirectToAction("Index");
        }

        if (izin.IzinTipi == "Yıllık")
        {
            Personel? personel = _personelRepo.IdIleGetir(
                izin.PersonelId,
                kullaniciId);

            if (personel == null)
            {
                TempData["Uyari"] = "Personel bulunamadı.";
                return RedirectToAction("Index");
            }

            int ayrilmisIzinGun = _izinRepo.AyrilmisYillikIzinGunSayisi(
                izin.PersonelId,
                kullaniciId,
                izin.BaslangicTarihi.Year,
                izin.IzinId);

            int kalanIzinGun = personel.YillikIzinHakki - ayrilmisIzinGun;

            if (izin.GunSayisi > kalanIzinGun)
            {
                TempData["Uyari"] =
                    $"İzin tekrar beklemeye alınamadı. Personelin kalan yıllık izin hakkı {Math.Max(0, kalanIzinGun)} gündür.";

                return RedirectToAction("Index");
            }
        }

        bool sonuc = _izinRepo.BeklemeyeAl(id, kullaniciId);

        if (sonuc)
            TempData["Basarili"] = "İzin tekrar beklemeye alındı.";
        else
            TempData["Uyari"] = "İzin bulunamadı veya durumu değiştirilemez.";

        return RedirectToAction("Index");
    }

    public IActionResult Pasifler()
    {
        long kullaniciId = KullaniciIdGetir();

        var izinler = _izinRepo.PasifleriGetir(kullaniciId);

        return View(izinler);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult GeriYukle(long id)
    {
        long kullaniciId = Convert.ToInt64(
            User.FindFirstValue(ClaimTypes.NameIdentifier));

        Izin? izin = _izinRepo.PasifIdIleGetir(id, kullaniciId);

        if (izin == null)
        {
            return NotFound();
        }

        if (izin.Durum == "Beklemede" || izin.Durum == "Onaylandı")
        {
            bool tarihCakismasi = _izinRepo.TarihAraligindaIzinVarMi(
                izin.PersonelId,
                izin.BaslangicTarihi,
                izin.BitisTarihi,
                kullaniciId);

            if (tarihCakismasi)
            {
                TempData["Hata"] =
                    "Bu personelin aynı tarih aralığında başka bir aktif izni bulunduğu için kayıt geri yüklenemedi.";

                return RedirectToAction("Pasifler");
            }
        }

        if (izin.IzinTipi == "Yıllık" &&
            (izin.Durum == "Beklemede" || izin.Durum == "Onaylandı"))
        {
            Personel? personel = _personelRepo.IdIleGetir(
                izin.PersonelId,
                kullaniciId);

            if (personel == null)
            {
                return NotFound();
            }

            int ayrilmisIzinGun = _izinRepo.AyrilmisYillikIzinGunSayisi(
                izin.PersonelId,
                kullaniciId,
                izin.BaslangicTarihi.Year);

            if (ayrilmisIzinGun + izin.GunSayisi > personel.YillikIzinHakki)
            {
                TempData["Hata"] =
                    "Personelin yıllık izin hakkı yetersiz olduğu için kayıt geri yüklenemedi.";

                return RedirectToAction("Pasifler");
            }
        }

        bool sonuc = _izinRepo.AktifYap(id, kullaniciId);

        if (sonuc)
        {
            TempData["Mesaj"] = "İzin kaydı başarıyla geri yüklendi.";
        }
        else
        {
            TempData["Hata"] = "İzin kaydı geri yüklenemedi.";
        }

        return RedirectToAction("Pasifler");
    }

    [HttpGet]
    public IActionResult IzinleriIndir()
    {
        var izinler = _izinRepo.TumunuGetir(KullaniciIdGetir());

        StringBuilder sb = new StringBuilder();
        sb.Append('\uFEFF');

        sb.AppendLine(
            "Personel;Departman;İzin Tipi;Başlangıç Tarihi;Bitiş Tarihi;Gün Sayısı;Durum;Kayıt Tarihi");

        foreach (var izin in izinler)
        {
            sb.AppendLine(
                $"{CsvAlani(izin.PersonelAdSoyad)};" +
                $"{CsvAlani(izin.DepartmanAdi)};" +
                $"{CsvAlani(izin.IzinTipi)};" +
                $"{izin.BaslangicTarihi:dd.MM.yyyy};" +
                $"{izin.BitisTarihi:dd.MM.yyyy};" +
                $"{izin.GunSayisi};" +
                $"{CsvAlani(izin.Durum)};" +
                $"{izin.CreatedDate:dd.MM.yyyy HH:mm}"
            );
        }

        return File(
            Encoding.UTF8.GetBytes(sb.ToString()),
            "text/csv",
            "izin_listesi.csv");
    }

    private string CsvAlani(string? deger)
    {
        return "\"" + (deger ?? "").Replace("\"", "\"\"") + "\"";
    }
}
