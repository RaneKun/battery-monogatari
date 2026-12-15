using Monogatari.Core.Readings;

namespace Monogatari.Core.Tests.Readings;

public sealed class ReadingContractTests
{
    [Fact]
    public void Availability_Members_MatchTheContract()
    {
        string.Join(", ", Enum.GetNames<Availability>()).ShouldBe("Available, NotReported, Unsupported, Failed, Stale");
    }

    [Fact]
    public void Availability_Values_AreStable()
    {
        string.Join(", ", Enum.GetValues<Availability>().Select(static value => (int)value)).ShouldBe("0, 1, 2, 3, 4");
    }

    [Fact]
    public void SourceKind_Members_MatchTheContract()
    {
        string.Join(", ", Enum.GetNames<SourceKind>()).ShouldBe("BatteryClass, WinRt, PowerStatus, Wmi, Smbios, ReportSnapshot, Derived, Peripheral");
    }

    [Fact]
    public void Reading_WithExpression_LeavesTheOriginalUnchanged()
    {
        var provenance = new Provenance(SourceKind.BatteryClass, "test", new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero));
        var original = new Reading<long>(5, Availability.Available, provenance);

        var changed = original with { Availability = Availability.Stale };

        original.Availability.ShouldBe(Availability.Available);
        changed.Availability.ShouldBe(Availability.Stale);
        changed.Value.ShouldBe(5);
    }
}
