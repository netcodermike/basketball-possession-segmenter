using System.Text.Json;

try
{
    if (args.Length != 1) throw new ArgumentException("Pass one JSON input file");
    using var data = JsonDocument.Parse(File.ReadAllText(args[0]));
    CheckFields(data.RootElement);
    Console.WriteLine(JsonSerializer.Serialize(Analyze(data.RootElement)));
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or ArithmeticException or IndexOutOfRangeException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static void CheckFields(JsonElement node)
{
    if (node.ValueKind == JsonValueKind.Array)
    {
        foreach (var item in node.EnumerateArray()) CheckFields(item);
    }
    else if (node.ValueKind == JsonValueKind.Object)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in node.EnumerateObject())
        {
            if (!keys.Add(field.Name)) throw new ArgumentException($"Duplicate field: {field.Name}");
            CheckFields(field.Value);
        }
    }
}

static object Analyze(JsonElement data)
{
    var teams = data.GetProperty("teams").EnumerateArray().Select(value =>
        value.GetString()?.Trim() ?? "").ToArray();
    if (teams.Length != 2 || teams.Any(string.IsNullOrWhiteSpace) || teams[0] == teams[1])
        throw new ArgumentException("Supply two distinct, nonempty team names.");
    var totals = new long[2];
    int longest = 0;
    var segments = new List<object>();
    int period = 0;
    foreach (var row in data.GetProperty("periods").EnumerateArray())
    {
        period++;
        int duration = row.GetProperty("duration_seconds").GetInt32();
        if (duration <= 0) throw new ArgumentException($"Period {period} needs a positive duration.");
        int team = TeamIndex(row.GetProperty("starting_team"), teams);
        int startClock = duration;
        int previousClock = duration;
        int points = 0;
        foreach (var item in row.GetProperty("events").EnumerateArray())
        {
            int clock = item.GetProperty("clock_seconds").GetInt32();
            if (clock < 0 || clock > previousClock)
                throw new ArgumentException($"Period {period} clocks must be non-increasing and nonnegative.");
            previousClock = clock;
            if (TeamIndex(item.GetProperty("team"), teams) != team)
                throw new ArgumentException($"The event at {clock} seconds in period {period} is for the wrong team.");
            string kind = item.GetProperty("type").GetString() ?? "";
            switch (kind)
            {
                case "score":
                    int scored = item.GetProperty("points").GetInt32();
                    if (scored < 1 || scored > 3) throw new ArgumentException("Each score must be between 1 and 3 points.");
                    totals[team] += scored;
                    points = checked(points + scored);
                    if (item.TryGetProperty("retain_possession", out var retain) && retain.GetBoolean()) continue;
                    break;
                case "turnover":
                    break;
                default:
                    throw new ArgumentException($"Unsupported event type: {kind}.");
            }
            Finish(clock, kind);
            team = 1 - team;
        }
        if (startClock > 0 || points > 0) Finish(0, "period_end");

        void Finish(int endClock, string reason)
        {
            longest = Math.Max(longest, startClock - endClock);
            segments.Add(new { period, team = teams[team], start_clock_seconds = startClock,
                end_clock_seconds = endClock, elapsed_seconds = startClock - endClock,
                points, end_reason = reason });
            startClock = endClock;
            points = 0;
        }
    }
    if (period == 0) throw new ArgumentException("Supply at least one period.");
    return new { longest_possession_seconds = longest, possessions = segments.Count,
        score = teams.Select((team, index) => new { team, points = totals[index] }).ToArray(), segments };
}

static int TeamIndex(JsonElement label, string[] teams)
{
    int index = Array.IndexOf(teams, label.GetString()?.Trim());
    if (index < 0) throw new ArgumentException("A period or event refers to an unknown team.");
    return index;
}
