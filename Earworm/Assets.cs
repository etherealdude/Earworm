namespace Earworm;

/// <summary>Loads the pictures embedded in Earworm.exe (see Assets folder).</summary>
static class AppAssets
{
    static Stream Open(string file) =>
        typeof(AppAssets).Assembly.GetManifestResourceStream("Earworm.Assets." + file);

    /// <summary>Returns a copy of an embedded picture, or null if it's missing.</summary>
    public static Image LoadImage(string file)
    {
        try
        {
            using var stream = Open(file);
            if (stream == null) return null;
            using var img = Image.FromStream(stream);
            return new Bitmap(img); // copy, so the stream can close
        }
        catch
        {
            return null;
        }
    }

    /// <summary>The Earworm icon, or null if it's missing.</summary>
    public static Icon LoadIcon()
    {
        try
        {
            using var stream = Open("earworm.ico");
            return stream == null ? null : new Icon(stream);
        }
        catch
        {
            return null;
        }
    }
}
