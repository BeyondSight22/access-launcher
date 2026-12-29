namespace AccessLauncher.Tests;

// The Bill Keeper (Kenneth, 2026-12-28): bills with plain
// amount and due words, paid marking, still-to-pay total,
// plain text export for the phone. Offline.
public sealed class BillKeeperTests
{
    [Fact]
    public void Summary_CountsUnpaidAndTotalsMoneyWords()
    {
        var bills = new[]
        {
            new BillEntry { Name = "Electric", Amount = "$85", Due = "the 1st", HowOften = "every month" },
            new BillEntry { Name = "Internet", Amount = "60 dollars", Due = "the 15th" },
            new BillEntry { Name = "Rent", Amount = "$1,200", Paid = true }
        };
        Assert.Equal("2 of 3 bills still to pay, $145.00 in all.",
            BillKeeperText.Summary(bills));
        Assert.Equal("Electric, $85, due the 1st, every month, not paid yet",
            bills[0].ToString());
        var text = BillKeeperText.ToTextFile(bills);
        Assert.Contains("[ ] Electric — $85 — due the 1st — every month", text);
        Assert.Contains("Paid:", text);
        Assert.Contains("[x] Rent — $1,200", text);
        Assert.True(text.IndexOf("Electric", System.StringComparison.Ordinal) <
                    text.IndexOf("Rent", System.StringComparison.Ordinal));
        Assert.Equal("All 1 bill paid.", BillKeeperText.Summary(
            new[] { new BillEntry { Name = "Rent", Paid = true } }));
        Assert.Equal("No bills yet.", BillKeeperText.Summary(
            System.Array.Empty<BillEntry>()));
    }

    [Fact]
    public void Catalog_BillKeeperIsFifteenthSmallApp()
    {
        var app = SmallAppCatalog.All[14];
        Assert.Equal("The Bill Keeper", app.Name);
        Assert.Equal("TheBillKeeper.exe", app.ExeName);
        Assert.Equal("0.20.41", app.AppVersion);
        Assert.Equal("The-Bill-Keeper-v0.20.41-win-x64.zip", app.AssetName());
    }
}
