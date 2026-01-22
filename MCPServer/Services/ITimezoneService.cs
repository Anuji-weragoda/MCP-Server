using MCPServer.Models;

namespace MCPServer.Services;

public interface ITimezoneService
{
        Task<ConvertTimezoneResponse> ConvertTimezone(ConvertTimezoneRequest request);

        Task<TimezoneInfoResponse> GetTimezoneInfo(TimezoneInfoRequest request);

        Task<MeetingFinderResponse> FindMeetingWindows(MeetingFinderRequest request);

        Task<CountdownResponse> CalculateCountdown(CountdownRequest request);

        Task<BusinessDaysResponse> CalculateBusinessDays(BusinessDaysRequest request);

        bool IsValidTimezoneId(string timezoneId);

        IReadOnlyCollection<string> GetAllTimezoneIds();
}
