using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace AccessLauncher;

// Weather by Ear (Kenneth, 2026-12-28): plain-words weather
// a person can read by ear, from Open-Meteo, which needs no
// account or key. Online only: with no connection it says
// so plainly instead of guessing. The parsing lives here
// so tests can prove the words without the network.
public sealed record WeatherPlace(
    string Name, string Region, string Country,
    double Latitude, double Longitude)
{
    public string DisplayName =>
        string.IsNullOrWhiteSpace(Region)
            ? $"{Name}, {Country}"
            : $"{Name}, {Region}, {Country}";
}

public static class WeatherByEarText
{
    // WMO weather codes, in words a person would say.
    public static string ConditionWords(int code) => code switch
    {
        0 => "clear sky",
        1 => "mostly clear",
        2 => "partly cloudy",
        3 => "overcast",
        45 or 48 => "foggy",
        51 or 53 or 55 => "drizzle",
        56 or 57 => "freezing drizzle",
        61 => "light rain",
        63 => "rain",
        65 => "heavy rain",
        66 or 67 => "freezing rain",
        71 => "light snow",
        73 => "snow",
        75 => "heavy snow",
        77 => "snow grains",
        80 => "light rain showers",
        81 => "rain showers",
        82 => "heavy rain showers",
        85 or 86 => "snow showers",
        95 => "thunderstorms",
        96 or 99 => "thunderstorms with hail",
        _ => "weather code " + code
    };

    public static string CompassWords(double degrees)
    {
        string[] points =
        {
            "north", "northeast", "east", "southeast",
            "south", "southwest", "west", "northwest"
        };
        var index = (int)Math.Round(
            ((degrees % 360) + 360) % 360 / 45.0) % 8;
        return points[index];
    }

    public static WeatherPlace? ParsePlace(string geocodingJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(geocodingJson);
            if (!doc.RootElement.TryGetProperty("results", out var results) ||
                results.GetArrayLength() == 0)
                return null;
            var first = results[0];
            return new WeatherPlace(
                Text(first, "name"),
                Text(first, "admin1"),
                Text(first, "country"),
                Number(first, "latitude"),
                Number(first, "longitude"));
        }
        catch
        {
            return null;
        }
    }

    // The whole report as plain lines: now first, today,
    // then the week, so arrowing down reads it in order.
    public static string? ParseForecast(
        string forecastJson, WeatherPlace place, bool celsius)
    {
        try
        {
            using var doc = JsonDocument.Parse(forecastJson);
            var root = doc.RootElement;
            var current = root.GetProperty("current");
            var daily = root.GetProperty("daily");
            var unit = celsius ? "degrees Celsius" : "degrees";
            var windUnit = celsius ? "kilometers per hour" : "miles per hour";
            var text = new StringBuilder();
            text.AppendLine($"Weather for {place.DisplayName}.");
            text.AppendLine(
                $"Right now: {Round(Number(current, "temperature_2m"))} {unit}, " +
                $"{ConditionWords((int)Number(current, "weather_code"))}. " +
                $"Feels like {Round(Number(current, "apparent_temperature"))}. " +
                $"Humidity {Round(Number(current, "relative_humidity_2m"))} percent. " +
                $"Wind {Round(Number(current, "wind_speed_10m"))} {windUnit} " +
                $"from the {CompassWords(Number(current, "wind_direction_10m"))}.");
            var days = daily.GetProperty("time").GetArrayLength();
            for (var i = 0; i < days; i++)
            {
                var date = DateTime.ParseExact(
                    daily.GetProperty("time")[i].GetString() ?? "",
                    "yyyy-MM-dd", CultureInfo.InvariantCulture);
                var label = i == 0 ? "Today"
                    : i == 1 ? "Tomorrow"
                    : date.ToString("dddd", CultureInfo.InvariantCulture);
                var line =
                    $"{label}, {date.ToString("MMMM d", CultureInfo.InvariantCulture)}: " +
                    $"{ConditionWords((int)At(daily, "weather_code", i))}, " +
                    $"high {Round(At(daily, "temperature_2m_max", i))}, " +
                    $"low {Round(At(daily, "temperature_2m_min", i))}";
                if (daily.TryGetProperty(
                        "precipitation_probability_max", out var rain) &&
                    rain[i].ValueKind == JsonValueKind.Number)
                    line += $", rain chance {Round(rain[i].GetDouble())} percent";
                if (i == 0 &&
                    daily.TryGetProperty("sunrise", out var sunrise) &&
                    daily.TryGetProperty("sunset", out var sunset))
                    line += $". Sunrise {Clock(sunrise[0].GetString())}, " +
                            $"sunset {Clock(sunset[0].GetString())}";
                text.AppendLine(line + ".");
            }
            text.AppendLine("Weather from Open-Meteo.");
            return text.ToString();
        }
        catch
        {
            return null;
        }
    }

    private static string Clock(string? iso)
    {
        return DateTime.TryParse(iso, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var time)
            ? time.ToString("h:mm tt", CultureInfo.InvariantCulture)
            : "";
    }

    private static string Round(double value) =>
        Math.Round(value).ToString("0", CultureInfo.InvariantCulture);

    private static string Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) &&
        value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";

    private static double Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) &&
        value.ValueKind == JsonValueKind.Number
            ? value.GetDouble()
            : 0;

    private static double At(JsonElement daily, string name, int index) =>
        daily.GetProperty(name)[index].GetDouble();
}
