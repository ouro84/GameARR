namespace NzbDrone.Core.Parser.Model;

public static class RegionExtensions
{
    public static string GetName(this Region region)
    {
        return region switch
        {
            Region.Usa => "USA",
            Region.UnitedKingdom => "United Kingdom",
            _ => region.ToString()
        };
    }
}
