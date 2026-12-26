using System.Diagnostics;

namespace Earworm;

/// <summary>Borderless splash: fades in, holds, fades out. Click or press a key to skip.</summary>
sealed class SplashForm : Form
{
    const int FadeInMs = 300, HoldMs = 1400, FadeOutMs = 350;

    readonly Image art = AppAssets.LoadImage("splash.png");
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 15 };
    readonly Stopwatch clock = new Stopwatch();
    long fadeOutAt = FadeInMs + HoldMs;

    public SplashForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(28, 32, 48);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        ClientSize = new Size(600, 340);
        Icon = AppAssets.LoadIcon();
        Text = "Earworm";
        Opacity = 0;

        timer.Tick += Timer_Tick;
        Click += (s, e) => Skip();
        KeyDown += (s, e) => Skip();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (art == null) { Close(); return; } // no artwork: don't hold anyone up
        clock.Start();
        timer.Start();
    }

    void Skip()
    {
        long now = clock.ElapsedMilliseconds;
        if (now < fadeOutAt) fadeOutAt = now; // start fading out right away
    }

    void Timer_Tick(object sender, EventArgs e)
    {
        long t = clock.ElapsedMilliseconds;
        double fadeIn = Math.Min(1.0, t / (double)FadeInMs);
        double fadeOut = t <= fadeOutAt ? 1.0 : 1.0 - (t - fadeOutAt) / (double)FadeOutMs;
        double o = Math.Min(fadeIn, fadeOut);

        if (o <= 0)
        {
            timer.Stop();
            Close();
            return;
        }
        Opacity = o;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (art != null)
        {
            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(art, ClientRectangle);
        }
        base.OnPaint(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            art?.Dispose();
        }
        base.Dispose(disposing);
    }
}
