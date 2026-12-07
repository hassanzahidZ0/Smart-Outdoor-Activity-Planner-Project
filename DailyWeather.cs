// One object represents one forecast day. No inheritance is used.
public class DailyWeather
{
    // Change these constants to adjust how much flexibility Acceptable allows.
    public const double TemperatureTolerance = 5;
    public const int PrecipitationTolerance = 15;
    public const double WindTolerance = 5;

    public string Date { get; set; }
    public double HighTemperature { get; set; }
    public double LowTemperature { get; set; }
    public int PrecipitationProbability { get; set; }
    public double WindSpeed { get; set; }
    public string Recommendation { get; set; }
    public string Reason { get; set; }

    public DailyWeather(string date, double high, double low, int precipitation, double wind)
    {
        Date = date;
        HighTemperature = high;
        LowTemperature = low;
        PrecipitationProbability = precipitation;
        WindSpeed = wind;
        Recommendation = "Not evaluated";
        Reason = "";
    }

    public void Evaluate(double minimum, double maximum, int maxPrecipitation, double maxWind)
    {
        // Both the daily low and high must be inside the preferred range.
        if (LowTemperature >= minimum && HighTemperature <= maximum &&
            PrecipitationProbability <= maxPrecipitation && WindSpeed <= maxWind)
        {
            Recommendation = "Recommended";
            Reason = "Daily low, high, precipitation probability, and wind meet all preferences.";
            return;
        }

        // One condition beyond its tolerance is enough to reject a day.
        if (LowTemperature < minimum - TemperatureTolerance ||
            HighTemperature > maximum + TemperatureTolerance ||
            PrecipitationProbability > maxPrecipitation + PrecipitationTolerance ||
            WindSpeed > maxWind + WindTolerance)
        {
            Recommendation = "Not Recommended";
            Reason = "Beyond at least one acceptable tolerance: ";
        }
        else
        {
            Recommendation = "Acceptable";
            Reason = "Within tolerances, but outside preferences: ";
        }

        // Include every missed preference so the user can understand the result.
        if (LowTemperature < minimum)
            Reason += $"low {LowTemperature:F1} F is below {minimum:F1} F; ";
        if (HighTemperature > maximum)
            Reason += $"high {HighTemperature:F1} F is above {maximum:F1} F; ";
        if (PrecipitationProbability > maxPrecipitation)
            Reason += $"precipitation {PrecipitationProbability}% exceeds {maxPrecipitation}%; ";
        if (WindSpeed > maxWind)
            Reason += $"wind {WindSpeed:F1} mph exceeds {maxWind:F1} mph; ";

        Reason = Reason.TrimEnd(' ', ';') + ".";
    }
}
