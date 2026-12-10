using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Models.ViewModels;

// Veteriner ekleme/düzenleme formu. Hekim bilgisi + giriş hesabı + uzmanlık ve hizmet seçimi
public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "Giriş e-postası zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "Giriş E-postası")]
    public string Email { get; set; } = string.Empty;

    // Eklerken zorunlu, düzenlerken boş bırakılırsa şifre değişmez (controller'da kontrol ediliyor)
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> SeciliUzmanliklar { get; set; } = new();

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SeciliHizmetler { get; set; } = new();

    // Formda checkbox listelerini doldurmak için
    public List<Uzmanlik> TumUzmanliklar { get; set; } = new();
    public List<Hizmet> TumHizmetler { get; set; } = new();
}
