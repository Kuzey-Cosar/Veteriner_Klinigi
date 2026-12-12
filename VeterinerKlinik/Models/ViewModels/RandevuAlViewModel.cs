using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Models.ViewModels;

public class RandevuAlViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Tarih seçiniz.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    // Aşağıdaki iki alan, uygun saatler listesinden bir saate tıklanınca JavaScript ile doluyor
    [Required(ErrorMessage = "Listeden bir hekim ve saat seçiniz.")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Listeden bir hekim ve saat seçiniz.")]
    [RegularExpression(@"^\d{2}:\d{2}$", ErrorMessage = "Saat formatı hatalı.")]
    public string? Saat { get; set; }

    // Form açılır listeleri
    public List<EvcilHayvan> Hayvanlarim { get; set; } = new();
    public List<Hizmet> Hizmetler { get; set; } = new();
}
