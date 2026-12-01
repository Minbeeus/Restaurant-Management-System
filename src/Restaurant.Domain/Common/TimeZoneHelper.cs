using System;

namespace Restaurant.Domain.Common;

public static class TimeZoneHelper
{
    private static readonly Lazy<TimeZoneInfo> _restaurantTimeZone = new(ResolveRestaurantTimeZone);

    public static TimeZoneInfo RestaurantTimeZone => _restaurantTimeZone.Value;

    private static TimeZoneInfo ResolveRestaurantTimeZone()
    {
        // 1. Try IANA identifier (Linux, Docker, modern Windows)
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(SystemConstants.CrossPlatformDefaults.IanaTimeZoneId);
        }
        catch (TimeZoneNotFoundException) { }
        catch (InvalidTimeZoneException) { }

        // 2. Try Windows identifier
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(SystemConstants.CrossPlatformDefaults.WindowsTimeZoneId);
        }
        catch (TimeZoneNotFoundException) { }
        catch (InvalidTimeZoneException) { }

        // 3. Deterministic cross-platform fallback (+07:00, never UTC/Local)
        return TimeZoneInfo.CreateCustomTimeZone(
            SystemConstants.CrossPlatformDefaults.IanaTimeZoneId,
            SystemConstants.CrossPlatformDefaults.VietnamUtcOffset,
            "Vietnam Standard Time",
            "Vietnam Standard Time"
        );
    }

    public static DateTime NowInRestaurantTime => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, RestaurantTimeZone);

    public static DateTime ConvertToRestaurantTime(DateTime utc)
    {
        var sourceUtc = utc.Kind == DateTimeKind.Utc ? utc : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(sourceUtc, RestaurantTimeZone);
    }

    public static DateTime ConvertToUtc(DateTime restaurantLocal)
    {
        var unspecified = DateTime.SpecifyKind(restaurantLocal, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(unspecified, RestaurantTimeZone);
    }
}
