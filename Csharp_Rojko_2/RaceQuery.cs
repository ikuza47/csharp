namespace Csharp_Rojko_2;

public static class RaceQuery
{
    private const string AllTracksLabel = "Все трассы";

    public static List<RaceResult> Apply(List<RaceResult> items, string searchText, string selectedTrack)
    {
        var filterQuery = items.AsEnumerable();
        var keyword = (searchText ?? string.Empty).Trim();

        if (keyword.Length > 0)
            filterQuery = filterQuery.Where(item => item.Driver.Contains(keyword, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrEmpty(selectedTrack) && selectedTrack != AllTracksLabel)
            filterQuery = filterQuery.Where(item => item.Track == selectedTrack);

        return filterQuery.OrderBy(item => item.Id).ToList();
    }
}
