namespace VeterinerKlinik.Models.Entities;

// Hekimin haftalık çalışma aralığı. Örn: Pazartesi 09:00-12:00
public class MusaitlikSaati
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public DayOfWeek Gun { get; set; }
    public TimeOnly Baslangic { get; set; }
    public TimeOnly Bitis { get; set; }
}
