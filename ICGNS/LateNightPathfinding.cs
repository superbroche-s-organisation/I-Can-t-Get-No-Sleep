using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Monsters;
using StardewValley.Pathfinding;

namespace ICGNS;

/// <summary>Bound repeated failed vanilla NPC path searches during the extended night.</summary>
internal static class LateNightPathfinding
{
    private static ConditionalWeakTable<Character, SearchCache> failures = new();
    private static readonly PathFindController.isAtEnd StandardEndpoint = PathFindController.isAtEndPoint;

    internal static void Reset() => failures = new();

    internal static bool BeforeFindPath(Point startPoint, Point endPoint, PathFindController.isAtEnd endPointFunction,
        GameLocation location, Character character, int limit, ref Stack<Point>? __result, out Attempt? __state)
    {
        __state = null;
        int time = Game1.timeOfDay;
        if (time is < 2600 or >= 3000 || Game1.newDay || Game1.eventUp || character is not (NPC or FarmAnimal)
            || character is Monster || endPointFunction != StandardEndpoint || !GameplaySettings.Enabled)
            return true;

        SearchCache cache = failures.GetValue(character, static _ => new SearchCache());
        cache.SetContext(location, startPoint, Game1.Date.TotalDays, time);
        var request = (endPoint, limit);
        if (cache.HasRecentFailure(request, Stopwatch.GetTimestamp()))
        {
            __result = null;
            return false;
        }
        __state = new Attempt(cache, request);
        return true;
    }

    internal static void AfterFindPath(Stack<Point>? __result, Attempt? __state, bool __runOriginal)
    {
        if (!__runOriginal || __state is not { } attempt)
            return;
        if (__result is null)
            attempt.Cache.RecordFailure(attempt.Request, Stopwatch.GetTimestamp());
        else
            attempt.Cache.ForgetFailure(attempt.Request); // Never cache a successful path.
    }

    internal readonly record struct Attempt(SearchCache Cache, (Point Destination, int Limit) Request);

    internal sealed class SearchCache
    {
        private const int Capacity = 8;
        private readonly Dictionary<(Point Destination, int Limit), long> expirations = new();
        private GameLocation? location;
        private xTile.Map? map;
        private Point start;
        private int day;
        private int time;

        internal void SetContext(GameLocation location, Point start, int day, int time)
        {
            if (ReferenceEquals(this.location, location) && ReferenceEquals(map, location.map)
                && this.start == start && this.day == day && this.time == time)
                return;

            this.location = location;
            map = location.map;
            this.start = start;
            this.day = day;
            this.time = time;
            expirations.Clear();
        }

        internal bool HasRecentFailure((Point Destination, int Limit) request, long now)
            => expirations.TryGetValue(request, out long expires) && now < expires;

        internal void RecordFailure((Point Destination, int Limit) request, long now)
        {
            // Keep separate failures for alternating destinations without growing
            // unbounded when a mod requests a new path on every update.
            if (expirations.Count == Capacity && !expirations.ContainsKey(request))
                expirations.Remove(expirations.MinBy(static entry => entry.Value).Key);
            expirations[request] = now + Stopwatch.Frequency;
        }

        internal void ForgetFailure((Point Destination, int Limit) request) => expirations.Remove(request);
    }
}
