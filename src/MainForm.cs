using static MouseRecorder.NativeMethods;

namespace MouseRecorder;

internal sealed class MainForm : Form
{
    private const string AppTitle = "Spectre Clicker";
    private const string HotkeyText = "Strg + Alt + Q";
    private const int HotkeyId = 1;
    private const uint VK_Q = 0x51;

    private enum State
    {
        Idle,
        Recording,
        Playing,
    }

    private readonly ModernButton _recordButton;
    private readonly ModernButton _stopButton;
    private readonly ModernButton _repeatButton;
    private readonly RepeatStepper _repeatCount;
    private readonly Label _statusLabel;
    private readonly Label _hotkeyCaption;
    private readonly Label _hotkeyLabel;
    private readonly System.Windows.Forms.Timer _statusTimer;
    private readonly MouseHookRecorder _recorder;

    private State _state = State.Idle;
    private Recording? _recording;
    private CancellationTokenSource? _playback;
    private bool _hotkeyRegistered;

    public MainForm()
    {
        Text = AppTitle;
        Icon = LoadAppIcon();
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = true;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        Font = new Font("Segoe UI", 10F);
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        ClientSize = new Size(404, 236);

        _recordButton = CreateButton("Record", ButtonGlyph.Record, Theme.Record, 16);
        _stopButton = CreateButton("Stop", ButtonGlyph.Stop, Theme.Text, 144);
        _repeatButton = CreateButton("Repeat", ButtonGlyph.Play, Theme.Accent, 272);

        var repeatLabel = new Label
        {
            Text = "Wiederholungen",
            AutoSize = true,
            Location = new Point(16, 86),
            ForeColor = Theme.Text,
        };
        var repeatHint = new Label
        {
            Text = "∞ = endlos  ·  Shift = ±10",
            AutoSize = true,
            Location = new Point(16, 106),
            ForeColor = Theme.TextMuted,
            Font = new Font("Segoe UI", 8.5F),
        };
        _repeatCount = new RepeatStepper
        {
            Location = new Point(272, 86),
            Size = new Size(116, 36),
            Value = 1,
        };

        var statusCard = new RoundedPanel
        {
            Location = new Point(16, 138),
            Size = new Size(372, 48),
        };
        _statusLabel = new Label
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12, 0, 12, 0),
            TextAlign = ContentAlignment.MiddleLeft,
            BackColor = Theme.Surface,
            ForeColor = Theme.TextMuted,
            AutoEllipsis = true,
        };
        statusCard.Controls.Add(_statusLabel);

        _hotkeyCaption = new Label
        {
            Text = "Notstopp jederzeit",
            AutoSize = true,
            Location = new Point(16, 202),
            ForeColor = Theme.TextMuted,
        };
        _hotkeyLabel = new Label
        {
            Text = HotkeyText,
            Location = new Point(160, 200),
            Size = new Size(228, 24),
            TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Theme.Accent,
            Font = new Font("Segoe UI Semibold", 10F),
        };

        Controls.AddRange([_recordButton, _stopButton, _repeatButton, repeatLabel, repeatHint, _repeatCount,
            statusCard, _hotkeyCaption, _hotkeyLabel]);

        _recordButton.Click += (_, _) => StartRecording();
        _stopButton.Click += (_, _) => StopAll();
        _repeatButton.Click += async (_, _) => await StartPlaybackAsync();

        _recorder = new MouseHookRecorder(() => IsHandleCreated ? Handle : IntPtr.Zero);
        _recorder.LimitReached += (_, _) => BeginInvoke(() =>
        {
            StopAll();
            MessageBox.Show(this, "Die maximale Aufnahmelänge wurde erreicht. Die Aufnahme wurde beendet.",
                AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
        });

        _statusTimer = new System.Windows.Forms.Timer { Interval = 250 };
        _statusTimer.Tick += (_, _) => UpdateStatus();

        UpdateUi();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyDarkTitleBar();
        _hotkeyRegistered = RegisterHotKey(Handle, HotkeyId, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_Q);
        if (!_hotkeyRegistered)
        {
            // Without an emergency stop an endless replay could not be interrupted, so replay stays disabled.
            _hotkeyCaption.Text = $"{HotkeyText} ist belegt";
            _hotkeyLabel.Text = "Repeat deaktiviert";
            _hotkeyLabel.ForeColor = Theme.Record;
        }

        UpdateUi();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && (int)m.WParam == HotkeyId)
        {
            StopAll();
            return;
        }

        base.WndProc(ref m);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Closing discards the recording: nothing is ever written to disk.
        _playback?.Cancel();
        _statusTimer.Stop();
        _recorder.Dispose();
        _recording = null;
        if (_hotkeyRegistered)
        {
            UnregisterHotKey(Handle, HotkeyId);
            _hotkeyRegistered = false;
        }

        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _statusTimer.Dispose();
            _recorder.Dispose();
            _playback?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void StartRecording()
    {
        if (_state != State.Idle)
        {
            return;
        }

        if (_recording is not null)
        {
            var answer = MessageBox.Show(this, "Vorhandenen Lauf überschreiben?", AppTitle,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
            {
                return;
            }
        }

        try
        {
            _recorder.Start();
        }
        catch (Exception)
        {
            MessageBox.Show(this, "Die Aufnahme konnte nicht gestartet werden.", AppTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        _recording = null;
        _state = State.Recording;
        _statusTimer.Start();
        UpdateUi();
    }

    private void StopAll()
    {
        switch (_state)
        {
            case State.Recording:
                _recording = _recorder.Stop();
                _statusTimer.Stop();
                _state = State.Idle;
                UpdateUi();
                break;
            case State.Playing:
                _playback?.Cancel(); // the playback task resets the state when it ends
                break;
        }
    }

    private async Task StartPlaybackAsync()
    {
        if (_state != State.Idle || _recording is null || !_hotkeyRegistered)
        {
            return;
        }

        _playback = new CancellationTokenSource();
        _state = State.Playing;
        UpdateUi();

        try
        {
            await MousePlayer.PlayAsync(_recording, (int)_repeatCount.Value, _playback.Token);
        }
        catch (OperationCanceledException)
        {
            // Stopped by the user.
        }
        catch (Exception)
        {
            MessageBox.Show(this, "Die Wiedergabe wurde wegen eines Fehlers abgebrochen.", AppTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _playback.Dispose();
            _playback = null;
            _state = State.Idle;
            if (!IsDisposed)
            {
                UpdateUi();
            }
        }
    }

    private void UpdateUi()
    {
        _recordButton.Enabled = _state == State.Idle;
        _stopButton.Enabled = _state != State.Idle;
        _repeatButton.Enabled = _state == State.Idle && _recording is not null && _hotkeyRegistered;
        _repeatCount.Enabled = _state == State.Idle;

        Text = _state switch
        {
            State.Recording => $"● Aufnahme – {AppTitle}",
            State.Playing => $"▶ Wiedergabe – {AppTitle}",
            _ => AppTitle,
        };

        UpdateStatus();
    }

    private void UpdateStatus()
    {
        _statusLabel.Text = _state switch
        {
            State.Recording => $"Aufnahme läuft … {Format(_recorder.Elapsed)}, {_recorder.EventCount:N0} Ereignisse",
            State.Playing => $"Wiedergabe läuft … Stoppen mit {HotkeyText}",
            _ when _recording is not null =>
                $"Lauf bereit: {Format(TimeSpan.FromSeconds(_recording.DurationTicks / (double)System.Diagnostics.Stopwatch.Frequency))}, " +
                $"{_recording.ClickCount:N0} Klicks",
            _ => "Noch kein Lauf aufgezeichnet. Mit „Record“ starten.",
        };
        _statusLabel.ForeColor = _state switch
        {
            State.Recording => Theme.Record,
            State.Playing => Theme.Accent,
            _ when _recording is not null => Theme.Text,
            _ => Theme.TextMuted,
        };
    }

    private static string Format(TimeSpan t) => t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss");

    private static ModernButton CreateButton(string text, ButtonGlyph glyph, Color glyphColor, int x)
    {
        return new ModernButton
        {
            Text = text,
            Glyph = glyph,
            GlyphColor = glyphColor,
            Location = new Point(x, 16),
            Size = new Size(116, 52),
            Font = new Font("Segoe UI Semibold", 10.5F),
        };
    }

    // Windows 11: dark title bar whose caption colour matches the window background.
    private void ApplyDarkTitleBar()
    {
        int enabled = 1;
        DwmSetWindowAttribute(Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref enabled, sizeof(int));
        int caption = Theme.ToColorRef(Theme.Background);
        DwmSetWindowAttribute(Handle, DWMWA_CAPTION_COLOR, ref caption, sizeof(int));
        int border = Theme.ToColorRef(Theme.Border);
        DwmSetWindowAttribute(Handle, DWMWA_BORDER_COLOR, ref border, sizeof(int));
        int text = Theme.ToColorRef(Theme.Text);
        DwmSetWindowAttribute(Handle, DWMWA_TEXT_COLOR, ref text, sizeof(int));
    }

    private static Icon? LoadAppIcon()
    {
        using var stream = typeof(MainForm).Assembly.GetManifestResourceStream("MouseRecorder.app.ico");
        return stream is null ? null : new Icon(stream);
    }
}
