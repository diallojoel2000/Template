using Application.Common.Interfaces;

namespace Infrastructure.Services;
public class DateTimeService : IDateTime
{
    private static readonly TimeZoneInfo _timeZoneInfo = TimeZoneInfo.FindSystemTimeZoneById("W. Central Africa Standard Time");
    //    public DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _timeZoneInfo);
    public DateTime Now => DateTime.UtcNow;
    public DateTime Today => Now.Date;
}