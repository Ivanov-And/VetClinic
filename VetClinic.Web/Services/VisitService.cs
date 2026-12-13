using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Services;

public class VisitService : IVisitService
{
    private static readonly TimeSpan Slot = TimeSpan.FromMinutes(BookingRules.SlotMinutes);

    private readonly IRepository<Visit> _visits;
    private readonly IRepository<Pet> _pets;
    private readonly IRepository<Vet> _vets;
    private readonly IClock _clock;

    public VisitService(IRepository<Visit> visits, IRepository<Pet> pets, IRepository<Vet> vets, IClock clock)
    {
        _visits = visits;
        _pets = pets;
        _vets = vets;
        _clock = clock;
    }

    public async Task<ServiceResult> BookAsync(Visit visit)
    {
        var pet = await _pets.GetByIdAsync(visit.PetId);
        if (pet is null) return ServiceResult.Fail("Тварину не знайдено");

        var check = await ValidateSlotAsync(visit, ignoreVisitId: null);
        if (!check.Success) return check;

        if (await CompletedVisitsOfOwnerAsync(pet.OwnerId) >= BookingRules.LoyaltyCompletedVisits)
            visit.Price = Math.Round(visit.Price * (1 - BookingRules.LoyaltyDiscount), 2);

        visit.Status = VisitStatus.Scheduled;
        visit.CancellationFee = 0;
        await _visits.AddAsync(visit);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RescheduleAsync(Visit input)
    {
        var existing = await _visits.GetByIdAsync(input.Id);
        if (existing is null) return ServiceResult.Fail("Візит не знайдено");
        if (existing.Status != VisitStatus.Scheduled)
            return ServiceResult.Fail("Змінювати можна лише заплановані візити");
        if (await _pets.GetByIdAsync(input.PetId) is null) return ServiceResult.Fail("Тварину не знайдено");

        var check = await ValidateSlotAsync(input, ignoreVisitId: input.Id);
        if (!check.Success) return check;

        existing.PetId = input.PetId;
        existing.VetId = input.VetId;
        existing.Start = input.Start;
        existing.Price = input.Price;
        await _visits.UpdateAsync(existing);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CancelAsync(int visitId)
    {
        var visit = await _visits.GetByIdAsync(visitId);
        if (visit is null) return ServiceResult.Fail("Візит не знайдено");
        if (visit.Status != VisitStatus.Scheduled)
            return ServiceResult.Fail("Скасувати можна лише запланований візит");

        var timeLeft = visit.Start - _clock.Now;
        visit.CancellationFee = timeLeft < TimeSpan.FromHours(BookingRules.FreeCancelHours)
        ? Math.Round(visit.Price * BookingRules.LateCancelFeeRate, 2)
            : 0;
        visit.Status = VisitStatus.Cancelled;
        await _visits.UpdateAsync(visit);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CompleteAsync(int visitId)
    {
        var visit = await _visits.GetByIdAsync(visitId);
        if (visit is null) return ServiceResult.Fail("Візит не знайдено");
        if (visit.Status != VisitStatus.Scheduled)
            return ServiceResult.Fail("Завершити можна лише запланований візит");

        visit.Status = VisitStatus.Completed;
        await _visits.UpdateAsync(visit);
        return ServiceResult.Ok();
    }

    private async Task<ServiceResult> ValidateSlotAsync(Visit visit, int? ignoreVisitId)
    {
        if (await _vets.GetByIdAsync(visit.VetId) is null) return ServiceResult.Fail("Лікаря не знайдено");

        if (visit.Start < _clock.Now) return ServiceResult.Fail("Не можна записати візит у минулому");

        var end = visit.Start + Slot;
        var open = TimeSpan.FromHours(BookingRules.OpenHour);
        var close = TimeSpan.FromHours(BookingRules.CloseHour);
        if (visit.Start.TimeOfDay < open || end.Date != visit.Start.Date || end.TimeOfDay > close)
            return ServiceResult.Fail(
                $"Клініка працює з {BookingRules.OpenHour}:00 до {BookingRules.CloseHour}:00; візит триває {BookingRules.SlotMinutes} хв");

        var sameVetActive = (await _visits.GetAllAsync())
            .Where(v => v.VetId == visit.VetId && v.Status != VisitStatus.Cancelled && v.Id != ignoreVisitId)
            .ToList();

        if (sameVetActive.Any(v => v.Start < end && visit.Start < v.Start + Slot))
            return ServiceResult.Fail("Лікар уже має візит у цей час");

        if (sameVetActive.Count(v => v.Start.Date == visit.Start.Date) >= BookingRules.MaxVisitsPerVetPerDay)
            return ServiceResult.Fail($"Лікар уже має {BookingRules.MaxVisitsPerVetPerDay} візитів на цей день");

        return ServiceResult.Ok();
    }

    private async Task<int> CompletedVisitsOfOwnerAsync(int ownerId)
    {
        var petIds = (await _pets.GetAllAsync()).Where(p => p.OwnerId == ownerId).Select(p => p.Id).ToHashSet();
        return (await _visits.GetAllAsync()).Count(v => v.Status == VisitStatus.Completed && petIds.Contains(v.PetId));
    }
}
