namespace Earworm;

/// <summary>
/// Audio playback on Windows' built-in media engine (the WPF MediaPlayer,
/// Media Foundation underneath). Plays MP3, WAV, WMA, M4A, AAC and FLAC.
/// Create and use it on the UI thread.
/// </summary>
sealed class AudioEngine : IDisposable
{
    readonly System.Windows.Media.MediaPlayer mp = new System.Windows.Media.MediaPlayer();
    string mode = "";
    int volume = 700; // 0..1000

    /// <summary>Raised when a file can't be played: (path, message).</summary>
    public event Action<string, string> Failed;

    public bool IsOpen { get; private set; }
    public string FilePath { get; private set; } = "";

    public AudioEngine()
    {
        mp.MediaEnded += (s, e) => mode = "stopped";
        mp.MediaFailed += (s, e) =>
        {
            mode = "stopped";
            Failed?.Invoke(FilePath, e.ErrorException?.Message ?? "Unknown error");
        };
    }

    public void Open(string path)
    {
        Close();
        FilePath = path;
        mp.Open(new Uri(Path.GetFullPath(path), UriKind.Absolute));
        mp.Volume = volume / 1000.0;
        IsOpen = true;
        mode = "stopped";
    }

    public void Play()
    {
        if (!IsOpen) return;
        mp.Play();
        mode = "playing";
    }

    public void PlayFrom(int ms)
    {
        if (!IsOpen) return;
        mp.Position = TimeSpan.FromMilliseconds(ms);
        mp.Play();
        mode = "playing";
    }

    public void Pause()
    {
        if (!IsOpen) return;
        mp.Pause();
        mode = "paused";
    }

    public void Resume() => Play();

    public void SeekTo(int ms)
    {
        if (!IsOpen) return;
        mp.Position = TimeSpan.FromMilliseconds(ms);
    }

    public void Stop()
    {
        if (!IsOpen) return;
        mp.Stop();
        mode = "stopped";
    }

    public void Close()
    {
        if (!IsOpen) return;
        mp.Close();
        IsOpen = false;
        mode = "";
    }

    /// <summary>"playing", "paused", "stopped", or "" when nothing is open.</summary>
    public string Mode => IsOpen ? mode : "";

    public int Length => IsOpen && mp.NaturalDuration.HasTimeSpan
        ? (int)mp.NaturalDuration.TimeSpan.TotalMilliseconds : 0;

    public int Position => IsOpen ? (int)mp.Position.TotalMilliseconds : 0;

    /// <summary>0..1000</summary>
    public int Volume
    {
        get => volume;
        set { volume = Math.Clamp(value, 0, 1000); mp.Volume = volume / 1000.0; }
    }

    public void Dispose() => Close();
}
