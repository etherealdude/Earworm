using System.Diagnostics;

namespace Earworm;

/// <summary>The About window: a little bragging, and a remedy for humanity.</summary>
sealed class AboutForm : Form
{
    /// <summary>Wilderness Digital's Facebook page.</summary>
    public const string FacebookUrl = "https://www.facebook.com/"; // TODO: your page link

    readonly Image logo = AppAssets.LoadImage("wilderness-digital.png");
    readonly Image worm = AppAssets.LoadImage("earworm-logo.png");
    readonly Font titleFont = new Font("Segoe UI", 24F, FontStyle.Bold);
    readonly Font tagFont = new Font("Segoe UI", 10F, FontStyle.Italic);
    readonly Font headFont = new Font("Segoe UI", 11F, FontStyle.Bold);
    readonly Font bodyFont = new Font("Segoe UI", 9.5F);
    readonly Font remedyFont = new Font("Georgia", 10.5F, FontStyle.Italic);

    static readonly Color Ink = Color.FromArgb(28, 32, 48);
    static readonly Color Accent = Color.FromArgb(65, 105, 225); // royal blue, like the playing track

    public AboutForm(int trackCount)
    {
        Text = "About Earworm";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        ClientSize = new Size(500, 680);
        BackColor = Color.White;
        Icon = AppAssets.LoadIcon();

        // ---- header
        var header = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = Ink };
        header.Controls.Add(new Label
        {
            Text = "Earworm",
            Font = titleFont,
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(18, 10)
        });
        header.Controls.Add(new Label
        {
            Text = "Plays your music. Then plays it again, differently.",
            Font = tagFont,
            ForeColor = Color.FromArgb(170, 190, 255),
            AutoSize = true,
            Location = new Point(22, 60)
        });
        if (worm != null)
        {
            header.Controls.Add(new PictureBox
            {
                Image = worm,
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(84, 84),
                Location = new Point(500 - 96, 6),
                BackColor = Color.Transparent
            });
        }

        // ---- body
        var body = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(18, 14, 18, 8)
        };
        int w = 500 - 36 - SystemInformation.VerticalScrollBarWidth;

        body.Controls.Add(Heading("Bragging rights"));
        body.Controls.Add(Bullet("Zero NuGet packages, zero ads, zero accounts, zero tracking. " +
                                 "Earworm doesn't know who you are, and it likes it that way.", w));
        body.Controls.Add(Bullet("An honest shuffle: every song gets its turn before any song gets an encore. " +
                                 "Most \"random\" buttons can't promise that.", w));
        body.Controls.Add(Bullet("Remembers your playlist, your volume and where you left off, " +
                                 "and skips files it can't play without making a fuss.", w));
        body.Controls.Add(Bullet("Answers to your keyboard's media keys, even when it's hiding behind other windows.", w));
        if (trackCount > 0)
            body.Controls.Add(Bullet($"Right now it's looking after {trackCount:N0} " +
                                     (trackCount == 1 ? "song." : "songs."), w));
        body.Controls.Add(Bullet("Written on Christmas Eve 2026 in Wilderness, on the Garden Route, " +
                                 "by Andre of Wilderness Digital and Claude (Anthropic). " +
                                 "The first engine fell over; the second one sings. That's software.", w));

        body.Controls.Add(Heading("A remedy for humanity"));
        body.Controls.Add(Remedy("Shuffle is a small lesson in grace. You don't get to choose the next song, " +
                                 "only how you meet it. Most of life arrives in that order.", w));
        body.Controls.Add(Remedy("So here is the remedy, such as it is: listen before you skip. " +
                                 "The song you would never have picked is sometimes the one you needed, " +
                                 "and the same is true of people. Every one of us is a single track on a " +
                                 "very long playlist, and none of us gets to hear the whole thing. " +
                                 "Be kind to the tracks next to yours.", w));
        body.Controls.Add(Para("Dosage: one song, eyes closed, no screen. Repeat as needed. " +
                               "No known side effects, apart from humming.", w, Color.DimGray));

        body.Controls.Add(Heading("Need software built?"));
        body.Controls.Add(Para("Earworm is a free taste of what Wilderness Digital does: custom software, " +
                               "apps and social-media content, made on the Garden Route for anywhere. " +
                               "If you need something built, come and say hello.", w, Ink));
        if (logo != null)
        {
            var pic = new PictureBox
            {
                Image = logo,
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(230, 151),
                Cursor = Cursors.Hand,
                Margin = new Padding((w - 230) / 2, 4, 0, 4)
            };
            pic.Click += (s, e) => OpenUrl(FacebookUrl);
            body.Controls.Add(pic);
        }
        var fb = new LinkLabel
        {
            Text = "Find Wilderness Digital on Facebook",
            Font = headFont,
            LinkColor = Accent,
            ActiveLinkColor = Ink,
            AutoSize = true,
            Margin = new Padding(0, 2, 0, 12)
        };
        fb.LinkClicked += (s, e) => OpenUrl(FacebookUrl);
        body.Controls.Add(fb);

        // ---- footer
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 50 };
        string version = System.Windows.Forms.Application.ProductVersion.Split('+')[0];
        footer.Controls.Add(new Label
        {
            Text = "Version " + version + "  ·  Wilderness Digital",
            Font = bodyFont,
            ForeColor = Color.Gray,
            AutoSize = true,
            Location = new Point(18, 17)
        });
        var ok = new Button
        {
            Text = "Back to the music",
            DialogResult = DialogResult.OK,
            Size = new Size(140, 30),
            Location = new Point(500 - 158, 10),
            UseVisualStyleBackColor = true
        };
        footer.Controls.Add(ok);
        AcceptButton = ok;
        CancelButton = ok;

        // Fill first, then the edges (WinForms docks the last-added control first).
        Controls.Add(body);
        Controls.Add(footer);
        Controls.Add(header);
    }

    static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // No browser? Nothing sensible to do.
        }
    }

    Label Heading(string text) => new Label
    {
        Text = text,
        Font = headFont,
        ForeColor = Accent,
        AutoSize = true,
        Margin = new Padding(0, 10, 0, 6)
    };

    Label Bullet(string text, int width) => new Label
    {
        Text = "\u2022  " + text,
        Font = bodyFont,
        ForeColor = Ink,
        AutoSize = true,
        MaximumSize = new Size(width, 0),
        Margin = new Padding(0, 0, 0, 6)
    };

    Label Remedy(string text, int width) => new Label
    {
        Text = text,
        Font = remedyFont,
        ForeColor = Ink,
        AutoSize = true,
        MaximumSize = new Size(width, 0),
        Margin = new Padding(0, 0, 0, 10)
    };

    Label Para(string text, int width, Color color) => new Label
    {
        Text = text,
        Font = bodyFont,
        ForeColor = color,
        AutoSize = true,
        MaximumSize = new Size(width, 0),
        Margin = new Padding(0, 2, 0, 6)
    };

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            titleFont.Dispose();
            tagFont.Dispose();
            headFont.Dispose();
            bodyFont.Dispose();
            remedyFont.Dispose();
            logo?.Dispose();
            worm?.Dispose();
        }
    }
}
