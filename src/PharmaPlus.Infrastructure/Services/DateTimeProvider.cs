using PharmaPlus.Application.Common.Interfaces;

namespace PharmaPlus.Infrastructure.Services;

public sealed class DateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

