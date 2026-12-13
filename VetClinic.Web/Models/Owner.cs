using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models;

public class Owner : IEntity
{
    public int Id { get; set; }

    [Display(Name = "ПІБ")]
    [Required(ErrorMessage = "Вкажіть ПІБ власника")]
    [StringLength(100, ErrorMessage = "ПІБ не довше 100 символів")]
    public string FullName { get; set; } = "";

    [Display(Name = "Телефон")]
    [Required(ErrorMessage = "Вкажіть телефон")]
    [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Телефон у форматі +380XXXXXXXXX")]
    public string Phone { get; set; } = "";

    [Display(Name = "Email")]
    [EmailAddress(ErrorMessage = "Некоректний email")]
    public string? Email { get; set; }

    public List<Pet> Pets { get; set; } = new();
}
