using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models;

public class Vet : IEntity
{
    public int Id { get; set; }

    [Display(Name = "ПІБ")]
    [Required(ErrorMessage = "Вкажіть ПІБ лікаря")]
    [StringLength(100, ErrorMessage = "ПІБ не довше 100 символів")]
    public string FullName { get; set; } = "";

    [Display(Name = "Спеціалізація")]
    [Required(ErrorMessage = "Вкажіть спеціалізацію")]
    public string Specialization { get; set; } = "";

    public List<Visit> Visits { get; set; } = new();
}
