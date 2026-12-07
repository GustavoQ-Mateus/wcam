using System.Net;

namespace Wcam.App;

internal sealed class ProgressContent(Stream source, Action<double> progress) : HttpContent
{
    private const int ChunkSize = 1024 * 1024;

    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    {
        byte[] chunk = new byte[ChunkSize];
        long sent = 0;
        long total = source.Length;
        int read;
        while ((read = await source.ReadAsync(chunk)) > 0)
        {
            await stream.WriteAsync(chunk.AsMemory(0, read));
            sent += read;
            progress(total == 0 ? 1 : (double)sent / total);
        }
    }

    protected override bool TryComputeLength(out long length)
    {
        length = source.Length;
        return true;
    }
}
