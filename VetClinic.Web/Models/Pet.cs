using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models;

public class Pet : IEntity
{
    public int Id { get; set; }

    [Display(Name = "Кличка")]
    [Required(ErrorMessage = "Вкажіть кличку")]
    [StringLength(50, ErrorMessage = "Кличка не довша 50 символів")]
    public string Name { get; set; } = "";

    [Display(Name = "Вид")]
    [Required(ErrorMessage = "Вкажіть вид тварини")]
    public string Species { get; set; } = "";

    [Display(Name = "Дата народження")]
    [DataType(DataType.Date)]
    public DateTime BirthDate { get; set; } = DateTime.Today;

    [Display(Name = "Власник")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть власника")]
    public int OwnerId { get; set; }

    public Owner? Owner { get; set; }
    public List<Visit> Visits { get; set; } = new();
}
