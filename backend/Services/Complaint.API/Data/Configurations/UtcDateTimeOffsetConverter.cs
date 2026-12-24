using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Complaint.API.Data.Configurations;

public sealed class UtcDateTimeOffsetConverter : ValueConverter<DateTimeOffset, long>
{
    public static UtcDateTimeOffsetConverter Instance { get; } = new();

    private UtcDateTimeOffsetConverter()
        : base(
            value => value.UtcTicks,
            ticks => new DateTimeOffset(ticks, TimeSpan.Zero))
    {
    }
}
