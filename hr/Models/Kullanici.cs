using System.ComponentModel.DataAnnotations;

namespace HR.Models;

public class Kullanici
{
    public long KullaniciId { get; set; }
    public string KullaniciAdi { get; set; } = "";
    public string SifreHash { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public DateTime CreatedDate { get; set; }
    public bool AktifMi { get; set; } = true;
}

public class GirisViewModel
{
    [Required(ErrorMessage = "Kullanıcı adı gerekli.")]
    [Display(Name = "Kullanıcı adı")]
    public string KullaniciAdi { get; set; } = "";

    [Required(ErrorMessage = "Şifre gerekli.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = "";

    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }
}

public class KayitViewModel
{
    [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Kullanıcı adı en fazla 100 karakter olabilir.")]
    public string KullaniciAdi { get; set; } = "";

    [Required(ErrorMessage = "Yetkili adı soyadı zorunludur.")]
    [StringLength(100)]
    public string AdSoyad { get; set; } = "";

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [MinLength(6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    public string Sifre { get; set; } = "";

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler birbiriyle eşleşmiyor.")]
    [DataType(DataType.Password)]
    public string SifreTekrar { get; set; } = "";
}