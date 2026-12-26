namespace FootballManager.CareerEntry;

// File creation can precede the last write. Require two matching observations and
// an exclusive read before offering the exit prompt. Reload is still a separate check.
internal sealed class SaveObservation
{
    private long bytes;
    private long modified;
    private long since;

    public bool Ready(long length, long timestamp, long now, bool readable)
    {
        if (!readable || length <= 0)
        {
            bytes = 0;
            return false;
        }
        if (bytes != length || timestamp != modified || now < since)
        {
            bytes = length;
            modified = timestamp;
            since = now;
            return false;
        }
        return now - since >= 1500;
    }
}
