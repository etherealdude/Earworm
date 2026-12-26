using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Earworm;

public partial class MainForm : Form
{
    static readonly string[] AudioExt = { ".mp3", ".wav", ".wma", ".m4a", ".aac", ".flac" };
    static readonly string[] ListExt = { ".m3u", ".m3u8" };

    readonly AudioEngine player = new AudioEngine();
    readonly List<string> tracks = new List<string>();
    readonly Random rng = new Random();
    readonly Stopwatch sinceStart = new Stopwatch();
    readonly string[] startupArgs;
    readonly string appDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Earworm");
    Font boldFont;

    List<int> shuffleOrder = new List<int>();
    int shufflePos = -1;
    int current = -1;            // index of the loaded / last played track
    bool currentDetached;        // the playing track was removed from the list
    int highlighted = -1;
    bool wantPlaying;            // the user expects music to be playing
    bool seeking;                // the user is dragging the seek bar
    int failStreak;              // unplayable files skipped in a row
    string savedCurrent = "";
    string lastFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);

    string SettingsPath => Path.Combine(appDir, "settings.ini");
    string LastListPath => Path.Combine(appDir, "last.m3u8");

    // Parameterless constructor keeps the Visual Studio designer happy.
    public MainForm() : this(Array.Empty<string>()) { }

    public MainForm(string[] args)
    {
        InitializeComponent();
        startupArgs = args ?? Array.Empty<string>();
        boldFont = new Font(lvPlaylist.Font, FontStyle.Bold);
        player.Failed += Player_Failed;
        Icon = AppAssets.LoadIcon() ?? Icon;
        Shown += (s, e) => Activate(); // come to the front after the splash
    }

    void Player_Failed(string path, string message)
    {
        // Only react if it's the song we're actually on.
        if (current < 0 || current >= tracks.Count || tracks[current] != path) return;
        wantPlaying = false;
        SkipBroken(current, message);
    }

    void SkipBroken(int i, string message)
    {
        SetStatus($"Skipped {Path.GetFileName(tracks[i])}: {message}");
        failStreak++;
        if (failStreak < Math.Min(tracks.Count, 25))
        {
            BeginInvoke(new Action(() => PlayIndex(NextIndex())));
        }
        else
        {
            failStreak = 0;
            StopPlayback();
            lblNowPlaying.Text = "Can't play these files";
        }
    }

    // ------------------------------------------------------------------ startup / shutdown

    void MainForm_Load(object sender, EventArgs e)
    {
        LoadSettings();

        if (startupArgs.Length > 0)
        {
            // Started with files ("Open with" / drag onto the exe): play them.
            AddPaths(startupArgs);
            if (tracks.Count > 0) PlayManual(0);
        }
        else if (File.Exists(LastListPath))
        {
            AddPaths(new[] { LastListPath });
            int i = tracks.IndexOf(savedCurrent);
            if (i >= 0)
            {
                current = i;
                BuildShuffle();
                Highlight();
                lvPlaylist.Items[i].EnsureVisible();
                lblNowPlaying.Text = "Ready: " + Path.GetFileNameWithoutExtension(tracks[i]);
            }
        }

        timer1.Start();
    }

    void MainForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        timer1.Stop();
        SaveSettings();
        player.Dispose();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        boldFont?.Dispose();
        boldFont = null;
        base.OnFormClosed(e);
    }

    // ------------------------------------------------------------------ playlist building

    void AddPaths(IEnumerable<string> paths)
    {
        var opts = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        Cursor = Cursors.WaitCursor;
        try
        {
            foreach (var p in paths)
            {
                try
                {
                    if (Directory.Exists(p))
                    {
                        var files = Directory.EnumerateFiles(p, "*.*", opts)
                                             .Where(IsAudio)
                                             .OrderBy(f => f, StringComparer.OrdinalIgnoreCase);
                        tracks.AddRange(files);
                        lastFolder = p;
                    }
                    else if (File.Exists(p))
                    {
                        if (IsPlaylist(p)) tracks.AddRange(ReadPlaylist(p));
                        else if (IsAudio(p)) tracks.Add(p);
                    }
                }
                catch (Exception ex)
                {
                    SetStatus("Couldn't read " + p + ": " + ex.Message);
                }
            }
        }
        finally
        {
            Cursor = Cursors.Default;
        }
        RefreshList();
        BuildShuffle();
    }

    static bool IsAudio(string f) => AudioExt.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase);
    static bool IsPlaylist(string f) => ListExt.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase);

    static List<string> ReadPlaylist(string file)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(file)) ?? "";
        var list = new List<string>();
        foreach (var raw in File.ReadAllLines(file))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;
            try
            {
                var path = Path.IsPathRooted(line) ? line : Path.GetFullPath(Path.Combine(dir, line));
                if (File.Exists(path) && IsAudio(path)) list.Add(path);
            }
            catch
            {
                // skip lines that aren't usable paths (URLs etc.)
            }
        }
        return list;
    }

    void SavePlaylist(string file)
    {
        var lines = new List<string> { "#EXTM3U" };
        lines.AddRange(tracks);
        File.WriteAllLines(file, lines, new UTF8Encoding(false));
    }

    void RefreshList()
    {
        lvPlaylist.BeginUpdate();
        lvPlaylist.Items.Clear();
        var items = new ListViewItem[tracks.Count];
        for (int i = 0; i < tracks.Count; i++)
        {
            string folder = Path.GetFileName(Path.GetDirectoryName(tracks[i]) ?? "") ?? "";
            items[i] = new ListViewItem(new[]
            {
                (i + 1).ToString(),
                Path.GetFileNameWithoutExtension(tracks[i]),
                folder
            });
        }
        lvPlaylist.Items.AddRange(items);
        lvPlaylist.EndUpdate();
        highlighted = -1;
        Highlight();
        UpdateCount();
    }

    void Highlight()
    {
        if (highlighted >= 0 && highlighted < lvPlaylist.Items.Count)
        {
            var old = lvPlaylist.Items[highlighted];
            old.Font = lvPlaylist.Font;
            old.ForeColor = lvPlaylist.ForeColor;
        }
        highlighted = -1;
        if (!currentDetached && current >= 0 && current < lvPlaylist.Items.Count && boldFont != null)
        {
            var it = lvPlaylist.Items[current];
            it.Font = boldFont;
            it.ForeColor = Color.RoyalBlue;
            highlighted = current;
        }
    }

    // ------------------------------------------------------------------ shuffle / order

    void BuildShuffle()
    {
        int n = tracks.Count;
        shuffleOrder = Enumerable.Range(0, n).ToList();
        for (int i = n - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (shuffleOrder[i], shuffleOrder[j]) = (shuffleOrder[j], shuffleOrder[i]);
        }
        shufflePos = -1;
        if (!currentDetached && current >= 0 && current < n)
        {
            // The current track counts as "already played" in the new order.
            int k = shuffleOrder.IndexOf(current);
            (shuffleOrder[0], shuffleOrder[k]) = (shuffleOrder[k], shuffleOrder[0]);
            shufflePos = 0;
        }
    }

    int NextIndex()
    {
        int n = tracks.Count;
        if (n == 0) return -1;

        if (chkShuffle.Checked)
        {
            if (shuffleOrder.Count != n) BuildShuffle();
            shufflePos++;
            if (shufflePos >= n)
            {
                if (!chkRepeat.Checked) { shufflePos = n - 1; return -1; }
                // Everything played once: deal a fresh random order.
                int last = current;
                current = -1;
                BuildShuffle();
                current = last;
                if (n > 1 && shuffleOrder[0] == last)
                    (shuffleOrder[0], shuffleOrder[1]) = (shuffleOrder[1], shuffleOrder[0]);
                shufflePos = 0;
            }
            return shuffleOrder[shufflePos];
        }

        if (current + 1 < n) return current + 1;
        return chkRepeat.Checked ? 0 : -1;
    }

    int PrevIndex()
    {
        int n = tracks.Count;
        if (n == 0) return -1;

        if (chkShuffle.Checked && shuffleOrder.Count == n)
        {
            if (shufflePos > 0) { shufflePos--; return shuffleOrder[shufflePos]; }
            return Math.Max(current, 0);
        }

        if (current > 0) return current - 1;
        return chkRepeat.Checked ? n - 1 : 0;
    }

    // ------------------------------------------------------------------ playback

    /// <summary>Play a track the user picked, keeping the shuffle order sensible.</summary>
    void PlayManual(int i)
    {
        if (i < 0 || i >= tracks.Count) return;
        if (chkShuffle.Checked && shuffleOrder.Count == tracks.Count)
        {
            int k = shuffleOrder.IndexOf(i);
            int target = Math.Max(0, Math.Min(shufflePos + 1, tracks.Count - 1));
            if (k > target)
            {
                (shuffleOrder[k], shuffleOrder[target]) = (shuffleOrder[target], shuffleOrder[k]);
                shufflePos = target;
            }
            else
            {
                shufflePos = k;
            }
        }
        PlayIndex(i);
    }

    void PlayIndex(int i)
    {
        if (i < 0 || i >= tracks.Count)
        {
            StopPlayback();
            SetStatus("End of playlist");
            return;
        }

        current = i;
        currentDetached = false;
        Highlight();

        try
        {
            player.Open(tracks[i]);
            player.Volume = tbVolume.Value * 10;
            player.Play();
        }
        catch (Exception ex)
        {
            SkipBroken(i, ex.Message);
            return;
        }

        wantPlaying = true;
        sinceStart.Restart();

        int len = player.Length;
        tbSeek.Maximum = Math.Max(1, len);
        tbSeek.Value = 0;
        UpdateTime(0, len);

        string title = Path.GetFileNameWithoutExtension(tracks[i]);
        lblNowPlaying.Text = title;
        Text = title + " - Earworm";
        btnPlay.Text = "Pause";
        lvPlaylist.Items[i].EnsureVisible();
        SetStatus($"Playing track {i + 1} of {tracks.Count}");
    }

    void TogglePlay()
    {
        if (tracks.Count == 0)
        {
            SetStatus("Add some music first (Add files, Add folder or Random tunes)");
            return;
        }

        if (!player.IsOpen)
        {
            int i = SelectedIndex();
            if (i < 0) i = current;
            if (i < 0) i = NextIndex();
            PlayManual(i);
            return;
        }

        if (wantPlaying)
        {
            player.Pause();
            wantPlaying = false;
            btnPlay.Text = "Play";
            SetStatus("Paused");
            return;
        }

        try
        {
            if (player.Mode == "paused") player.Resume();
            else player.Play();
            wantPlaying = true;
            sinceStart.Restart();
            btnPlay.Text = "Pause";
            SetStatus("Playing");
        }
        catch (Exception ex)
        {
            SetStatus("Can't play: " + ex.Message);
        }
    }

    void StopPlayback()
    {
        wantPlaying = false;
        player.Stop();
        btnPlay.Text = "Play";
        if (!seeking) tbSeek.Value = 0;
        UpdateTime(0, player.Length);
    }

    void PlayNext() => PlayIndex(NextIndex());

    void PlayPrev()
    {
        // Like most players: "Prev" restarts the song if you're more than 3 s in.
        if (player.IsOpen && player.Position > 3000 && current >= 0 && !currentDetached)
            PlayIndex(current);
        else
            PlayIndex(PrevIndex());
    }

    void timer1_Tick(object sender, EventArgs e)
    {
        if (!player.IsOpen) return;

        int len = player.Length;
        int pos = player.Position;
        if (!seeking)
        {
            if (len > 0 && tbSeek.Maximum != len) tbSeek.Maximum = len;
            tbSeek.Value = Math.Clamp(pos, tbSeek.Minimum, tbSeek.Maximum);
        }
        UpdateTime(pos, len);
        if (pos > 2000) failStreak = 0;

        // Track finished: move on.
        if (wantPlaying && sinceStart.ElapsedMilliseconds > 800 && player.Mode == "stopped")
        {
            wantPlaying = false;
            PlayNext();
        }
    }

    // ------------------------------------------------------------------ UI events

    void btnPlay_Click(object sender, EventArgs e) => TogglePlay();
    void btnStop_Click(object sender, EventArgs e) { StopPlayback(); SetStatus("Stopped"); }
    void btnNext_Click(object sender, EventArgs e) => PlayNext();
    void btnPrev_Click(object sender, EventArgs e) => PlayPrev();

    void lvPlaylist_ItemActivate(object sender, EventArgs e)
    {
        int i = SelectedIndex();
        if (i >= 0) PlayManual(i);
    }

    void chkShuffle_CheckedChanged(object sender, EventArgs e) => BuildShuffle();

    void tbVolume_ValueChanged(object sender, EventArgs e)
    {
        player.Volume = tbVolume.Value * 10;
        SetStatus($"Volume {tbVolume.Value}%");
    }

    void tbSeek_MouseDown(object sender, MouseEventArgs e) => seeking = true;

    void tbSeek_MouseUp(object sender, MouseEventArgs e)
    {
        SeekToBar();
        seeking = false;
    }

    void tbSeek_Scroll(object sender, EventArgs e)
    {
        // Mouse wheel / keyboard on the bar (dragging is handled on MouseUp).
        if (!seeking) SeekToBar();
    }

    void SeekToBar()
    {
        if (!player.IsOpen) return;
        if (wantPlaying)
        {
            player.PlayFrom(tbSeek.Value);
            sinceStart.Restart();
        }
        else
        {
            player.SeekTo(tbSeek.Value);
        }
        UpdateTime(tbSeek.Value, player.Length);
    }

    void btnAddFiles_Click(object sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog
        {
            Multiselect = true,
            Title = "Add music",
            InitialDirectory = lastFolder,
            Filter = "Audio (*.mp3;*.wav;*.wma;*.m4a;*.aac;*.flac)|*.mp3;*.wav;*.wma;*.m4a;*.aac;*.flac|Playlists (*.m3u;*.m3u8)|*.m3u;*.m3u8|All files (*.*)|*.*"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        lastFolder = Path.GetDirectoryName(dlg.FileNames[0]) ?? lastFolder;
        AddPaths(dlg.FileNames);
    }

    void btnAddFolder_Click(object sender, EventArgs e)
    {
        string folder = PickFolder("Add every song in a folder (and its subfolders)");
        if (folder != null) AddPaths(new[] { folder });
    }

    void btnRandom_Click(object sender, EventArgs e)
    {
        string folder = PickFolder("Pick a music folder to play at random");
        if (folder == null) return;

        StopPlayback();
        player.Close();
        tracks.Clear();
        current = -1;
        currentDetached = false;
        AddPaths(new[] { folder });

        if (tracks.Count == 0)
        {
            lblNowPlaying.Text = "Nothing playing";
            SetStatus("No music files in that folder");
            return;
        }

        chkRepeat.Checked = true;
        if (chkShuffle.Checked) BuildShuffle();
        else chkShuffle.Checked = true; // CheckedChanged rebuilds the order
        PlayIndex(NextIndex());
    }

    void btnRemove_Click(object sender, EventArgs e) => RemoveSelected();

    void lblAbout_Click(object sender, EventArgs e)
    {
        using var about = new AboutForm(tracks.Count);
        about.ShowDialog(this);
    }

    void btnClear_Click(object sender, EventArgs e)
    {
        StopPlayback();
        player.Close();
        tracks.Clear();
        current = -1;
        currentDetached = false;
        RefreshList();
        BuildShuffle();
        lblNowPlaying.Text = "Nothing playing";
        Text = "Earworm";
        SetStatus("Playlist cleared");
    }

    void btnLoad_Click(object sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Load playlist",
            Filter = "Playlists (*.m3u;*.m3u8)|*.m3u;*.m3u8|All files (*.*)|*.*"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        StopPlayback();
        player.Close();
        tracks.Clear();
        current = -1;
        currentDetached = false;
        AddPaths(new[] { dlg.FileName });
        lblNowPlaying.Text = "Nothing playing";
        Text = "Earworm";
        SetStatus($"Loaded {tracks.Count} tracks from {Path.GetFileName(dlg.FileName)}");
    }

    void btnSave_Click(object sender, EventArgs e)
    {
        using var dlg = new SaveFileDialog
        {
            Title = "Save playlist",
            Filter = "Playlist (*.m3u8)|*.m3u8|Playlist (*.m3u)|*.m3u",
            FileName = "playlist.m3u8"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            SavePlaylist(dlg.FileName);
            SetStatus("Saved " + Path.GetFileName(dlg.FileName));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Couldn't save playlist", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    void lvPlaylist_DragEnter(object sender, DragEventArgs e)
    {
        e.Effect = e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    void lvPlaylist_DragDrop(object sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is string[] files)
        {
            int before = tracks.Count;
            AddPaths(files);
            SetStatus($"Added {tracks.Count - before} tracks");
        }
    }

    void MainForm_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Space:
            case Keys.MediaPlayPause:
                TogglePlay();
                break;
            case Keys.MediaNextTrack:
                PlayNext();
                break;
            case Keys.MediaPreviousTrack:
                PlayPrev();
                break;
            case Keys.MediaStop:
                StopPlayback();
                break;
            case Keys.Right when e.Control:
                PlayNext();
                break;
            case Keys.Left when e.Control:
                PlayPrev();
                break;
            case Keys.Delete:
                RemoveSelected();
                break;
            case Keys.A when e.Control:
                lvPlaylist.BeginUpdate();
                foreach (ListViewItem it in lvPlaylist.Items) it.Selected = true;
                lvPlaylist.EndUpdate();
                break;
            default:
                return;
        }
        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    // ------------------------------------------------------------------ helpers

    void RemoveSelected()
    {
        var sel = lvPlaylist.SelectedIndices.Cast<int>().OrderByDescending(x => x).ToList();
        if (sel.Count == 0) return;

        bool removedCurrent = sel.Contains(current);
        int below = sel.Count(x => x < current);
        foreach (int i in sel) tracks.RemoveAt(i);

        if (current >= 0)
        {
            current -= below;
            if (removedCurrent)
            {
                // Keep playing it, but "Next" continues with the song that followed it.
                current -= 1;
                currentDetached = true;
            }
        }

        RefreshList();
        BuildShuffle();

        int select = Math.Min(sel.Last(), tracks.Count - 1);
        if (select >= 0)
        {
            lvPlaylist.Items[select].Selected = true;
            lvPlaylist.Items[select].Focused = true;
        }
        SetStatus($"Removed {sel.Count} track(s)");
    }

    int SelectedIndex() => lvPlaylist.SelectedIndices.Count > 0 ? lvPlaylist.SelectedIndices[0] : -1;

    string PickFolder(string description)
    {
        using var dlg = new FolderBrowserDialog
        {
            Description = description,
            UseDescriptionForTitle = true,
            InitialDirectory = lastFolder
        };
        return dlg.ShowDialog(this) == DialogResult.OK ? dlg.SelectedPath : null;
    }

    void UpdateTime(int pos, int len) => lblTime.Text = $"{Fmt(pos)} / {Fmt(len)}";

    static string Fmt(int ms)
    {
        var t = TimeSpan.FromMilliseconds(Math.Max(0, ms));
        return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss");
    }

    void SetStatus(string text) => lblStatus.Text = text;

    void UpdateCount() => lblCount.Text = tracks.Count == 1 ? "1 track" : $"{tracks.Count} tracks";

    // ------------------------------------------------------------------ settings

    void LoadSettings()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return;
            foreach (var line in File.ReadAllLines(SettingsPath))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                string val = line.Substring(eq + 1).Trim();
                switch (key)
                {
                    case "volume":
                        if (int.TryParse(val, out int vol))
                            tbVolume.Value = Math.Clamp(vol, tbVolume.Minimum, tbVolume.Maximum);
                        break;
                    case "shuffle":
                        chkShuffle.Checked = val == "1";
                        break;
                    case "repeat":
                        chkRepeat.Checked = val == "1";
                        break;
                    case "folder":
                        if (Directory.Exists(val)) lastFolder = val;
                        break;
                    case "current":
                        savedCurrent = val;
                        break;
                    case "bounds":
                        var parts = val.Split(',');
                        if (parts.Length == 4
                            && int.TryParse(parts[0], out int bx) && int.TryParse(parts[1], out int by)
                            && int.TryParse(parts[2], out int bw) && int.TryParse(parts[3], out int bh))
                        {
                            var r = new Rectangle(bx, by, bw, bh);
                            if (Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(r)))
                            {
                                StartPosition = FormStartPosition.Manual;
                                Bounds = r;
                            }
                        }
                        break;
                }
            }
        }
        catch
        {
            // Bad settings file: just use defaults.
        }
    }

    void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(appDir);
            SavePlaylist(LastListPath);
            var b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            string cur = !currentDetached && current >= 0 && current < tracks.Count ? tracks[current] : "";
            File.WriteAllLines(SettingsPath, new[]
            {
                "volume=" + tbVolume.Value,
                "shuffle=" + (chkShuffle.Checked ? "1" : "0"),
                "repeat=" + (chkRepeat.Checked ? "1" : "0"),
                "folder=" + lastFolder,
                "current=" + cur,
                $"bounds={b.X},{b.Y},{b.Width},{b.Height}"
            });
        }
        catch
        {
            // Not worth bothering the user about on exit.
        }
    }

    // ------------------------------------------------------------------ global media keys

    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);

    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    const int WM_HOTKEY = 0x0312;
    const int HK_PLAYPAUSE = 1, HK_NEXT = 2, HK_PREV = 3, HK_STOP = 4;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Keyboard media keys work even when the player isn't focused.
        // If another app already owns a key, registration just fails quietly.
        RegisterHotKey(Handle, HK_PLAYPAUSE, 0, 0xB3); // VK_MEDIA_PLAY_PAUSE
        RegisterHotKey(Handle, HK_NEXT, 0, 0xB0);      // VK_MEDIA_NEXT_TRACK
        RegisterHotKey(Handle, HK_PREV, 0, 0xB1);      // VK_MEDIA_PREV_TRACK
        RegisterHotKey(Handle, HK_STOP, 0, 0xB2);      // VK_MEDIA_STOP
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        for (int id = HK_PLAYPAUSE; id <= HK_STOP; id++) UnregisterHotKey(Handle, id);
        base.OnHandleDestroyed(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY)
        {
            switch ((int)m.WParam)
            {
                case HK_PLAYPAUSE: TogglePlay(); break;
                case HK_NEXT: PlayNext(); break;
                case HK_PREV: PlayPrev(); break;
                case HK_STOP: StopPlayback(); break;
            }
            return;
        }
        base.WndProc(ref m);
    }
}
