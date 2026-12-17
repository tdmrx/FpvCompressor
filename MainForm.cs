using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace FpvCompressor;

public class MainForm : Form
{
    static readonly CpuPreset[] Presets = FfmpegArgs.CpuPresets;
    static readonly GpuPreset[] GpuPresets = FfmpegArgs.GpuPresets;
    static readonly string[] X265Presets = { "ultrafast", "superfast", "veryfast", "faster", "fast", "medium", "slow", "slower", "veryslow" };
    static readonly int[] Bitrates = { 32, 48, 64, 96, 128 };
    static readonly string[] VideoExt = { ".mov", ".mp4", ".mkv", ".avi", ".m4v", ".ts", ".webm", ".mts", ".m2ts", ".wmv", ".flv" };

    static readonly Color Accent = Color.FromArgb(0, 120, 212);
    static readonly Color AccentHover = Color.FromArgb(16, 110, 190);
    static readonly Color BgColor = Color.FromArgb(243, 245, 248);
    static readonly Color DropIdle = Color.FromArgb(232, 240, 250);
    static readonly Color DropActive = Color.FromArgb(190, 225, 255);

    AppSettings _s = AppSettings.Load();
    bool _suppress;
    CancellationTokenSource? _cts;
    Process? _proc;
    bool _running;

    ComboBox cbPreset = new(), cbDenoise = new(), cbX265 = new(), cbBitrate = new();
    ComboBox cbGpuPreset = new(), cbGpuMode = new(), cbGpuDenoise = new();
    NumericUpDown numGpuQp = new(), numGpuBr = new(), numGpuQvbr = new();
    TabControl tabs = new();
    Label lblDesc = new(), lblGpuDesc = new();
    TrackBar tbCrf = new();
    NumericUpDown numCrf = new();
    CheckBox chkGrain = new(), chkAudio = new(), chkOutDir = new();
    TextBox txtStart = new(), txtEnd = new(), txtOutDir = new(), txtCmd = new(), txtLog = new();
    Button btnOutBrowse = new(), btnAdd = new(), btnRemove = new(), btnClear = new(), btnStart = new(), btnCancel = new();
    Label dropZone = new(), lblFile = new(), lblOverall = new(), lblCopyHint = new();
    ListView lvQueue = new(), lvResults = new();
    ProgressBar pbFile = new(), pbAll = new();
    ContextMenuStrip resMenu = new();
    Point _dragStart;
    readonly List<Action> _tx = new();
    ComboBox cbLang = new();
    Func<string> _fileFn = () => Loc.FileNone, _overallFn = () => Loc.OverallNone;
    ToolStripMenuItem miOpen = new(), miShow = new(), miCopy = new(), miRemove = new(), miDel = new();

    // registers a text-applier (re-run on language switch) and runs it now
    void Tx(Action a) { _tx.Add(a); a(); }
    void T(Control c, Func<string> f) => Tx(() => c.Text = f());
    void Fill(ComboBox cb, Func<string[]> items) => Tx(() =>
    {
        bool prev = _suppress; _suppress = true;
        int idx = cb.SelectedIndex;
        cb.Items.Clear(); cb.Items.AddRange(items());
        if (idx >= 0 && idx < cb.Items.Count) cb.SelectedIndex = idx;
        _suppress = prev;
    });
    string CustomName => Loc.Custom;
    CpuPreset? CurCpu() { int i = cbPreset.SelectedIndex; return i >= 0 && i < Presets.Length ? Presets[i] : null; }
    GpuPreset? CurGpu() { int i = cbGpuPreset.SelectedIndex; return i >= 0 && i < GpuPresets.Length ? GpuPresets[i] : null; }
    void SetFile(Func<string> f) { _fileFn = f; lblFile.Text = f(); }
    void SetOverall(Func<string> f) { _overallFn = f; lblOverall.Text = f(); }
    static void SetQ(ListViewItem it, QStatus s, int pct = 0) { it.SubItems[2].Tag = (s, pct); it.SubItems[2].Text = Loc.Status(s, pct); }
    static bool IsDone(ListViewItem it) => it.SubItems[2].Tag is ValueTuple<QStatus, int> q && q.Item1 == QStatus.Done;

    public MainForm(string[] startupFiles) : this()
    {
        if (startupFiles.Length > 0) Shown += (_, _) => AddFiles(startupFiles);
    }

    public MainForm()
    {
        Loc.Lang = _s.Language;
        Tx(() => Text = Loc.AppTitle);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        Font = new Font("Segoe UI", 10f);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = BgColor;
        ClientSize = new Size(1240, 960);
        MinimumSize = new Size(1040, 760);
        StartPosition = FormStartPosition.CenterScreen;
        AllowDrop = true;
        DragEnter += OnDragEnterFiles;
        DragOver += OnDragEnterFiles;
        DragLeave += (_, _) => SetDropHighlight(false);
        DragDrop += OnDropFiles;

        BuildUi();
        LoadToControls();
        ApplyLanguage();
        UpdateCommandPreview();
        FormClosing += (_, e) =>
        {
            if (_running && MessageBox.Show(Loc.AskCancelExit, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            { e.Cancel = true; return; }
            _cts?.Cancel(); KillProc();
            ReadSettings().Save();
        };
    }

    // ---------------- UI construction ----------------
    void BuildUi()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(12) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 500));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        var gSettings = Group(() => Loc.GSettings, BuildSettings());
        var gFiles = Group(() => Loc.GFiles, BuildFiles());
        var gLog = Group(() => Loc.GLog, BuildLog());
        var gRes = Group(() => Loc.GResults, BuildResults());
        var gCmd = Group(() => Loc.GCmd, BuildCmd());
        var bottom = BuildBottom();

        var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty, Padding = Padding.Empty };
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 36));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 24));
        right.Controls.Add(gFiles, 0, 0); right.Controls.Add(gRes, 0, 1); right.Controls.Add(gLog, 0, 2);

        var top = BuildTopBar();
        root.Controls.Add(top, 0, 0); root.SetColumnSpan(top, 2);
        root.Controls.Add(gSettings, 0, 1);
        root.Controls.Add(right, 1, 1);
        root.Controls.Add(gCmd, 0, 2); root.SetColumnSpan(gCmd, 2);
        root.Controls.Add(bottom, 0, 3); root.SetColumnSpan(bottom, 2);
    }

    Control BuildTopBar()
    {
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Margin = new Padding(0, 0, 4, 0) };
        cbLang.DropDownStyle = ComboBoxStyle.DropDownList; cbLang.Width = 140; cbLang.Margin = new Padding(3, 0, 3, 4);
        cbLang.Items.AddRange(new object[] { "Українська", "English" });
        cbLang.SelectedIndex = Loc.Lang == "uk" ? 0 : 1;
        cbLang.SelectedIndexChanged += (_, _) =>
        {
            var l = cbLang.SelectedIndex == 0 ? "uk" : "en";
            if (l == Loc.Lang) return;
            Loc.Lang = l; ApplyLanguage();
        };
        var lbl = new Label { AutoSize = true, Margin = new Padding(3, 4, 0, 0), Font = new Font("Segoe UI Emoji", 11f) };
        T(lbl, () => Loc.LangLabel);
        bar.Controls.Add(cbLang); bar.Controls.Add(lbl);
        return bar;
    }

    void ApplyLanguage()
    {
        SuspendLayout();
        foreach (var a in _tx) a();
        miOpen.Text = Loc.MenuOpen; miShow.Text = Loc.MenuShow; miCopy.Text = Loc.MenuCopy; miRemove.Text = Loc.MenuRemove; miDel.Text = Loc.MenuDelete;
        foreach (ListViewItem it in lvQueue.Items)
        {
            if (it.SubItems[1].Tag is long len) it.SubItems[1].Text = SizeText(len);
            if (it.SubItems[2].Tag is ValueTuple<QStatus, int> q) it.SubItems[2].Text = Loc.Status(q.Item1, q.Item2);
        }
        foreach (ListViewItem it in lvResults.Items)
        {
            if (it.SubItems[1].Tag is AppSettings rs) it.SubItems[1].Text = Describe(rs);
            it.SubItems[5].Text = Loc.Status(QStatus.Done);
        }
        lblFile.Text = _fileFn(); lblOverall.Text = _overallFn();
        UpdateCpuDesc(); UpdateGpuDesc(); UpdateCommandPreview();
        ResumeLayout(true);
        FitLastColumn(lvQueue); FitLastColumn(lvResults);
    }

    static string SizeText(long len) => (len / 1048576.0).ToString("0.0", CultureInfo.CurrentCulture) + " " + Loc.MbUnit;

    GroupBox Group(Func<string> title, Control content)
    {
        var g = new GroupBox { Dock = DockStyle.Fill, Padding = new Padding(10, 6, 10, 10), Margin = new Padding(4), ForeColor = Color.FromArgb(40, 40, 40), Font = new Font("Segoe UI Semibold", 10f) };
        content.Dock = DockStyle.Fill;
        content.Font = new Font("Segoe UI", 10f);
        g.Controls.Add(content);
        T(g, title);
        return g;
    }

    static void StyleButton(Button b, bool primary = false)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.Cursor = Cursors.Hand;
        b.AutoSize = true;
        b.Padding = new Padding(10, 4, 10, 4);
        b.Margin = new Padding(4);
        b.MinimumSize = new Size(0, 34);
        if (primary)
        {
            b.BackColor = Accent; b.ForeColor = Color.White;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = AccentHover;
            b.Font = new Font("Segoe UI Semibold", 11f);
        }
        else
        {
            b.BackColor = Color.White; b.ForeColor = Color.FromArgb(30, 30, 30);
            b.FlatAppearance.BorderColor = Color.FromArgb(200, 205, 212);
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(235, 240, 246);
        }
    }

    Label L(Func<string> f) { var l = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 3, 6) }; T(l, f); return l; }

    Label Hint(Func<string> f, int maxW = 0)
    {
        var l = new Label { AutoSize = true, ForeColor = Color.Gray, Font = new Font("Segoe UI", 8.5f), Margin = new Padding(3, 0, 3, 4) };
        if (maxW > 0) l.MaximumSize = new Size(maxW, 0);
        T(l, f); return l;
    }

    static Label Desc() => new()
    {
        AutoSize = false, Height = 66, Anchor = AnchorStyles.Left | AnchorStyles.Right,
        ForeColor = Color.FromArgb(95, 100, 108), Font = new Font("Segoe UI", 9.5f), Margin = new Padding(3, 2, 3, 6),
    };

    void RowIn(TableLayoutPanel t, Func<string> label, Control c)
    {
        int r = t.RowCount++;
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        t.Controls.Add(L(label), 0, r);
        c.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        c.Margin = new Padding(3, 3, 3, 3);
        t.Controls.Add(c, 1, r);
    }

    void WideIn(TableLayoutPanel t, Control c)
    {
        int r = t.RowCount++;
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        t.Controls.Add(c, 0, r); t.SetColumnSpan(c, 2);
    }

    static TableLayoutPanel TabTable()
    {
        var tt = new TableLayoutPanel { ColumnCount = 2, Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(4) };
        tt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tt.RowCount = 0;
        return tt;
    }

    Control BuildSettings()
    {
        var t = new TableLayoutPanel { ColumnCount = 2, AutoScroll = true };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        void Row(Func<string> label, Control c) => RowIn(t, label, c);
        void Wide(Control c) { c.Margin = new Padding(3); WideIn(t, c); }
        t.RowCount = 0;

        // ---- tabs ----
        tabs.Height = 360; tabs.Anchor = AnchorStyles.Left | AnchorStyles.Right; tabs.Margin = new Padding(3, 3, 3, 8);
        var tpCpu = new TabPage { BackColor = Color.White };
        var tpGpu = new TabPage { BackColor = Color.White };
        T(tpCpu, () => Loc.TabCpu); T(tpGpu, () => Loc.TabGpu);
        tabs.TabPages.Add(tpCpu); tabs.TabPages.Add(tpGpu);
        tabs.SelectedIndexChanged += (_, _) => Changed(false);
        var c = TabTable(); var g = TabTable();
        tpCpu.Controls.Add(c); tpGpu.Controls.Add(g);

        // ---- CPU tab ----
        cbPreset.DropDownStyle = ComboBoxStyle.DropDownList;
        cbPreset.DropDownWidth = 520;
        Fill(cbPreset, () => Presets.Select(p => p.Name).Append(CustomName).ToArray());
        cbPreset.SelectedIndexChanged += (_, _) => { if (!_suppress) OnPresetChosen(); };
        RowIn(c, () => Loc.Preset, cbPreset);
        lblDesc = Desc(); WideIn(c, lblDesc);

        tbCrf.Minimum = 18; tbCrf.Maximum = 40; tbCrf.TickFrequency = 2; tbCrf.AutoSize = false; tbCrf.Height = 36;
        numCrf.Minimum = 18; numCrf.Maximum = 40; numCrf.Width = 60;
        tbCrf.ValueChanged += (_, _) => { if (numCrf.Value != tbCrf.Value) numCrf.Value = tbCrf.Value; };
        numCrf.ValueChanged += (_, _) => { if (tbCrf.Value != (int)numCrf.Value) tbCrf.Value = (int)numCrf.Value; Changed(); };
        var crfPanel = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Margin = Padding.Empty };
        crfPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        crfPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tbCrf.Dock = DockStyle.Fill; numCrf.Anchor = AnchorStyles.Right;
        crfPanel.Controls.Add(tbCrf, 0, 0); crfPanel.Controls.Add(numCrf, 1, 0);
        RowIn(c, () => Loc.CrfLabel, crfPanel);
        WideIn(c, Hint(() => Loc.CrfHint));

        T(chkGrain, () => Loc.Grain); chkGrain.AutoSize = true;
        chkGrain.CheckedChanged += (_, _) => Changed();
        WideIn(c, chkGrain);

        cbDenoise.DropDownStyle = ComboBoxStyle.DropDownList;
        Fill(cbDenoise, () => Loc.DenoiseOptions);
        cbDenoise.SelectedIndexChanged += (_, _) => Changed();
        RowIn(c, () => Loc.Denoise, cbDenoise);

        cbX265.DropDownStyle = ComboBoxStyle.DropDownList;
        cbX265.Items.AddRange(X265Presets);
        cbX265.SelectedIndexChanged += (_, _) => Changed(false);
        RowIn(c, () => Loc.Speed, cbX265);
        WideIn(c, Hint(() => Loc.SpeedHint));
        WideIn(c, new Label { Text = "", Height = 1, Margin = Padding.Empty });
        c.RowStyles[c.RowStyles.Count - 1] = new RowStyle(SizeType.Percent, 100);

        // ---- GPU tab ----
        cbGpuPreset.DropDownStyle = ComboBoxStyle.DropDownList;
        cbGpuPreset.DropDownWidth = 520;
        Fill(cbGpuPreset, () => GpuPresets.Select(p => p.Name).Append(CustomName).ToArray());
        cbGpuPreset.SelectedIndexChanged += (_, _) => { if (!_suppress) OnGpuPresetChosen(); };
        RowIn(g, () => Loc.Preset, cbGpuPreset);
        lblGpuDesc = Desc(); WideIn(g, lblGpuDesc);

        cbGpuMode.DropDownStyle = ComboBoxStyle.DropDownList;
        Fill(cbGpuMode, () => Loc.GpuModes);
        cbGpuMode.SelectedIndexChanged += (_, _) => { UpdateGpuEnable(); GpuChanged(); };
        RowIn(g, () => Loc.Mode, cbGpuMode);

        numGpuQp.Minimum = 18; numGpuQp.Maximum = 45; numGpuQp.Width = 70;
        numGpuQp.ValueChanged += (_, _) => GpuChanged();
        RowIn(g, () => Loc.GpuLevel, numGpuQp);
        numGpuQp.Anchor = AnchorStyles.Left;
        WideIn(g, Hint(() => Loc.GpuLevelHint));

        numGpuBr.Minimum = 0.5m; numGpuBr.Maximum = 20; numGpuBr.Increment = 0.5m; numGpuBr.DecimalPlaces = 1; numGpuBr.Width = 70;
        numGpuBr.ValueChanged += (_, _) => GpuChanged();
        RowIn(g, () => Loc.GpuBitrate, numGpuBr);
        numGpuBr.Anchor = AnchorStyles.Left;

        numGpuQvbr.Minimum = 1; numGpuQvbr.Maximum = 51; numGpuQvbr.Width = 70;
        numGpuQvbr.ValueChanged += (_, _) => GpuChanged();
        RowIn(g, () => Loc.GpuQvbr, numGpuQvbr);
        numGpuQvbr.Anchor = AnchorStyles.Left;

        cbGpuDenoise.DropDownStyle = ComboBoxStyle.DropDownList;
        Fill(cbGpuDenoise, () => Loc.DenoiseOptions);
        cbGpuDenoise.SelectedIndexChanged += (_, _) => GpuChanged();
        RowIn(g, () => Loc.Denoise, cbGpuDenoise);
        WideIn(g, new Label { Text = "", Height = 1, Margin = Padding.Empty });
        g.RowStyles[g.RowStyles.Count - 1] = new RowStyle(SizeType.Percent, 100);

        Wide(tabs);

        // ---- shared ----
        T(chkAudio, () => Loc.Audio); chkAudio.AutoSize = true;
        chkAudio.CheckedChanged += (_, _) => { cbBitrate.Enabled = chkAudio.Checked; Changed(false); };
        Wide(chkAudio);

        cbBitrate.DropDownStyle = ComboBoxStyle.DropDownList;
        cbBitrate.Items.AddRange(Bitrates.Select(b => (object)(b + " kbps")).ToArray());
        cbBitrate.SelectedIndexChanged += (_, _) => Changed(false);
        Row(() => Loc.AudioBitrate, cbBitrate);

        var trim = new TableLayoutPanel { ColumnCount = 4, AutoSize = true, Margin = Padding.Empty };
        trim.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        trim.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        trim.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        trim.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        txtStart.Anchor = txtEnd.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        txtStart.TextChanged += (_, _) => Changed(false);
        txtEnd.TextChanged += (_, _) => Changed(false);
        trim.Controls.Add(L(() => Loc.From), 0, 0); trim.Controls.Add(txtStart, 1, 0);
        trim.Controls.Add(L(() => Loc.To), 2, 0); trim.Controls.Add(txtEnd, 3, 0);
        Row(() => Loc.Trim, trim);
        Wide(Hint(() => Loc.TrimHint));

        T(chkOutDir, () => Loc.OutDir); chkOutDir.AutoSize = true;
        chkOutDir.CheckedChanged += (_, _) => { txtOutDir.Enabled = btnOutBrowse.Enabled = chkOutDir.Checked; };
        Wide(chkOutDir);
        btnOutBrowse.Text = "…"; StyleButton(btnOutBrowse); btnOutBrowse.MinimumSize = new Size(40, 30);
        btnOutBrowse.Click += (_, _) =>
        {
            using var d = new FolderBrowserDialog { SelectedPath = txtOutDir.Text };
            if (d.ShowDialog(this) == DialogResult.OK) txtOutDir.Text = d.SelectedPath;
        };
        var outPanel = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Margin = Padding.Empty };
        outPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        outPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        txtOutDir.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        outPanel.Controls.Add(txtOutDir, 0, 0); outPanel.Controls.Add(btnOutBrowse, 1, 0);
        Wide(outPanel);
        Wide(Hint(() => Loc.OutDirHint, 450));
        return t;
    }

    Control BuildFiles()
    {
        var t = new TableLayoutPanel { ColumnCount = 1, RowCount = 3 };
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        T(dropZone, () => Loc.DropZone);
        dropZone.Dock = DockStyle.Fill;
        dropZone.TextAlign = ContentAlignment.MiddleCenter;
        dropZone.BackColor = DropIdle;
        dropZone.ForeColor = Accent;
        dropZone.Font = new Font("Segoe UI Semibold", 11f);
        dropZone.Margin = new Padding(0, 0, 0, 6);
        dropZone.AllowDrop = true;
        dropZone.Paint += (_, e) =>
        {
            using var pen = new Pen(Accent, 1.5f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
            e.Graphics.DrawRectangle(pen, 1, 1, dropZone.Width - 3, dropZone.Height - 3);
        };
        dropZone.DragEnter += OnDragEnterFiles; dropZone.DragOver += OnDragEnterFiles;
        dropZone.DragLeave += (_, _) => SetDropHighlight(false);
        dropZone.DragDrop += OnDropFiles;

        lvQueue.View = View.Details; lvQueue.FullRowSelect = true; lvQueue.GridLines = false;
        lvQueue.BorderStyle = BorderStyle.FixedSingle; lvQueue.HideSelection = false;
        lvQueue.Columns.Add("", 260); lvQueue.Columns.Add("", 80, HorizontalAlignment.Right); lvQueue.Columns.Add("", 150);
        Tx(() => { lvQueue.Columns[0].Text = Loc.ColFile; lvQueue.Columns[1].Text = Loc.ColSize; lvQueue.Columns[2].Text = Loc.ColStatus; });
        lvQueue.AllowDrop = true;
        lvQueue.DragEnter += OnDragEnterFiles; lvQueue.DragOver += OnDragEnterFiles;
        lvQueue.DragLeave += (_, _) => SetDropHighlight(false);
        lvQueue.DragDrop += OnDropFiles;
        lvQueue.KeyDown += (_, e) => { if (e.KeyCode == Keys.Delete) RemoveSelectedQueue(); };
        lvQueue.SizeChanged += (_, _) => FitLastColumn(lvQueue);

        var btns = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        T(btnAdd, () => Loc.BtnAdd); T(btnRemove, () => Loc.BtnRemove); T(btnClear, () => Loc.BtnClear);
        foreach (var b in new[] { btnAdd, btnRemove, btnClear }) { StyleButton(b); btns.Controls.Add(b); }
        btnAdd.Click += (_, _) =>
        {
            using var d = new OpenFileDialog { Multiselect = true, Title = Loc.OpenTitle, Filter = Loc.OpenFilter };
            if (d.ShowDialog(this) == DialogResult.OK) AddFiles(d.FileNames);
        };
        btnRemove.Click += (_, _) => RemoveSelectedQueue();
        btnClear.Click += (_, _) => { if (!_running) lvQueue.Items.Clear(); };

        t.Controls.Add(dropZone, 0, 0); t.Controls.Add(lvQueue, 0, 1); t.Controls.Add(btns, 0, 2);
        lvQueue.Dock = DockStyle.Fill;
        return t;
    }

    Control BuildResults()
    {
        lvResults.View = View.Details; lvResults.FullRowSelect = true; lvResults.MultiSelect = true;
        lvResults.BorderStyle = BorderStyle.FixedSingle; lvResults.HideSelection = false;
        lvResults.Columns.Add("", 170); lvResults.Columns.Add("", 200); lvResults.Columns.Add("", 90, HorizontalAlignment.Right);
        lvResults.Columns.Add("", 65, HorizontalAlignment.Right); lvResults.Columns.Add("", 110, HorizontalAlignment.Right); lvResults.Columns.Add("", 90);
        Tx(() =>
        {
            string[] h = { Loc.ColFile, Loc.ColSettings, Loc.ColDuration, Loc.ColMb, Loc.ColPct, Loc.ColStatus };
            for (int i = 0; i < h.Length; i++) lvResults.Columns[i].Text = h[i];
        });
        lvResults.SizeChanged += (_, _) => FitLastColumn(lvResults);
        lvResults.DoubleClick += (_, _) => OpenSelected();
        lvResults.MouseDown += (_, e) => _dragStart = e.Location;
        lvResults.ItemDrag += (_, _) =>
        {
            var paths = SelectedResultPaths();
            if (paths.Length == 0) return;
            var data = new DataObject(DataFormats.FileDrop, paths);
            lvResults.DoDragDrop(data, DragDropEffects.Copy);
        };
        miOpen.Click += (_, _) => OpenSelected();
        miShow.Click += (_, _) => ShowInExplorer();
        miCopy.Click += (_, _) => CopySelectedToClipboard();
        miRemove.Click += (_, _) => { foreach (ListViewItem i in lvResults.SelectedItems) lvResults.Items.Remove(i); };
        miDel.Click += (_, _) => DeleteSelectedFromDisk();
        miDel.ForeColor = Color.Firebrick; miDel.ShortcutKeyDisplayString = "Shift+Del";
        resMenu.Items.AddRange(new ToolStripItem[] { miOpen, miShow, miCopy, new ToolStripSeparator(), miRemove, miDel });
        lvResults.ContextMenuStrip = resMenu;
        lvResults.KeyDown += (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.C) CopySelectedToClipboard();
            else if (e.KeyCode == Keys.Enter) OpenSelected();
            else if (e.KeyCode == Keys.Delete && e.Shift) DeleteSelectedFromDisk();
            else if (e.KeyCode == Keys.Delete) foreach (ListViewItem i in lvResults.SelectedItems) lvResults.Items.Remove(i);
        };

        var t = new TableLayoutPanel { ColumnCount = 1, RowCount = 2 };
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        lvResults.Dock = DockStyle.Fill;
        T(lblCopyHint, () => Loc.CopyHint);
        lblCopyHint.AutoSize = true; lblCopyHint.ForeColor = Color.Gray; lblCopyHint.Font = new Font("Segoe UI", 8.5f); lblCopyHint.Margin = new Padding(2, 6, 2, 0);
        t.Controls.Add(lvResults, 0, 0); t.Controls.Add(lblCopyHint, 0, 1);
        return t;
    }

    Control BuildLog()
    {
        txtLog.Multiline = true; txtLog.ReadOnly = true; txtLog.ScrollBars = ScrollBars.Both; txtLog.WordWrap = false;
        txtLog.Font = new Font("Consolas", 9f); txtLog.BackColor = Color.FromArgb(30, 32, 36); txtLog.ForeColor = Color.FromArgb(220, 220, 220);
        txtLog.BorderStyle = BorderStyle.FixedSingle;
        return txtLog;
    }

    Control BuildCmd()
    {
        txtCmd.Multiline = true; txtCmd.ReadOnly = true; txtCmd.WordWrap = true; txtCmd.ScrollBars = ScrollBars.Vertical;
        txtCmd.Font = new Font("Consolas", 9f); txtCmd.BackColor = Color.White; txtCmd.BorderStyle = BorderStyle.FixedSingle;
        txtCmd.Dock = DockStyle.Fill;
        return txtCmd;
    }

    Control BuildBottom()
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, RowCount = 2, Margin = new Padding(4) };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        lblFile.Text = Loc.FileNone; lblFile.AutoSize = true; lblFile.Margin = new Padding(3, 2, 3, 0);
        lblOverall.Text = Loc.OverallNone; lblOverall.AutoSize = true; lblOverall.Margin = new Padding(3, 2, 3, 0);
        pbFile.Dock = DockStyle.Top; pbFile.Height = 18; pbFile.Maximum = 1000; pbFile.Margin = new Padding(3, 2, 3, 6);
        pbAll.Dock = DockStyle.Top; pbAll.Height = 18; pbAll.Maximum = 1000; pbAll.Margin = new Padding(3, 2, 3, 6);
        var left = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1 };
        left.Controls.Add(lblFile); left.Controls.Add(pbFile); left.Controls.Add(lblOverall); left.Controls.Add(pbAll);
        pbFile.Anchor = pbAll.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        left.Dock = DockStyle.Fill;
        T(btnStart, () => Loc.BtnStart); StyleButton(btnStart, true); btnStart.MinimumSize = new Size(170, 48);
        T(btnCancel, () => Loc.BtnCancel); StyleButton(btnCancel); btnCancel.MinimumSize = new Size(130, 48); btnCancel.Enabled = false;
        btnStart.Click += async (_, _) => await RunQueueAsync();
        btnCancel.Click += (_, _) => { _cts?.Cancel(); KillProc(); };
        t.Controls.Add(left, 0, 0);
        t.Controls.Add(btnStart, 1, 0);
        t.Controls.Add(btnCancel, 2, 0);
        btnStart.Anchor = btnCancel.Anchor = AnchorStyles.Right;
        return t;
    }

    static void FitLastColumn(ListView lv)
    {
        if (lv.Columns.Count == 0) return;
        int used = 0;
        for (int i = 0; i < lv.Columns.Count - 1; i++) used += lv.Columns[i].Width;
        int w = lv.ClientSize.Width - used;
        if (w > 60) lv.Columns[^1].Width = w;
    }

    // ---------------- settings <-> controls ----------------
    void LoadToControls()
    {
        _suppress = true;
        numCrf.Value = Math.Clamp(_s.Crf, 18, 40); tbCrf.Value = (int)numCrf.Value;
        chkGrain.Checked = _s.Grain;
        cbDenoise.SelectedIndex = Math.Clamp(_s.Denoise, 0, 2);
        var xi = Array.IndexOf(X265Presets, _s.X265Preset); cbX265.SelectedIndex = xi < 0 ? 5 : xi;
        chkAudio.Checked = _s.Audio;
        var bi = Array.IndexOf(Bitrates, _s.AudioBitrate); cbBitrate.SelectedIndex = bi < 0 ? 2 : bi;
        cbBitrate.Enabled = _s.Audio;
        txtStart.Text = _s.Start; txtEnd.Text = _s.End;
        chkOutDir.Checked = _s.UseOutputDir; txtOutDir.Text = _s.OutputDir;
        txtOutDir.Enabled = btnOutBrowse.Enabled = _s.UseOutputDir;
        int pi = _s.PresetId == Loc.CustomId ? Presets.Length : Array.FindIndex(Presets, p => p.Id == _s.PresetId);
        if (pi < 0) pi = Array.FindIndex(Presets, p => p.Crf == _s.Crf && p.Grain == _s.Grain && p.Denoise == _s.Denoise);
        cbPreset.SelectedIndex = pi < 0 ? cbPreset.Items.Count - 1 : pi;
        UpdateCpuDesc();

        numGpuQp.Value = Math.Clamp(_s.GpuQp, 18, 45);
        numGpuBr.Value = Math.Clamp((decimal)_s.GpuBitrate, 0.5m, 20m);
        numGpuQvbr.Value = Math.Clamp(_s.GpuQvbr, 1, 51);
        cbGpuMode.SelectedIndex = Math.Clamp(_s.GpuMode, 0, 2);
        cbGpuDenoise.SelectedIndex = Math.Clamp(_s.GpuDenoise, 0, 2);
        int gi = _s.GpuPresetId == Loc.CustomId ? GpuPresets.Length : Array.FindIndex(GpuPresets, p => p.Id == _s.GpuPresetId);
        if (gi < 0) gi = Array.FindIndex(GpuPresets, GpuMatches);
        cbGpuPreset.SelectedIndex = gi < 0 ? cbGpuPreset.Items.Count - 1 : gi;
        UpdateGpuEnable(); UpdateGpuDesc();
        tabs.SelectedIndex = _s.Encoder == 1 ? 1 : 0;
        _suppress = false;
    }

    AppSettings ReadSettings() => new()
    {
        Crf = (int)numCrf.Value,
        Grain = chkGrain.Checked,
        Denoise = Math.Max(0, cbDenoise.SelectedIndex),
        X265Preset = cbX265.SelectedItem as string ?? "medium",
        Audio = chkAudio.Checked,
        AudioBitrate = Bitrates[Math.Max(0, cbBitrate.SelectedIndex)],
        Start = txtStart.Text.Trim(),
        End = txtEnd.Text.Trim(),
        UseOutputDir = chkOutDir.Checked,
        OutputDir = txtOutDir.Text.Trim(),
        PresetId = CurCpu()?.Id ?? Loc.CustomId,
        Language = Loc.Lang,
        Encoder = tabs.SelectedIndex == 1 ? 1 : 0,
        GpuMode = Math.Max(0, cbGpuMode.SelectedIndex),
        GpuQp = (int)numGpuQp.Value,
        GpuBitrate = (double)numGpuBr.Value,
        GpuQvbr = (int)numGpuQvbr.Value,
        GpuDenoise = Math.Max(0, cbGpuDenoise.SelectedIndex),
        GpuPresetId = CurGpu()?.Id ?? Loc.CustomId,
    };

    bool GpuMatches(GpuPreset p)
    {
        if (p.Mode != cbGpuMode.SelectedIndex || p.Denoise != cbGpuDenoise.SelectedIndex) return false;
        return p.Mode == 0 ? (int)p.Value == (int)numGpuQp.Value
             : p.Mode == 1 ? (decimal)p.Value == numGpuBr.Value
             : (int)p.Value == (int)numGpuQvbr.Value;
    }

    void UpdateGpuEnable()
    {
        int m = cbGpuMode.SelectedIndex;
        numGpuQp.Enabled = m == 0; numGpuBr.Enabled = m == 1; numGpuQvbr.Enabled = m == 2;
    }

    void UpdateCpuDesc()
    {
        lblDesc.Text = CurCpu()?.Desc ?? Loc.CustomDesc;
    }

    void UpdateGpuDesc()
    {
        lblGpuDesc.Text = CurGpu()?.Desc ?? Loc.CustomDesc;
    }

    void OnGpuPresetChosen()
    {
        var p = CurGpu();
        if (p != null)
        {
            _suppress = true;
            cbGpuMode.SelectedIndex = p.Mode;
            if (p.Mode == 0) numGpuQp.Value = (int)p.Value;
            else if (p.Mode == 1) numGpuBr.Value = (decimal)p.Value;
            else numGpuQvbr.Value = (int)p.Value;
            cbGpuDenoise.SelectedIndex = p.Denoise;
            UpdateGpuEnable();
            _suppress = false;
        }
        UpdateGpuDesc();
        UpdateCommandPreview();
    }

    void GpuChanged()
    {
        if (_suppress) return;
        var cur = CurGpu();
        if (cur != null && !GpuMatches(cur))
        {
            _suppress = true; cbGpuPreset.SelectedIndex = cbGpuPreset.Items.Count - 1; _suppress = false;
            UpdateGpuDesc();
        }
        UpdateCommandPreview();
    }

    void OnPresetChosen()
    {
        var p = CurCpu();
        if (p != null)
        {
            _suppress = true;
            numCrf.Value = p.Crf; tbCrf.Value = p.Crf;
            chkGrain.Checked = p.Grain;
            cbDenoise.SelectedIndex = p.Denoise;
            _suppress = false;
        }
        UpdateCpuDesc();
        UpdateCommandPreview();
    }

    /// <summary>Called on any control change. If affectsPreset, switches to "Власний" when values differ from selected preset.</summary>
    void Changed(bool affectsPreset = true)
    {
        if (_suppress) return;
        if (affectsPreset)
        {
            var cur = CurCpu();
            if (cur != null && (cur.Crf != (int)numCrf.Value || cur.Grain != chkGrain.Checked || cur.Denoise != cbDenoise.SelectedIndex))
            {
                _suppress = true; cbPreset.SelectedIndex = cbPreset.Items.Count - 1; _suppress = false;
                UpdateCpuDesc();
            }
        }
        UpdateCommandPreview();
    }

    void UpdateCommandPreview()
    {
        try
        {
            var s = ReadSettings();
            string inp = lvQueue.Items.Count > 0 ? (string)lvQueue.Items[0].Tag! : "input.mov";
            string outp = lvQueue.Items.Count > 0 ? FfmpegArgs.UniqueOutput(inp, s) : "output.mp4";
            txtCmd.Text = "ffmpeg " + string.Join(" ", FfmpegArgs.Build(s, inp, outp, false).Select(FfmpegArgs.Quote));
        }
        catch (FormatException) { txtCmd.Text = Loc.CmdInvalid; }
    }

    // ---------------- files / drag & drop ----------------
    static bool HasFiles(DragEventArgs e) => e.Data?.GetDataPresent(DataFormats.FileDrop) == true;

    void OnDragEnterFiles(object? sender, DragEventArgs e)
    {
        if (HasFiles(e) && !_running) { e.Effect = DragDropEffects.Copy; SetDropHighlight(true); }
        else e.Effect = DragDropEffects.None;
    }

    void SetDropHighlight(bool on) => dropZone.BackColor = on ? DropActive : DropIdle;

    void OnDropFiles(object? sender, DragEventArgs e)
    {
        SetDropHighlight(false);
        if (!HasFiles(e) || _running) return;
        if (e.Data?.GetData(DataFormats.FileDrop) is string[] f) AddFiles(f);
    }

    void AddFiles(IEnumerable<string> paths)
    {
        var all = new List<string>();
        foreach (var p in paths)
        {
            if (Directory.Exists(p)) all.AddRange(Directory.EnumerateFiles(p).Where(x => VideoExt.Contains(Path.GetExtension(x).ToLowerInvariant())).OrderBy(x => x));
            else if (File.Exists(p)) all.Add(p);
        }
        foreach (var p in all)
        {
            if (lvQueue.Items.Cast<ListViewItem>().Any(i => string.Equals((string)i.Tag!, p, StringComparison.OrdinalIgnoreCase))) continue;
            var fi = new FileInfo(p);
            var it = new ListViewItem(fi.Name) { Tag = p, ToolTipText = p };
            it.SubItems.Add(SizeText(fi.Length)).Tag = fi.Length;
            it.SubItems.Add("");
            SetQ(it, QStatus.Pending);
            lvQueue.Items.Add(it);
        }
        UpdateCommandPreview();
    }

    void RemoveSelectedQueue()
    {
        if (_running) return;
        foreach (ListViewItem i in lvQueue.SelectedItems) lvQueue.Items.Remove(i);
        UpdateCommandPreview();
    }

    // ---------------- results actions ----------------
    string[] SelectedResultPaths() =>
        lvResults.SelectedItems.Cast<ListViewItem>().Select(i => (string)i.Tag!).Where(File.Exists).ToArray();

    void DeleteSelectedFromDisk()
    {
        var items = lvResults.SelectedItems.Cast<ListViewItem>().ToList();
        if (items.Count == 0) return;
        var existing = items.Select(i => (string)i.Tag!).Where(File.Exists).ToList();
        if (existing.Count == 0)
        {
            foreach (var i in items) lvResults.Items.Remove(i);
            return;
        }
        var names = string.Join("\n", existing.Take(10).Select(Path.GetFileName));
        if (existing.Count > 10) names += "\n" + Loc.AndMore(existing.Count - 10);
        var msg = existing.Count == 1 ? Loc.DeleteOne(names) : Loc.DeleteMany(existing.Count, names);
        if (MessageBox.Show(msg, Loc.DeleteTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;
        foreach (var i in items)
        {
            var p = (string)i.Tag!;
            try
            {
                if (File.Exists(p))
                    Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(p,
                        Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                        Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                lvResults.Items.Remove(i);
                Log(Loc.LogRecycled(p));
            }
            catch (Exception ex) { Log(Loc.LogDeleteFail(Path.GetFileName(p), ex.Message)); }
        }
    }

    void OpenSelected()
    {
        foreach (var p in SelectedResultPaths())
            try { Process.Start(new ProcessStartInfo(p) { UseShellExecute = true }); } catch (Exception ex) { Log(Loc.LogOpenFail(ex.Message)); }
    }

    void ShowInExplorer()
    {
        var p = SelectedResultPaths().FirstOrDefault();
        if (p != null) Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{p}\"") { UseShellExecute = true });
    }

    void CopySelectedToClipboard()
    {
        var paths = SelectedResultPaths();
        if (paths.Length == 0) return;
        var sc = new System.Collections.Specialized.StringCollection();
        sc.AddRange(paths);
        Clipboard.SetFileDropList(sc);
    }

    // ---------------- processing ----------------
    void Log(string line)
    {
        if (txtLog.IsDisposed) return;
        txtLog.AppendText(line + Environment.NewLine);
    }

    void KillProc()
    {
        try { if (_proc is { HasExited: false }) _proc.Kill(true); } catch { }
    }

    void SetRunning(bool r)
    {
        _running = r;
        btnStart.Enabled = !r; btnCancel.Enabled = r;
        btnAdd.Enabled = btnRemove.Enabled = btnClear.Enabled = !r;
    }

    /// <summary>ffmpeg/ffprobe next to the exe win; otherwise the first match in PATH; otherwise null.</summary>
    static string? FindTool(string name)
    {
        var local = Path.Combine(AppContext.BaseDirectory, name + ".exe");
        if (File.Exists(local)) return local;
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            try { var p = Path.Combine(dir.Trim().Trim('"'), name + ".exe"); if (File.Exists(p)) return p; } catch { }
        }
        return null;
    }

    static string Tool(string name) => FindTool(name) ?? name;

    static async Task<double> ProbeDurationAsync(string file)
    {
        var psi = new ProcessStartInfo(Tool("ffprobe"),$"-v error -show_entries format=duration -of default=nw=1:nk=1 \"{file}\"")
        { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
        using var p = Process.Start(psi)!;
        var o = await p.StandardOutput.ReadToEndAsync();
        await p.WaitForExitAsync();
        return double.TryParse(o.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0;
    }

    static string Describe(AppSettings s)
    {
        var sb = new StringBuilder();
        int dn;
        if (s.Encoder == 1)
        {
            sb.Append("GPU: ").Append(s.GpuMode == 1 ? $"VBR {FfmpegArgs.Rate(s.GpuBitrate)}" : s.GpuMode == 2 ? $"QVBR {s.GpuQvbr}" : $"QP {s.GpuQp}");
            dn = s.GpuDenoise;
        }
        else
        {
            sb.Append($"CPU: CRF {s.Crf}");
            if (s.Grain) sb.Append(", grain");
            dn = s.Denoise;
        }
        if (dn == 1) sb.Append(Loc.DnWeak);
        if (dn == 2) sb.Append(Loc.DnStrong);
        sb.Append(s.Audio ? $", {s.AudioBitrate}k" : Loc.NoAudio);
        if (!string.IsNullOrWhiteSpace(s.Start) || !string.IsNullOrWhiteSpace(s.End)) sb.Append($", {s.Start}–{s.End}");
        return sb.ToString();
    }

    static string Fmt(double sec) => TimeSpan.FromSeconds(sec).ToString(sec >= 3600 ? @"h\:mm\:ss" : @"m\:ss");

    async Task RunQueueAsync()
    {
        var pending = lvQueue.Items.Cast<ListViewItem>().Where(i => !IsDone(i)).ToList();
        if (pending.Count == 0) { MessageBox.Show(Loc.QueueEmpty, Text, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (FindTool("ffmpeg") == null || FindTool("ffprobe") == null)
        {
            MessageBox.Show(Loc.FfmpegMissing, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var s = ReadSettings();
        double? st, en;
        try
        {
            st = FfmpegArgs.ParseTime(s.Start); en = FfmpegArgs.ParseTime(s.End);
            if (st != null && en != null && en <= st) throw new FormatException();
        }
        catch (FormatException)
        {
            MessageBox.Show(Loc.BadTrim, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (s.UseOutputDir)
        {
            try { Directory.CreateDirectory(s.OutputDir); }
            catch { MessageBox.Show(Loc.BadOutDir, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        }
        s.Save();
        _cts = new CancellationTokenSource();
        SetRunning(true);
        pbAll.Value = 0; pbFile.Value = 0;
        int done = 0;
        foreach (var it in pending) SetQ(it, QStatus.Pending);
        try
        {
            foreach (var it in pending)
            {
                if (_cts.IsCancellationRequested) break;
                int d0 = done, n0 = pending.Count; SetOverall(() => Loc.Overall(d0, n0));
                await ProcessOneAsync(it, s, st, en, done, pending.Count, _cts.Token);
                done++;
            }
        }
        finally
        {
            bool cancelled = _cts.IsCancellationRequested;
            SetRunning(false);
            pbFile.Value = 0;
            pbAll.Value = cancelled ? pbAll.Value : pbAll.Maximum;
            int dd = done, nn = pending.Count;
            SetOverall(cancelled ? () => Loc.OverallCancelled(dd, nn) : () => Loc.OverallDone(dd, nn));
            SetFile(() => Loc.FileNone);
            _cts.Dispose(); _cts = null;
        }
    }

    async Task ProcessOneAsync(ListViewItem it, AppSettings s, double? st, double? en, int index, int total, CancellationToken ct)
    {
        var input = (string)it.Tag!;
        var fname = Path.GetFileName(input);
        SetFile(() => Loc.FileName(fname));
        SetQ(it, QStatus.Processing, -1);
        double dur;
        try { dur = await ProbeDurationAsync(input); }
        catch (Exception ex) { SetQ(it, QStatus.Error); Log("ffprobe: " + ex.Message); return; }
        double eff = (en ?? dur) - (st ?? 0);
        if (eff <= 0) eff = dur;

        var output = FfmpegArgs.UniqueOutput(input, s);
        var args = FfmpegArgs.Build(s, input, output, true);
        Log($"=== {Path.GetFileName(input)} -> {output}");
        Log("ffmpeg " + string.Join(" ", args.Select(FfmpegArgs.Quote)));

        var psi = new ProcessStartInfo(Tool("ffmpeg"))
        {
            RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);

        var errTail = new Queue<string>();
        int exit;
        try
        {
            _proc = new Process { StartInfo = psi };
            _proc.Start();
            var proc = _proc;
            var errTask = Task.Run(async () =>
            {
                string? line;
                while ((line = await proc.StandardError.ReadLineAsync()) != null)
                {
                    lock (errTail) { errTail.Enqueue(line); if (errTail.Count > 15) errTail.Dequeue(); }
                }
            });
            string? l;
            while ((l = await proc.StandardOutput.ReadLineAsync()) != null)
            {
                if (l.StartsWith("out_time_us=") && long.TryParse(l.AsSpan(12), out var us) && us >= 0)
                {
                    double frac = Math.Clamp(us / 1e6 / eff, 0, 1);
                    pbFile.Value = (int)(frac * 1000);
                    pbAll.Value = (int)((index + frac) / total * 1000);
                    SetQ(it, QStatus.Processing, (int)Math.Round(frac * 100));
                    double opct = (index + frac) / total * 100;
                    SetOverall(() => Loc.OverallPct(index, total, opct));
                }
            }
            await proc.WaitForExitAsync();
            await errTask;
            exit = proc.ExitCode;
        }
        catch (Exception ex)
        {
            Log(Loc.LogStartFail(ex.Message));
            SetQ(it, QStatus.Error); return;
        }
        finally { _proc?.Dispose(); _proc = null; }

        if (ct.IsCancellationRequested)
        {
            TryDelete(output);
            SetQ(it, QStatus.Cancelled);
            Log(Loc.LogCancelled);
            return;
        }
        if (exit != 0 || !File.Exists(output))
        {
            TryDelete(output);
            SetQ(it, QStatus.Error);
            string[] tail; lock (errTail) tail = errTail.ToArray();
            Log(Loc.LogExit(exit)); foreach (var t in tail) Log("  " + t);
            if (s.Encoder == 1) Log(Loc.GpuUnavailable);
            return;
        }
        long inSize = new FileInfo(input).Length, outSize = new FileInfo(output).Length;
        double mb = outSize / 1048576.0, pct = inSize > 0 ? outSize * 100.0 / inSize : 0;
        SetQ(it, QStatus.Done);
        pbFile.Value = 1000;
        Log(Loc.LogDone(mb, pct, inSize / 1048576.0));
        var r = new ListViewItem(Path.GetFileName(output)) { Tag = output, ToolTipText = output };
        r.SubItems.Add(Describe(s)).Tag = s;
        r.SubItems.Add(Fmt(eff));
        r.SubItems.Add(mb.ToString("0.0", CultureInfo.CurrentCulture));
        r.SubItems.Add(pct.ToString("0.#", CultureInfo.CurrentCulture) + "%");
        r.SubItems.Add(Loc.Status(QStatus.Done));
        lvResults.Items.Add(r);
    }

    static void TryDelete(string p) { try { if (File.Exists(p)) File.Delete(p); } catch { } }
}
