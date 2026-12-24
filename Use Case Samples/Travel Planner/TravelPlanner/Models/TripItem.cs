namespace TravelPlanner.Models;

public class TripInput
{
    public string Destination { get; set; } = "";
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string TripType { get; set; } = "";
    public List<string> Interests { get; set; } = new();
    public string Budget { get; set; } = "";
    public string ActivityLevel { get; set; } = "";
}
