namespace AccessLauncher.Tests;

public sealed class TravelDeskTests
{
    [Fact]
    public void ToTextFile_CarriesPlanAndExactWordsToPhone()
    {
        var trip = new TripPlan
        {
            Title = "Ride to church", Destination = "Family Worship Center",
            Date = "Sunday", Time = "9:15 AM", Transport = "Uber",
            ExactWords = "Pickup at home, drop-off at Family Worship Center."
        };
        var text = trip.ToTextFile();
        Assert.Contains("Ride to church", text);
        Assert.Contains("Destination: Family Worship Center", text);
        Assert.Contains("Ride or flight: Uber", text);
        Assert.Contains("Exact words for the booking app:", text);
        Assert.Contains("Pickup at home", text);
        Assert.Equal("Ride to church, Sunday, Family Worship Center", trip.ToString());
    }

    [Fact]
    public void Catalog_TravelDeskIsTwelfthSmallApp()
    {
        var app = SmallAppCatalog.Find("The Travel Desk");
        Assert.NotNull(app);
        Assert.Equal("TheTravelDesk.exe", app!.ExeName);
        Assert.Equal("The-Travel-Desk-v0.20.34-win-x64.zip", app.AssetName());
    }
}
