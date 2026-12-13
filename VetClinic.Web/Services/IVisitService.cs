using VetClinic.Web.Models;

namespace VetClinic.Web.Services;

public interface IVisitService
{
    Task<ServiceResult> BookAsync(Visit visit);
    Task<ServiceResult> RescheduleAsync(Visit input);
    Task<ServiceResult> CancelAsync(int visitId);
    Task<ServiceResult> CompleteAsync(int visitId);
}
