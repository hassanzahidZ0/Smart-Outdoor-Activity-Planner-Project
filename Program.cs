using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

public class Program
{
    public const int ForecastDays = 7;

    public static async Task Main(string[] args)
    {
        // Normal runs always retrieve live data. This optional mode is for tests.
        string testDataFile = "";
        if (args.Length > 0)
        {
            if (args.Length == 2 && args[0] == "--test-data")
                testDataFile = args[1];
            else
            {
                Console.WriteLine("Run normally, or use: --test-data TestData/SampleForecast.json");
                return;
            }
        }

        string[] locations = { "Norman, Oklahoma", "Dallas, Texas", "Denver, Colorado" };
        // Strings keep decimal points in API coordinates on every computer.
        string[] latitudes = { "35.22", "32.78", "39.74" };
        string[] longitudes = { "-97.44", "-96.80", "-104.99" };
        string[] timezones = { "America/Chicago", "America/Chicago", "America/Denver" };

        using HttpClient client = new HttpClient();
        client.Timeout = TimeSpan.FromSeconds(30);
        bool planAgain = true;

        Console.WriteLine("SMART OUTDOOR ACTIVITY PLANNER");
        Console.WriteLine("Plan a walk, run, picnic, or another outdoor activity.");
        Console.WriteLine("Weather data provider: Open-Meteo (https://open-meteo.com/)");
        if (testDataFile != "")
            Console.WriteLine("OFFLINE TEST MODE: file data is illustrative, not a live forecast.");

        while (planAgain)
        {
            Console.WriteLine("\nSelect a location:");
            for (int i = 0; i < locations.Length; i++)
                Console.WriteLine($"{i + 1}. {locations[i]}");
            Console.WriteLine("0. Exit");

            int choice = ReadWholeNumber("Enter your choice: ", 0, locations.Length);
            if (choice == 0)
                break;
            int locationIndex = choice - 1;

            Console.Write("Enter your outdoor activity: ");
            string activity = (Console.ReadLine() ?? "").Trim();
            while (activity == "")
            {
                Console.Write("Please enter an activity name: ");
                activity = (Console.ReadLine() ?? "").Trim();
            }

            // Correct reversed temperature ranges before retrieving any data.
            double preferredMinimum;
            double preferredMaximum;
            do
            {
                preferredMinimum = ReadDecimal("Preferred minimum temperature (F): ", -100, 150);
                preferredMaximum = ReadDecimal("Preferred maximum temperature (F): ", -100, 150);
                if (preferredMinimum > preferredMaximum)
                    Console.WriteLine("Minimum cannot exceed maximum. Enter both temperatures again.");
            } while (preferredMinimum > preferredMaximum);

            int maxPrecipitation = ReadWholeNumber("Maximum precipitation probability (%): ", 0, 100);
            double maxWind = ReadDecimal("Maximum wind speed (mph): ", 0, 150);

            string url = "https://api.open-meteo.com/v1/forecast" +
                $"?latitude={latitudes[locationIndex]}&longitude={longitudes[locationIndex]}" +
                "&daily=temperature_2m_max,temperature_2m_min," +
                "precipitation_probability_max,wind_speed_10m_max" +
                "&temperature_unit=fahrenheit&wind_speed_unit=mph" +
                $"&timezone={Uri.EscapeDataString(timezones[locationIndex])}&forecast_days={ForecastDays}";

            WeatherResponse report = null;
            try
            {
                string json;
                if (testDataFile == "")
                {
                    Console.WriteLine("\nRetrieving seven-day forecast from Open-Meteo...");
                    json = await client.GetStringAsync(url);
                }
                else
                {
                    Console.WriteLine($"\nReading OFFLINE TEST DATA from {testDataFile}...");
                    json = File.ReadAllText(testDataFile);
                }

                // Homework 8 approach: matching classes, deserialization, dot notation.
                report = JsonSerializer.Deserialize<WeatherResponse>(json);
            }
            catch (HttpRequestException)
            {
                Console.WriteLine("Could not retrieve the forecast. Check your internet connection and try again.");
            }
            catch (TaskCanceledException)
            {
                Console.WriteLine("The weather request timed out. Try again.");
            }
            catch (JsonException)
            {
                Console.WriteLine("The weather JSON could not be read. No recommendations were generated.");
            }
            catch (IOException)
            {
                Console.WriteLine("Could not read the test file. Check its path and try again.");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("The test file could not be opened because access was denied.");
            }

            if (report == null)
            {
                planAgain = ReadYesNo("Try another set of preferences? (Y/N): ");
                continue;
            }

            if (!ForecastIsComplete(report))
            {
                Console.WriteLine("Forecast rejected: all five arrays must contain seven valid, matching days.");
                Console.WriteLine("No recommendations were generated. Retrieve a complete forecast and try again.");
                planAgain = ReadYesNo("Try another set of preferences? (Y/N): ");
                continue;
            }

            // The same index connects each date to its corresponding weather values.
            string[] dates = report.daily.time;
            double[] maximumTemperatures = report.daily.temperature_2m_max;
            double[] minimumTemperatures = report.daily.temperature_2m_min;
            int[] precipitationProbabilities = report.daily.precipitation_probability_max;
            double[] maximumWindSpeeds = report.daily.wind_speed_10m_max;

            DailyWeather[] forecast = new DailyWeather[ForecastDays];
            for (int i = 0; i < forecast.Length; i++)
            {
                forecast[i] = new DailyWeather(dates[i], maximumTemperatures[i],
                    minimumTemperatures[i], precipitationProbabilities[i], maximumWindSpeeds[i]);
                forecast[i].Evaluate(preferredMinimum, preferredMaximum, maxPrecipitation, maxWind);
            }

            string reportText = BuildReport(locations[locationIndex], timezones[locationIndex],
                activity, preferredMinimum, preferredMaximum, maxPrecipitation, maxWind,
                forecast, testDataFile != "", url);
            Console.WriteLine(reportText);

            if (ReadYesNo("Would you like to save this report? (Y/N): "))
            {
                try
                {
                    File.WriteAllText("WeatherReport.txt", reportText);
                    Console.WriteLine($"Report saved to: {Path.GetFullPath("WeatherReport.txt")}");
                }
                catch (IOException)
                {
                    Console.WriteLine("Could not save the report. Check the folder or copy the console report.");
                }
                catch (UnauthorizedAccessException)
                {
                    Console.WriteLine("Could not save the report. Choose a folder where you can write files.");
                }
            }

            planAgain = ReadYesNo("Would you like to evaluate another activity or set of preferences? (Y/N): ");
        }

        Console.WriteLine("\nThank you for using the Outdoor Activity Planner.");
        Console.WriteLine("Weather data provider: Open-Meteo (https://open-meteo.com/)");
    }

    public static int ReadWholeNumber(string prompt, int minimum, int maximum)
    {
        while (true)
        {
            Console.Write(prompt);
            int value = Convert.ToInt32(Console.ReadLine());
            if (value >= minimum && value <= maximum)
                return value;
            Console.WriteLine($"Enter a whole number from {minimum} to {maximum}.");
        }
    }

    public static double ReadDecimal(string prompt, double minimum, double maximum)
    {
        while (true)
        {
            Console.Write(prompt);
            double value = Convert.ToDouble(Console.ReadLine());
            if (value >= minimum && value <= maximum)
                return value;
            Console.WriteLine($"Enter a number from {minimum} to {maximum}.");
        }
    }

    public static bool ReadYesNo(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string answer = (Console.ReadLine() ?? "N").Trim().ToUpper();
            if (answer == "Y" || answer == "YES")
                return true;
            if (answer == "N" || answer == "NO")
                return false;
            Console.WriteLine("Please enter Y or N.");
        }
    }

    public static bool ForecastIsComplete(WeatherResponse report)
    {
        // Short-circuit OR avoids reading properties from a missing object.
        if (report == null || report.daily == null)
            return false;
        DailyForecastData daily = report.daily;
        if (daily.time == null || daily.temperature_2m_max == null ||
            daily.temperature_2m_min == null || daily.precipitation_probability_max == null ||
            daily.wind_speed_10m_max == null)
            return false;

        // Check lengths before any loop indexes the arrays.
        if (daily.time.Length != ForecastDays || daily.temperature_2m_max.Length != ForecastDays ||
            daily.temperature_2m_min.Length != ForecastDays ||
            daily.precipitation_probability_max.Length != ForecastDays ||
            daily.wind_speed_10m_max.Length != ForecastDays)
            return false;

        for (int i = 0; i < ForecastDays; i++)
        {
            if (string.IsNullOrWhiteSpace(daily.time[i]) ||
                daily.temperature_2m_min[i] > daily.temperature_2m_max[i] ||
                daily.precipitation_probability_max[i] < 0 ||
                daily.precipitation_probability_max[i] > 100 || daily.wind_speed_10m_max[i] < 0)
                return false;
        }
        return true;
    }

    public static string BuildReport(string location, string timezone, string activity,
        double minimum, double maximum, int maxPrecipitation, double maxWind,
        DailyWeather[] forecast, bool testMode, string requestUrl)
    {
        int recommended = 0;
        int acceptable = 0;
        int notRecommended = 0;

        string text = "\nOUTDOOR ACTIVITY RECOMMENDATION REPORT\n";
        text += $"Location: {location}\nActivity: {activity}\nLocation timezone: {timezone}\n";
        text += $"Generated: {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}\n";
        text += testMode ? "Data mode: OFFLINE TEST DATA - fictional, not a live forecast.\n"
                         : "Data mode: LIVE Open-Meteo seven-day forecast.\n";
        text += $"\nPreferred temperature: {minimum:F1} to {maximum:F1} F\n";
        text += $"Maximum precipitation probability: {maxPrecipitation}%\nMaximum wind speed: {maxWind:F1} mph\n";
        text += "\nRules: Recommended meets every preference (including both daily low and high).\n";
        text += $"Acceptable allows up to {DailyWeather.TemperatureTolerance} F beyond either temperature bound,\n";
        text += $"{DailyWeather.PrecipitationTolerance} percentage points above precipitation, and {DailyWeather.WindTolerance} mph above wind.\n";
        text += "Not Recommended exceeds at least one of those tolerances. Boundaries are inclusive.\n";
        text += "These rules evaluate the whole day; they do not identify an activity time.\n\n";
        text += $"{"Date",-12}{"High F",8}{"Low F",8}{"Precip %",10}{"Wind mph",11}  Result\n";
        text += new string('-', 75) + "\n";

        for (int i = 0; i < forecast.Length; i++)
        {
            DailyWeather day = forecast[i];
            text += $"{day.Date,-12}{day.HighTemperature,8:F1}{day.LowTemperature,8:F1}" +
                $"{day.PrecipitationProbability,10}{day.WindSpeed,11:F1}  {day.Recommendation}\n";
            if (day.Recommendation == "Recommended")
                recommended++;
            else if (day.Recommendation == "Acceptable")
                acceptable++;
            else
                notRecommended++;
        }

        text += $"\nRECOMMENDATION SUMMARY\nRecommended: {recommended} days\n";
        text += $"Acceptable: {acceptable} days\nNot Recommended: {notRecommended} days\n";
        text += "\nDAILY EXPLANATIONS\n";
        for (int i = 0; i < forecast.Length; i++)
            text += $"{forecast[i].Date}: {forecast[i].Recommendation} - {forecast[i].Reason}\n";

        text += "\nWeather data provider: Open-Meteo\nhttps://open-meteo.com/\n";
        text += "API documentation: https://open-meteo.com/en/docs\n";
        if (!testMode)
            text += $"API request: {requestUrl}\n";
        else
            text += "This test fixture was created for testing and is not Open-Meteo forecast data.\n";
        return text;
    }
}
