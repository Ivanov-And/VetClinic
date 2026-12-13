namespace VetClinic.Web.Services;

public static class BookingRules
{
    public const int SlotMinutes = 30;
    public const int OpenHour = 9;
    public const int CloseHour = 18;
    public const int MaxVisitsPerVetPerDay = 8;
    public const int LoyaltyCompletedVisits = 5;
    public const decimal LoyaltyDiscount = 0.10m;
    public const int FreeCancelHours = 24;
    public const decimal LateCancelFeeRate = 0.50m;
}
