namespace FootballManager.CareerEntry;

// Only the latest inspection is actionable. A successful dispatch consumes all of its options.
internal sealed class DialogTicket
{
    public string Id { get; } = Guid.NewGuid().ToString("N");
    public string[] Options { get; }
    public bool Menu { get; }

    private readonly int identity;
    private readonly long issued;
    private bool used;

    public DialogTicket(int identity, int count, bool menu, long now)
    {
        this.identity = identity;
        issued = now;
        Menu = menu;
        Options = Enumerable.Range(0, count).Select(_ => Guid.NewGuid().ToString("N")).ToArray();
    }

    public int Resolve(string? dialogId, string? optionId, int current, long now, bool apply)
    {
        if (used || Id != dialogId || current != identity || now - issued is < 0 or >= 60000)
        {
            return -1;
        }
        var index = Array.IndexOf(Options, optionId);
        if (index >= 0 && apply)
        {
            used = true;
        }
        return index;
    }
}
