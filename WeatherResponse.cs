// These property names match the keys in the Open-Meteo JSON response.
// The JSON classes hold the arrays received from the API.
public class WeatherResponse
{
    public DailyForecastData daily { get; set; }
}

public class DailyForecastData
{
    public string[] time { get; set; }
    public double[] temperature_2m_max { get; set; }
    public double[] temperature_2m_min { get; set; }
    public int[] precipitation_probability_max { get; set; }
    public double[] wind_speed_10m_max { get; set; }
}