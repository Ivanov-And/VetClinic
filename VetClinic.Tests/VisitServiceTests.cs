using System.Linq.Expressions;
using Moq;
using VetClinic.Web.Data;
using VetClinic.Web.Models;
using VetClinic.Web.Services;
using Xunit;

namespace VetClinic.Tests;

public class VisitServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 14, 12, 0, 0);

    private readonly Mock<IRepository<Visit>> _visits = new();
    private readonly Mock<IRepository<Pet>> _pets = new();
    private readonly Mock<IRepository<Vet>> _vets = new();
    private readonly Mock<IClock> _clock = new();

    private readonly List<Visit> _stored = new();
    private readonly List<Pet> _petList = new()
    {
        new Pet { Id = 1, OwnerId = 10 },
        new Pet { Id = 2, OwnerId = 11 },
    };
    private readonly List<Vet> _vetList = new() { new Vet { Id = 1 }, new Vet { Id = 2 } };

    private readonly VisitService _service;

    public VisitServiceTests()
    {
        _clock.Setup(c => c.Now).Returns(Now);

        _pets.Setup(r => r.GetByIdAsync(It.IsAny<int>()))
             .Returns((int id) => Task.FromResult(_petList.FirstOrDefault(p => p.Id == id)));
        _pets.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Pet, object?>>[]>()))
             .Returns(() => Task.FromResult(_petList.ToList()));

        _vets.Setup(r => r.GetByIdAsync(It.IsAny<int>()))
             .Returns((int id) => Task.FromResult(_vetList.FirstOrDefault(v => v.Id == id)));

        _visits.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Visit, object?>>[]>()))
               .Returns(() => Task.FromResult(_stored.ToList()));
        _visits.Setup(r => r.GetByIdAsync(It.IsAny<int>()))
               .Returns((int id) => Task.FromResult(_stored.FirstOrDefault(v => v.Id == id)));
        _visits.Setup(r => r.AddAsync(It.IsAny<Visit>()))
               .Callback<Visit>(v => _stored.Add(v))
               .Returns(Task.CompletedTask);
        _visits.Setup(r => r.UpdateAsync(It.IsAny<Visit>())).Returns(Task.CompletedTask);

        _service = new VisitService(_visits.Object, _pets.Object, _vets.Object, _clock.Object);
    }

    private static DateTime Tomorrow(int hour, int minute = 0) =>
        Now.Date.AddDays(1).AddHours(hour).AddMinutes(minute);

    private static Visit NewVisit(DateTime start, decimal price = 500, int vetId = 1, int petId = 1) =>
        new() { PetId = petId, VetId = vetId, Start = start, Price = price };

    private Visit Seed(int id, DateTime start, int vetId = 1, int petId = 1,
        VisitStatus status = VisitStatus.Scheduled, decimal price = 500)
    {
        var visit = new Visit { Id = id, PetId = petId, VetId = vetId, Start = start, Price = price, Status = status };
        _stored.Add(visit);
        return visit;
    }

    private void SeedCompleted(int count, int petId = 1)
    {
        for (var i = 0; i < count; i++)
            Seed(100 + petId * 10 + i, Now.AddDays(-30 - i), vetId: 2, petId: petId, status: VisitStatus.Completed);
    }

    [Fact]
    public async Task Book_FreeSlot_SavesVisitAsScheduled()
    {
        var visit = NewVisit(Tomorrow(10));

        var result = await _service.BookAsync(visit);

        Assert.True(result.Success);
        Assert.Null(result.Error);
        Assert.Equal(VisitStatus.Scheduled, visit.Status);
        _visits.Verify(r => r.AddAsync(visit), Times.Once);
    }

    [Fact]
    public async Task Book_OverlapsExistingVisit_FailsAndDoesNotSave()
    {
        Seed(1, Tomorrow(10, 0));
        var visit = NewVisit(Tomorrow(10, 15));

        var result = await _service.BookAsync(visit);

        Assert.False(result.Success);
        Assert.Contains("уже має візит", result.Error);
        _visits.Verify(r => r.AddAsync(It.IsAny<Visit>()), Times.Never);
    }

    [Fact]
    public async Task Book_StartsExactlyWhenPreviousVisitEnds_Succeeds()
    {
        Seed(1, Tomorrow(10, 0));

        var result = await _service.BookAsync(NewVisit(Tomorrow(10, 30)));

        Assert.True(result.Success);
    }

    [Fact]
    public async Task Book_OverlapsByOneMinute_Fails()
    {
        Seed(1, Tomorrow(10, 0));

        var result = await _service.BookAsync(NewVisit(Tomorrow(10, 29)));

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Book_SameTimeButCancelledVisit_Succeeds()
    {
        Seed(1, Tomorrow(10), status: VisitStatus.Cancelled);

        var result = await _service.BookAsync(NewVisit(Tomorrow(10)));

        Assert.True(result.Success);
    }

    [Fact]
    public async Task Book_SameTimeButAnotherVet_Succeeds()
    {
        Seed(1, Tomorrow(10), vetId: 2);

        var result = await _service.BookAsync(NewVisit(Tomorrow(10), vetId: 1));

        Assert.True(result.Success);
    }

    [Theory]
    [InlineData(9, 0)]
    [InlineData(12, 0)]
    [InlineData(17, 30)]
    public async Task Book_InsideWorkingHours_Succeeds(int hour, int minute)
    {
        var result = await _service.BookAsync(NewVisit(Tomorrow(hour, minute)));

        Assert.True(result.Success);
    }

    [Theory]
    [InlineData(8, 59)]
    [InlineData(17, 31)]
    [InlineData(20, 0)]
    public async Task Book_OutsideWorkingHours_Fails(int hour, int minute)
    {
        var result = await _service.BookAsync(NewVisit(Tomorrow(hour, minute)));

        Assert.False(result.Success);
        Assert.Contains("працює з 9:00 до 18:00", result.Error);
    }

    [Fact]
    public async Task Book_OneMinuteInThePast_Fails()
    {
        var result = await _service.BookAsync(NewVisit(Now.AddMinutes(-1)));

        Assert.False(result.Success);
        Assert.Contains("минулому", result.Error);
    }

    [Fact]
    public async Task Book_StartsExactlyNow_Succeeds()
    {
        var result = await _service.BookAsync(NewVisit(Now));

        Assert.True(result.Success);
    }

    [Fact]
    public async Task Book_UnknownPet_Fails()
    {
        var result = await _service.BookAsync(NewVisit(Tomorrow(10), petId: 99));

        Assert.False(result.Success);
        Assert.Equal("Тварину не знайдено", result.Error);
    }

    [Fact]
    public async Task Book_UnknownVet_Fails()
    {
        var result = await _service.BookAsync(NewVisit(Tomorrow(10), vetId: 99));

        Assert.False(result.Success);
        Assert.Equal("Лікаря не знайдено", result.Error);
    }

    private void FillDay(int count)
    {
        for (var i = 0; i < count; i++)
            Seed(i + 1, Tomorrow(9).AddMinutes(30 * i));
    }

    [Fact]
    public async Task Book_EighthVisitOfTheDay_Succeeds()
    {
        FillDay(7);

        var result = await _service.BookAsync(NewVisit(Tomorrow(13)));

        Assert.True(result.Success);
    }

    [Fact]
    public async Task Book_NinthVisitOfTheDay_Fails()
    {
        FillDay(8);

        var result = await _service.BookAsync(NewVisit(Tomorrow(13)));

        Assert.False(result.Success);
        Assert.Contains("8 візитів", result.Error);
    }

    [Fact]
    public async Task Book_FullDayButAnotherDate_Succeeds()
    {
        FillDay(8);

        var result = await _service.BookAsync(NewVisit(Tomorrow(13).AddDays(1)));

        Assert.True(result.Success);
    }

    [Fact]
    public async Task Book_CancelledVisitsDoNotCountToDailyLimit()
    {
        FillDay(8);
        _stored[0].Status = VisitStatus.Cancelled;

        var result = await _service.BookAsync(NewVisit(Tomorrow(13)));

        Assert.True(result.Success);
    }

    [Fact]
    public async Task Book_OwnerWithFiveCompletedVisits_GetsTenPercentDiscount()
    {
        SeedCompleted(5);
        var visit = NewVisit(Tomorrow(10), price: 500);

        await _service.BookAsync(visit);

        Assert.Equal(450m, visit.Price);
        _visits.Verify(r => r.AddAsync(It.Is<Visit>(v => v.Price == 450m)), Times.Once);
    }

    [Fact]
    public async Task Book_OwnerWithFourCompletedVisits_PaysFullPrice()
    {
        SeedCompleted(4);
        var visit = NewVisit(Tomorrow(10), price: 500);

        await _service.BookAsync(visit);

        Assert.Equal(500m, visit.Price);
    }

    [Fact]
    public async Task Book_CompletedVisitsOfAnotherOwner_DoNotGiveDiscount()
    {
        SeedCompleted(5, petId: 2);
        var visit = NewVisit(Tomorrow(10), price: 500, petId: 1);

        await _service.BookAsync(visit);

        Assert.NotEqual(450m, visit.Price);
        Assert.Equal(500m, visit.Price);
    }

    [Fact]
    public async Task Book_ScheduledAndCancelledVisitsDoNotCountForDiscount()
    {
        SeedCompleted(4);
        Seed(200, Now.AddDays(-5), vetId: 2, status: VisitStatus.Cancelled);
        Seed(201, Now.AddDays(5), vetId: 2, status: VisitStatus.Scheduled);
        var visit = NewVisit(Tomorrow(10), price: 500);

        await _service.BookAsync(visit);

        Assert.Equal(500m, visit.Price);
    }

    [Fact]
    public async Task Book_DiscountIsRoundedToTwoDecimals()
    {
        SeedCompleted(5);
        var visit = NewVisit(Tomorrow(10), price: 99.99m);

        await _service.BookAsync(visit);

        Assert.Equal(89.99m, visit.Price);
    }

    [Fact]
    public async Task Cancel_MoreThan24HoursBefore_IsFree()
    {
        var visit = Seed(1, Now.AddHours(48), price: 500);

        var result = await _service.CancelAsync(1);

        Assert.True(result.Success);
        Assert.Equal(VisitStatus.Cancelled, visit.Status);
        Assert.Equal(0m, visit.CancellationFee);
        _visits.Verify(r => r.UpdateAsync(visit), Times.Once);
    }

    [Fact]
    public async Task Cancel_LessThan24HoursBefore_ChargesHalfOfPrice()
    {
        var visit = Seed(1, Now.AddHours(5), price: 500);

        await _service.CancelAsync(1);

        Assert.Equal(250m, visit.CancellationFee);
        Assert.Equal(VisitStatus.Cancelled, visit.Status);
    }

    [Fact]
    public async Task Cancel_ExactlyTwentyFourHoursBefore_IsFree()
    {
        var visit = Seed(1, Now.AddHours(24), price: 500);

        await _service.CancelAsync(1);

        Assert.Equal(0m, visit.CancellationFee);
    }

    [Fact]
    public async Task Cancel_OneMinuteLessThanTwentyFourHours_ChargesFee()
    {
        var visit = Seed(1, Now.AddHours(24).AddMinutes(-1), price: 500);

        await _service.CancelAsync(1);

        Assert.Equal(250m, visit.CancellationFee);
    }

    [Fact]
    public async Task Cancel_UnknownVisit_FailsWithoutUpdate()
    {
        var result = await _service.CancelAsync(999);

        Assert.False(result.Success);
        Assert.Equal("Візит не знайдено", result.Error);
        _visits.Verify(r => r.UpdateAsync(It.IsAny<Visit>()), Times.Never);
    }

    [Theory]
    [InlineData(VisitStatus.Cancelled)]
    [InlineData(VisitStatus.Completed)]
    public async Task Cancel_NotScheduledVisit_Fails(VisitStatus status)
    {
        var visit = Seed(1, Now.AddHours(5), status: status);

        var result = await _service.CancelAsync(1);

        Assert.False(result.Success);
        Assert.Equal(status, visit.Status);
        Assert.Equal(0m, visit.CancellationFee);
    }

    [Fact]
    public async Task Complete_ScheduledVisit_MarksItCompleted()
    {
        var visit = Seed(1, Now.AddHours(1));

        var result = await _service.CompleteAsync(1);

        Assert.True(result.Success);
        Assert.Equal(VisitStatus.Completed, visit.Status);
    }

    [Fact]
    public async Task Complete_CancelledVisit_Fails()
    {
        var visit = Seed(1, Now.AddHours(1), status: VisitStatus.Cancelled);

        var result = await _service.CompleteAsync(1);

        Assert.False(result.Success);
        Assert.Equal(VisitStatus.Cancelled, visit.Status);
    }

    [Fact]
    public async Task Reschedule_ToFreeSlot_UpdatesVisit()
    {
        var existing = Seed(1, Tomorrow(10));
        var input = new Visit { Id = 1, PetId = 1, VetId = 1, Start = Tomorrow(11), Price = 600 };

        var result = await _service.RescheduleAsync(input);

        Assert.True(result.Success);
        Assert.Equal(Tomorrow(11), existing.Start);
        Assert.Equal(600m, existing.Price);
    }

    [Fact]
    public async Task Reschedule_KeepingOwnSlot_IsNotAnOverlapWithItself()
    {
        Seed(1, Tomorrow(10));
        var input = new Visit { Id = 1, PetId = 1, VetId = 1, Start = Tomorrow(10), Price = 500 };

        var result = await _service.RescheduleAsync(input);

        Assert.True(result.Success);
    }

    [Fact]
    public async Task Reschedule_ToOccupiedSlot_Fails()
    {
        Seed(1, Tomorrow(10));
        Seed(2, Tomorrow(11));
        var input = new Visit { Id = 1, PetId = 1, VetId = 1, Start = Tomorrow(11, 15), Price = 500 };

        var result = await _service.RescheduleAsync(input);

        Assert.False(result.Success);
        _visits.Verify(r => r.UpdateAsync(It.IsAny<Visit>()), Times.Never);
    }

    [Fact]
    public async Task Reschedule_CancelledVisit_Fails()
    {
        Seed(1, Tomorrow(10), status: VisitStatus.Cancelled);
        var input = new Visit { Id = 1, PetId = 1, VetId = 1, Start = Tomorrow(11), Price = 500 };

        var result = await _service.RescheduleAsync(input);

        Assert.False(result.Success);
        Assert.Contains("заплановані", result.Error);
    }
}
