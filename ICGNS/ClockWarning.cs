namespace ICGNS;

internal static class ClockWarning
{
    internal const int DefaultTime = 2800;

    internal static int NormalizeTime(int time)
    {
        // Accept both 04:00 and Stardew's extended 28:00 notation in config.json.
        if (time is >= 0 and < 600)
            time += 2400;
        return time is >= 600 and <= 2950 && time % 100 < 60 && time % 10 == 0
            ? time : DefaultTime;
    }
}
