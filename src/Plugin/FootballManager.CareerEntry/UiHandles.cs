namespace FootballManager.CareerEntry;

// Main-thread only. A successful dispatch invalidates every previous snapshot, including duplicates.
public sealed class UiHandles
{
    private readonly Dictionary<string, (long Created, string Path, int Identity)> entries = new();

    public void Invalidate() => entries.Clear();

    public string Add(string path, int identity, long now)
    {
        if (entries.Count >= 4096)
        {
            foreach (var expired in entries.Keys.Take(512).ToArray())
            {
                entries.Remove(expired);
            }
        }

        var id = Guid.NewGuid().ToString("N");
        entries.Add(id, (now, path, identity));
        return id;
    }

    public string? PathFor(string id, long now)
    {
        return entries.TryGetValue(id, out var e) && now - e.Created is >= 0 and < 180000 ? e.Path : null;
    }

    public bool Validate(string id, int identity, long now, bool apply)
    {
        if (PathFor(id, now) == null || entries[id].Identity != identity)
        {
            return false;
        }
        if (apply)
        {
            Invalidate();
        }
        return true;
    }
}
