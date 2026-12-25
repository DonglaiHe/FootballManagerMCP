using System.Text.Json;

namespace FootballManager.CareerEntry;

// The old one-byte 0/1 protocol remains reserved for the club career entry.
public static class UiFrame
{
    public const byte Prefix = 2;

    public static async Task WriteAsync(Stream pipe, UiRequest request, CancellationToken token)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(request);
        if (bytes.Length > UiRequest.MaxBytes)
        {
            throw new InvalidDataException("UI request too large.");
        }

        await pipe.WriteAsync(new byte[] { Prefix, (byte)(bytes.Length >> 8), (byte)bytes.Length }, token);
        await pipe.WriteAsync(bytes, token);
        await pipe.FlushAsync(token);
    }

    public static async Task<UiRequest> ReadBodyAsync(Stream pipe, CancellationToken token)
    {
        var header = await ReadAsync(pipe, 2, token);
        var length = (header[0] << 8) + header[1];
        if (length is 0 or > UiRequest.MaxBytes)
        {
            throw new InvalidDataException("Bad UI frame length.");
        }

        return JsonSerializer.Deserialize<UiRequest>(await ReadAsync(pipe, length, token))
               ?? throw new InvalidDataException("Empty UI request.");
    }

    private static async Task<byte[]> ReadAsync(Stream pipe, int size, CancellationToken token)
    {
        var bytes = new byte[size];
        var pos = 0;
        while (pos < size)
        {
            var n = await pipe.ReadAsync(bytes.AsMemory(pos), token);
            if (n == 0)
            {
                throw new EndOfStreamException();
            }
            pos += n;
        }
        return bytes;
    }
}
