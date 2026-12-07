using System.IO;
using Microsoft.AspNetCore.Hosting;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using HR.Data;
using HR.Models;
using System.Text;

namespace HR.Controllers;

public class PersonelController : Controller
{
    private readonly IWebHostEnvironment _env;
    private readonly PersonelRepository _personelRepo;
    private readonly DepartmanRepository _departmanRepo;

    public PersonelController(
    PersonelRepository personelRepo,
    DepartmanRepository departmanRepo,
    IWebHostEnvironment env)
    {
        _personelRepo = personelRepo;
        _departmanRepo = departmanRepo;
        _env = env;
    }

    private long KullaniciIdGetir()
    {
        return Convert.ToInt64(
            User.FindFirstValue(ClaimTypes.NameIdentifier));
    }

    private void DepartmanListesiniHazirla(long? secili = null)
    {
        var departmanlar = _departmanRepo.TumunuGetir(KullaniciIdGetir());

        var liste = departmanlar.Select(d => new
        {
            Id = d.DepartmanId,
            Ad = d.DepartmanAd
        }).ToList();

        ViewBag.Departmanlar = new SelectList(
            liste,
            "Id",
            "Ad",
            secili
        );
    }

    public IActionResult Index(
        string aramaKelimesi,
        long? departmanId,
        string cinsiyet,
        int sayfa = 1)
    {
        int sayfaBoyutu = 5;
        long kullaniciId = KullaniciIdGetir();

        int toplamKayit = _personelRepo.PersonelSayisiGetir(
    aramaKelimesi,
    kullaniciId,
    departmanId,
    cinsiyet);

        sayfa = Math.Max(1, sayfa);

        int toplamSayfa = (int)Math.Ceiling(
            (double)toplamKayit / sayfaBoyutu);

        if (toplamSayfa > 0 && sayfa > toplamSayfa)
        {
            sayfa = toplamSayfa;
        }

        List<Personel> personeller =
            _personelRepo.AramaVeSayfalamaIleGetir(
                aramaKelimesi,
                sayfa,
                sayfaBoyutu,
                kullaniciId,
                departmanId,
                cinsiyet);

        ViewBag.AramaKelimesi = aramaKelimesi;
        ViewBag.DepartmanId = departmanId;
        ViewBag.Cinsiyet = cinsiyet;

        ViewBag.Departmanlar = new SelectList(
            _departmanRepo.TumunuGetir(kullaniciId),
            "DepartmanId",
            "DepartmanAd",
            departmanId
        );

        ViewBag.MevcutSayfa = sayfa;
        ViewBag.ToplamSayfa = toplamSayfa;
        ViewBag.ToplamKayit = toplamKayit;

        return View(personeller);
    }

    public IActionResult Pasifler()
    {
        long kullaniciId = KullaniciIdGetir();

        var personeller = _personelRepo.PasifleriGetir(kullaniciId);

        return View(personeller);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult GeriYukle(long id)
    {
        long kullaniciId = KullaniciIdGetir();

        bool sonuc = _personelRepo.AktifYap(id, kullaniciId);

        if (sonuc)
        {
            TempData["Basarili"] = "Personel yeniden aktifleştirildi.";
        }
        else
        {
            TempData["Uyari"] =
                "Personelin bağlı olduğu departman pasif durumda. Önce departmanı geri yükleyin.";
        }

        return RedirectToAction("Pasifler");
    }

    private void TarihKontrolleri(Personel personel)
    {
        DateTime bugun = DateTime.Today;

        if (personel.PersonelDogumTarihi == default)
        {
            ModelState.AddModelError(
                nameof(personel.PersonelDogumTarihi),
                "Doğum tarihi zorunludur.");
        }
        else if (personel.PersonelDogumTarihi.Date > bugun)
        {
            ModelState.AddModelError(
                nameof(personel.PersonelDogumTarihi),
                "Doğum tarihi gelecekte olamaz.");
        }

        if (personel.PersonelIseGirisTarihi == default)
        {
            ModelState.AddModelError(
                nameof(personel.PersonelIseGirisTarihi),
                "İşe giriş tarihi zorunludur.");
        }
        else if (personel.PersonelIseGirisTarihi.Date > bugun)
        {
            ModelState.AddModelError(
                nameof(personel.PersonelIseGirisTarihi),
                "İşe giriş tarihi gelecekte olamaz.");
        }

        if (personel.PersonelDogumTarihi != default &&
            personel.PersonelIseGirisTarihi != default &&
            personel.PersonelIseGirisTarihi.Date < personel.PersonelDogumTarihi.Date)
        {
            ModelState.AddModelError(
                nameof(personel.PersonelIseGirisTarihi),
                "İşe giriş tarihi doğum tarihinden önce olamaz.");
        }
    }

    public IActionResult Create()
    {
        DepartmanListesiniHazirla();
        return View(new Personel
        {
            PersonelIseGirisTarihi = DateTime.Today
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(Personel personel)
    {
        TarihKontrolleri(personel);
        if (!ModelState.IsValid)
        {
            DepartmanListesiniHazirla(personel.DepartmanId);
            return View(personel);
        }

        try
        {
            long kullaniciId = KullaniciIdGetir();

            personel.FotografYolu = FotografKaydet(
                personel.FotografDosyasi,
                kullaniciId
            );

            if (!ModelState.IsValid)
            {
                DepartmanListesiniHazirla(personel.DepartmanId);
                return View(personel);
            }

            _personelRepo.Ekle(personel, kullaniciId);

            TempData["Basarili"] = $"{personel.TamAd} kaydedildi.";
            return RedirectToAction("Index");
        }
        catch (SqlException ex)
        {
            BenzersizlikHatasiniIsle(ex);
            DepartmanListesiniHazirla(personel.DepartmanId);
            return View(personel);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError("", ex.Message);
            DepartmanListesiniHazirla(personel.DepartmanId);
            return View(personel);
        }
    }

    public IActionResult Edit(long id)
    {
        Personel? personel = _personelRepo.IdIleGetir(
            id, KullaniciIdGetir());

        if (personel == null)
        {
            return NotFound();
        }

        DepartmanListesiniHazirla(personel.DepartmanId);
        return View(personel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(Personel personel)
    {
        TarihKontrolleri(personel);
        if (!ModelState.IsValid)
        {
            DepartmanListesiniHazirla(personel.DepartmanId);
            return View(personel);
        }

        try
        {
            long kullaniciId = KullaniciIdGetir();

            Personel? mevcutPersonel = _personelRepo.IdIleGetir(
                personel.PersonelId,
                kullaniciId
            );

            if (mevcutPersonel == null)
                return NotFound();

            if (personel.FotografDosyasi != null &&
                personel.FotografDosyasi.Length > 0)
            {
                string? yeniFotograf = FotografKaydet(
                    personel.FotografDosyasi,
                    kullaniciId
                );

                if (!ModelState.IsValid)
                {
                    DepartmanListesiniHazirla(personel.DepartmanId);
                    return View(personel);
                }

                personel.FotografYolu = yeniFotograf;
            }
            else
            {
                personel.FotografYolu = mevcutPersonel.FotografYolu;
            }

            _personelRepo.Guncelle(personel, kullaniciId);

            if (!string.IsNullOrEmpty(personel.FotografYolu) &&
                !string.IsNullOrEmpty(mevcutPersonel.FotografYolu) &&
                personel.FotografYolu != mevcutPersonel.FotografYolu)
            {
                EskiFotografiSil(mevcutPersonel.FotografYolu, kullaniciId);
            }

            TempData["Basarili"] = $"{personel.TamAd} güncellendi.";
            return RedirectToAction("Index");
        }
        catch (SqlException ex)
        {
            BenzersizlikHatasiniIsle(ex);
            DepartmanListesiniHazirla(personel.DepartmanId);
            return View(personel);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError("", ex.Message);
            DepartmanListesiniHazirla(personel.DepartmanId);
            return View(personel);
        }
    }

    public IActionResult Delete(long id)
    {
        Personel? personel = _personelRepo.IdIleGetir(
            id, KullaniciIdGetir());

        if (personel == null)
        {
            return NotFound();
        }

        return View(personel);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(long id)
    {
        _personelRepo.PasifYap(id, KullaniciIdGetir());

        TempData["Basarili"] = "Personel silindi.";
        return RedirectToAction("Index");
    }

    public IActionResult Details(long id)
    {
        long kullaniciId = KullaniciIdGetir();

        Personel? personel = _personelRepo.IdIleGetir(
            id, kullaniciId);

        if (personel == null)
        {
            return NotFound();
        }

        personel.KullanilanYillikIzin =
            _personelRepo.KullanilanYillikIzinGunSayisi(
                id, kullaniciId, DateTime.Now.Year);

        return View(personel);
    }

    [HttpGet]
    public IActionResult Fotograf(long id)
    {
        long kullaniciId = KullaniciIdGetir();

        Personel? personel = _personelRepo.IdIleGetir(
            id,
            kullaniciId);

        if (personel == null ||
            string.IsNullOrEmpty(personel.FotografYolu))
        {
            return NotFound();
        }

        string dosyaAdi = Path.GetFileName(personel.FotografYolu);

        string tamYol = Path.Combine(
            _env.WebRootPath,
            "uploads",
            "personel",
            kullaniciId.ToString(),
            dosyaAdi);

        if (!System.IO.File.Exists(tamYol))
        {
            return NotFound();
        }

        string uzanti = Path.GetExtension(tamYol).ToLowerInvariant();

        string contentType = uzanti switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };

        return PhysicalFile(tamYol, contentType);
    }

    private string? FotografKaydet(IFormFile? dosya, long kullaniciId)
    {
        if (dosya == null || dosya.Length == 0)
            return null;

        if (dosya.Length > 2 * 1024 * 1024)
        {
            ModelState.AddModelError(
                "FotografDosyasi",
                "Fotoğraf boyutu en fazla 2 MB olabilir."
            );

            return null;
        }

        string uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();

        string[] izinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };

        if (!izinliUzantilar.Contains(uzanti))
        {
            ModelState.AddModelError(
                "FotografDosyasi",
                "Yalnızca JPG, JPEG, PNG ve WEBP dosyaları yüklenebilir."
            );

            return null;
        }

        byte[] imza = new byte[12];

        using (var dosyaAkisi = dosya.OpenReadStream())
        {
            int okunan = dosyaAkisi.Read(imza, 0, imza.Length);

            bool jpeg = okunan >= 3 &&
                        imza[0] == 0xFF &&
                        imza[1] == 0xD8 &&
                        imza[2] == 0xFF;

            bool png = okunan >= 8 &&
                       imza[0] == 0x89 &&
                       imza[1] == 0x50 &&
                       imza[2] == 0x4E &&
                       imza[3] == 0x47;

            bool webp = okunan >= 12 &&
                        imza[0] == 0x52 &&
                        imza[1] == 0x49 &&
                        imza[2] == 0x46 &&
                        imza[3] == 0x46 &&
                        imza[8] == 0x57 &&
                        imza[9] == 0x45 &&
                        imza[10] == 0x42 &&
                        imza[11] == 0x50;

            if (!jpeg && !png && !webp)
            {
                ModelState.AddModelError(
                    "FotografDosyasi",
                    "Seçilen dosya geçerli bir fotoğraf değil."
                );

                return null;
            }
        }

        string klasor = Path.Combine(
            _env.WebRootPath,
            "uploads",
            "personel",
            kullaniciId.ToString()
        );

        Directory.CreateDirectory(klasor);

        string dosyaAdi = Guid.NewGuid().ToString("N") + uzanti;

        string tamYol = Path.Combine(klasor, dosyaAdi);

        using (var stream = new FileStream(tamYol, FileMode.CreateNew))
        {
            dosya.CopyTo(stream);
        }

        return $"/uploads/personel/{kullaniciId}/{dosyaAdi}";
    }

    private void BenzersizlikHatasiniIsle(SqlException ex)
    {
        if ((ex.Number == 2601 || ex.Number == 2627) &&
            (ex.Message.Contains("eposta") ||
             ex.Message.Contains("e_posta")))
        {
            ModelState.AddModelError(
                "PersonelEposta",
                "Bu e-posta adresi başka bir personelde kayıtlı."
            );
        }
        else if ((ex.Number == 2601 || ex.Number == 2627) &&
                 ex.Message.Contains("tc"))
        {
            ModelState.AddModelError(
                "PersonelTc",
                "Bu TC kimlik numarası başka bir personelde kayıtlı."
            );
        }
        else
        {
            ModelState.AddModelError(
                "",
                "Kayıt sırasında bir sorun oluştu. Lütfen tekrar deneyin."
            );
        }
    }

    [HttpGet]
    public IActionResult PersonelleriIndir()
    {
        long kullaniciId = KullaniciIdGetir();

        var personeller = _personelRepo.TumunuGetir(kullaniciId);

        StringBuilder sb = new StringBuilder();

        sb.Append('\uFEFF');

        sb.AppendLine(
            "Ad;Soyad;TC Kimlik No;Doğum Tarihi;Cinsiyet;" +
            "Telefon;E-posta;Pozisyon;Departman;İşe Giriş Tarihi;" +
            "Yıllık İzin Hakkı"
        );

        foreach (var personel in personeller)
        {
            sb.AppendLine(
                $"{CsvAlani(personel.PersonelAd)};" +
                $"{CsvAlani(personel.PersonelSoyad)};" +
                $"{CsvAlani(personel.PersonelTc)};" +
                $"{personel.PersonelDogumTarihi:dd.MM.yyyy};" +
                $"{CsvAlani(personel.PersonelCinsiyet)};" +
                $"{CsvAlani(personel.PersonelTelefon)};" +
                $"{CsvAlani(personel.PersonelEposta)};" +
                $"{CsvAlani(personel.PersonelPozisyon)};" +
                $"{CsvAlani(personel.DepartmanAdi)};" +
                $"{personel.PersonelIseGirisTarihi:dd.MM.yyyy};" +
                $"{personel.YillikIzinHakki}"
            );
        }

        return File(
            Encoding.UTF8.GetBytes(sb.ToString()),
            "text/csv",
            "personel_listesi.csv"
        );
    }

    private string CsvAlani(string? deger)
    {
        return "\"" + (deger ?? "").Replace("\"", "\"\"") + "\"";
    }

    private void EskiFotografiSil(string fotografYolu, long kullaniciId)
    {
        string beklenenKlasor = $"/uploads/personel/{kullaniciId}/";

        if (!fotografYolu.StartsWith(
            beklenenKlasor,
            StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string dosyaAdi = Path.GetFileName(fotografYolu);

        string tamYol = Path.Combine(
            _env.WebRootPath,
            "uploads",
            "personel",
            kullaniciId.ToString(),
            dosyaAdi);

        if (System.IO.File.Exists(tamYol))
        {
            System.IO.File.Delete(tamYol);
        }
    }
}
