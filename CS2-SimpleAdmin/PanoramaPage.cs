namespace CS2_SimpleAdmin;

internal static class PanoramaPage
{
    internal const int Size = 8;
    internal static int Count(int count) => count <= 0 ? 1 : 1 + (count - 1) / Size;

    internal static int Index(string? id, int page, int count)
    {
        const string prefix = "aaPick";
        if (count < 1 || page < 0 || page >= Count(count) || id == null ||
            id.Length != prefix.Length + 1 || !id.StartsWith(prefix, StringComparison.Ordinal)) return -1;
        int offset = id[^1] - '0';
        if (offset < 0 || offset >= Size) return -1;
        int index = page * Size + offset;
        return index < count ? index : -1;
    }
}
