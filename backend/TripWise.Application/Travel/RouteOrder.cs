using TripWise.Application.Places;

namespace TripWise.Application.Travel;

public static class RouteOrder
{
    private const int MaxExhaustiveStops = 8;
    private const double EarthRadiusMeters = 6_371_000;

    public static IReadOnlyList<int> Shortest(IReadOnlyList<GeoPoint> stops, GeoPoint? start = null, GeoPoint? end = null)
    {
        var indexes = Enumerable.Range(0, stops.Count).ToList();

        if (stops.Count <= 1)
        {
            return indexes;
        }

        return stops.Count <= MaxExhaustiveStops
            ? Permutations(indexes).MinBy(order => Length(order, stops, start, end))!
            : TwoOpt(NearestNeighbour(stops, start), stops, start, end);
    }

    public static double Length(IReadOnlyList<int> order, IReadOnlyList<GeoPoint> stops, GeoPoint? start, GeoPoint? end)
    {
        var path = new List<GeoPoint>();

        if (start is not null)
        {
            path.Add(start);
        }

        path.AddRange(order.Select(index => stops[index]));

        if (end is not null)
        {
            path.Add(end);
        }

        return path.Zip(path.Skip(1)).Sum(pair => Meters(pair.First, pair.Second));
    }

    public static double Meters(GeoPoint from, GeoPoint to)
    {
        static double Radians(double degrees) => degrees * Math.PI / 180;

        var latitude = Radians(to.Latitude - from.Latitude);
        var longitude = Radians(to.Longitude - from.Longitude);
        var a = Math.Pow(Math.Sin(latitude / 2), 2)
            + Math.Cos(Radians(from.Latitude)) * Math.Cos(Radians(to.Latitude)) * Math.Pow(Math.Sin(longitude / 2), 2);

        return 2 * EarthRadiusMeters * Math.Asin(Math.Sqrt(a));
    }

    private static IEnumerable<List<int>> Permutations(List<int> items)
    {
        if (items.Count <= 1)
        {
            yield return items;
            yield break;
        }

        foreach (var item in items)
        {
            foreach (var rest in Permutations(items.Where(other => other != item).ToList()))
            {
                yield return [item, .. rest];
            }
        }
    }

    private static List<int> NearestNeighbour(IReadOnlyList<GeoPoint> stops, GeoPoint? start)
    {
        var remaining = Enumerable.Range(0, stops.Count).ToHashSet();
        var order = new List<int>();
        var current = start ?? stops[0];

        while (remaining.Count > 0)
        {
            var next = remaining.MinBy(index => Meters(current, stops[index]));
            order.Add(next);
            remaining.Remove(next);
            current = stops[next];
        }

        return order;
    }

    private static List<int> TwoOpt(List<int> order, IReadOnlyList<GeoPoint> stops, GeoPoint? start, GeoPoint? end)
    {
        var best = order;
        var bestLength = Length(best, stops, start, end);
        var improved = true;

        while (improved)
        {
            improved = false;

            for (var i = 0; i < best.Count - 1; i++)
            {
                for (var j = i + 1; j < best.Count; j++)
                {
                    var candidate = best.Take(i).Concat(best.Skip(i).Take(j - i + 1).Reverse()).Concat(best.Skip(j + 1)).ToList();
                    var length = Length(candidate, stops, start, end);

                    if (length < bestLength - 0.5)
                    {
                        best = candidate;
                        bestLength = length;
                        improved = true;
                    }
                }
            }
        }

        return best;
    }
}
