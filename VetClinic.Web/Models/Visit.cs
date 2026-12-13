using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models;

public enum VisitStatus
{
    [Display(Name = "Заплановано")] Scheduled,
    [Display(Name = "Завершено")] Completed,
    [Display(Name = "Скасовано")] Cancelled
}

public class Visit : IEntity
{
    public int Id { get; set; }

    [Display(Name = "Тварина")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть тварину")]
    public int PetId { get; set; }

    [Display(Name = "Лікар")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть лікаря")]
    public int VetId { get; set; }

    [Display(Name = "Початок")]
    public DateTime Start { get; set; } = DateTime.Today.AddDays(1).AddHours(9);

    [Display(Name = "Ціна, грн")]
    [Range(1, 100000, ErrorMessage = "Ціна від 1 до 100000 грн")]
    public decimal Price { get; set; } = 500;

    [Display(Name = "Статус")]
    public VisitStatus Status { get; set; } = VisitStatus.Scheduled;

    [Display(Name = "Штраф за скасування, грн")]
    public decimal CancellationFee { get; set; }

    public Pet? Pet { get; set; }
    public Vet? Vet { get; set; }
}
