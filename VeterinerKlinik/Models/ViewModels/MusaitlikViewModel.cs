using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Models.ViewModels;

// Bir hekimin haftalık çalışma saatleri sayfası
public class MusaitlikViewModel
{
    public Veteriner Veteriner { get; set; } = null!;
    public Klinik? Klinik { get; set; }
    public List<MusaitlikSaati> Saatler { get; set; } = new();

    // Yeni aralık ekleme formu
    public YeniMusaitlik Yeni { get; set; } = new();
}

public class YeniMusaitlik
{
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; } = new(12, 0);
}
