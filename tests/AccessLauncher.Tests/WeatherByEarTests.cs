namespace AccessLauncher.Tests;

// Weather by Ear (Kenneth, 2026-12-28): plain-words
// Open-Meteo weather, online only, no account or key.
public sealed class WeatherByEarTests
{
    [Fact]
    public void ConditionAndCompassWords_ArePlain()
    {
        Assert.Equal("clear sky", WeatherByEarText.ConditionWords(0));
        Assert.Equal("partly cloudy", WeatherByEarText.ConditionWords(2));
        Assert.Equal("heavy rain", WeatherByEarText.ConditionWords(65));
        Assert.Equal("thunderstorms with hail",
            WeatherByEarText.ConditionWords(99));
        Assert.Equal("north", WeatherByEarText.CompassWords(0));
        Assert.Equal("northeast", WeatherByEarText.CompassWords(45));
        Assert.Equal("south", WeatherByEarText.CompassWords(180));
        Assert.Equal("northwest", WeatherByEarText.CompassWords(315));
    }

    [Fact]
    public void ParsePlaceAndForecast_ReadAsPlainLines()
    {
        var place = WeatherByEarText.ParsePlace(
            "{\"results\":[{\"name\":\"Austin\",\"admin1\":\"Texas\"," +
            "\"country\":\"United States\",\"latitude\":30.27,\"longitude\":-97.74}]}");
        Assert.NotNull(place);
        Assert.Equal("Austin, Texas, United States", place!.DisplayName);
        Assert.Null(WeatherByEarText.ParsePlace("{\"results\":[]}"));

        var report = WeatherByEarText.ParseForecast(
            "{\"current\":{\"temperature_2m\":71.6,\"relative_humidity_2m\":54," +
            "\"apparent_temperature\":70.2,\"weather_code\":2," +
            "\"wind_speed_10m\":8.4,\"wind_direction_10m\":180}," +
            "\"daily\":{\"time\":[\"2026-12-29\",\"2026-12-30\"]," +
            "\"weather_code\":[61,0],\"temperature_2m_max\":[75.1,68.0]," +
            "\"temperature_2m_min\":[55.0,50.4]," +
            "\"precipitation_probability_max\":[40,0]," +
            "\"sunrise\":[\"2026-12-29T07:22\",\"2026-12-30T07:23\"]," +
            "\"sunset\":[\"2026-12-29T17:31\",\"2026-12-30T17:32\"]}}",
            place, celsius: false);
        Assert.NotNull(report);
        Assert.Contains("Weather for Austin, Texas, United States.", report);
        Assert.Contains(
            "Right now: 72 degrees, partly cloudy. Feels like 70. " +
            "Humidity 54 percent. Wind 8 miles per hour from the south.",
            report);
        Assert.Contains(
            "Today, December 29: light rain, high 75, low 55, " +
            "rain chance 40 percent. Sunrise 7:22 AM, sunset 5:31 PM.",
            report);
        Assert.Contains(
            "Tomorrow, December 30: clear sky, high 68, low 50, " +
            "rain chance 0 percent.", report);
        Assert.Null(WeatherByEarText.ParseForecast("nope", place, false));
    }

    [Fact]
    public void Catalog_WeatherByEarIsSeventeenthSmallApp()
    {
        var app = SmallAppCatalog.All[16];
        Assert.Equal("Weather by Ear", app.Name);
        Assert.Equal("WeatherByEar.exe", app.ExeName);
        Assert.Equal("0.20.41", app.AppVersion);
        Assert.Equal("Weather-by-Ear-v0.20.41-win-x64.zip", app.AssetName());
        Assert.Equal(18, SmallAppCatalog.All.Count);
    }
}
