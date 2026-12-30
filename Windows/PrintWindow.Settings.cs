using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed partial class PrintWindow
{
    public PrintWindow()
    {
        Text = "Shoot";
        Icon = AppIcon;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = SettingsClientSize;
        MinimumSize = SizeFromClientSize(new Size(510, 150));
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10);
        BackColor = ShootTheme.WindowBackground;
        ForeColor = ShootTheme.TextColor;

        settingsLayout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), RowCount = 2, ColumnCount = 1 };
        settingsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        settingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        var navigation = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false,
            Margin = Padding.Empty, Padding = Padding.Empty };
        settingsLayout.Controls.Add(navigation, 0, 0);
        settingsPages = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = ShootTheme.PanelBackground };
        settingsLayout.Controls.Add(settingsPages, 0, 1);
        var general = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14) };
        var shortcuts = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14) };
        var formats = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14) };
        AddSettingsSection(navigation, general, "Geral", true);
        AddSettingsSection(navigation, shortcuts, "Teclas de atalho", false);
        AddSettingsSection(navigation, formats, "Formatos", false);

        rememberArea = new ShootCheckBox
        {
            Text = "Reutilizar a última área selecionada", AutoSize = true, FlatStyle = FlatStyle.Flat
        };
        mainCapture = new ShootCheckBox
        {
            Text = "Usar o Shoot como principal no Print Screen", AutoSize = true, Checked = true, FlatStyle = FlatStyle.Flat
        };
        startWithWindows = new ShootCheckBox
        {
            Text = "Iniciar com o Windows", AutoSize = true, FlatStyle = FlatStyle.Flat
        };
        var generalOptions = new FlowLayoutPanel { Dock = DockStyle.Top, FlowDirection = FlowDirection.TopDown,
            AutoSize = true, WrapContents = false };
        generalOptions.Controls.Add(rememberArea);
        generalOptions.Controls.Add(startWithWindows);
        generalOptions.Controls.Add(mainCapture);
        var languageRow = new TableLayoutPanel { Width = 400, Height = 40, ColumnCount = 2, RowCount = 1,
            Margin = new Padding(3, 17, 0, 0) };
        languageRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
        languageRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        languageRow.Controls.Add(new Label { Text = "Idioma", AutoSize = true, Anchor = AnchorStyles.Left,
            Margin = Padding.Empty }, 0, 0);
        languageSelector = new ChoiceSelector("Português do Brasil", "English", "Español")
        {
            Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 3)
        };
        languageRow.Controls.Add(languageSelector, 1, 0);
        generalOptions.Controls.Add(languageRow);
        general.Controls.Add(generalOptions);

        var formatRows = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
        formatRows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 53));
        formatRows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 47));
        exportFormat = FormatChoice("PNG", "JPEG");
        exportQuality = new QualitySlider { Minimum = 1, Maximum = 100, Value = 100, Dock = DockStyle.Fill,
            AutoSize = false, Height = 28, TickStyle = TickStyle.None, SmallChange = 1, LargeChange = 10,
            BackColor = ShootTheme.PanelBackground, AccessibleName = "Qualidade do print", Margin = new Padding(3, 3, 3, 0) };
        var qualityValue = new Label { AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight,
            ForeColor = ShootTheme.Accent, Margin = new Padding(3, 0, 0, 0), MinimumSize = new Size(54, 28) };
        var qualityRow = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1,
            Margin = new Padding(0, 4, 0, 0) };
        qualityRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        qualityRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60));
        qualityRow.Controls.Add(exportQuality, 0, 0);
        qualityRow.Controls.Add(qualityValue, 1, 0);
        videoFrameRate = FormatChoice("Automático", "30 fps", "60 fps");
        videoQuality = FormatChoice("Padrão", "Alta", "Máxima");
        recordingAudioSource = FormatChoice(RecordingAudioDialog.ModeLabels());
        recordingAudioQuality = FormatChoice("128 kbps", "160 kbps", "192 kbps");
        AddFormatHeading(formatRows, "Imagem");
        AddFormatRow(formatRows, "Formato padrão ao salvar", exportFormat);
        AddFormatRow(formatRows, "Qualidade do print", qualityRow);
        AddFormatHeading(formatRows, "Vídeo");
        AddFormatRow(formatRows, "Formato de vídeo", new Label { Text = "MP4 · Full HD (1920 × 1080)",
            AutoSize = true, Anchor = AnchorStyles.Left, Margin = Padding.Empty }, 26);
        AddFormatRow(formatRows, "Taxa de quadros", videoFrameRate);
        AddFormatRow(formatRows, "Qualidade do vídeo", videoQuality);
        AddFormatHeading(formatRows, "Áudio");
        AddFormatRow(formatRows, "Fonte de áudio padrão", recordingAudioSource);
        AddFormatRow(formatRows, "Qualidade do áudio", recordingAudioQuality);
        formats.Controls.Add(formatRows);

        LoadPreferences();
        languageSelector.SelectedIndex = AppLanguage.Selected;
        LoadStartupOption();
        startWithWindows.CheckedChanged += delegate { UpdateStartupOption(); };
        qualityValue.Text = exportQuality.Value + "%";
        exportFormat.SelectedIndex = PrintExport.PreferJpeg ? 1 : 0;
        rememberArea.CheckedChanged += delegate { SavePreferences(); };
        mainCapture.CheckedChanged += delegate
        {
            ConfigurePrintScreen();
            SavePreferences();
        };
        exportFormat.SelectedIndexChanged += delegate
        {
            PrintExport.PreferJpeg = exportFormat.SelectedIndex == 1;
            SavePreferences();
        };
        exportQuality.ValueChanged += delegate
        {
            PrintExport.JpegQuality = exportQuality.Value;
            qualityValue.Text = exportQuality.Value + "%";
            SavePreferences();
        };

        foreach (ChoiceSelector choice in new[] { videoFrameRate, videoQuality, recordingAudioSource, recordingAudioQuality })
            choice.SelectedIndexChanged += delegate { SavePreferences(); };

        string[,] shortcutsList =
        {
            { "Captura", "", "" },
            { "Abrir seleção", "Print Screen", "tecla" },
            { "Copiar print", "Ctrl+C", "tecla" },
            { "Baixar print", "Ctrl+S", "tecla" },
            { "Fixar print", "Ctrl+F", "tecla" },
            { "Edição", "", "" },
            { "Desfazer", "Ctrl+Z", "tecla" },
            { "Refazer", "Ctrl+Y", "tecla" },
            { "Grifar em linha reta", "Shift + arrastar", "tecla" },
            { "Mover recorte sem marcações", "Alt + arrastar", "tecla" },
            { "Apagar marcação ou texto", "Arraste com a borracha", "" },
            { "Reabrir a espessura", "Clique na ferramenta ativa", "" },
            { "Editar anotação", "Duplo clique no texto", "" },
            { "Confirmar texto", "Enter", "tecla" },
            { "Cancelar edição ou seleção", "Esc", "tecla" },
            { "Print fixado e bandeja", "", "" },
            { "Ajustar zoom do print fixado", "Scroll do mouse", "" },
            { "Desafixar print", "Duplo clique ou Esc", "" },
            { "Capturar pela bandeja", "Clique esquerdo no ícone", "" },
            { "Abrir menu do Shoot", "Clique direito no ícone", "" }
        };
        var keys = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2,
            RowCount = shortcutsList.GetLength(0), AutoSize = true };
        keys.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 59));
        keys.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 41));
        for (int i = 0; i < shortcutsList.GetLength(0); i++)
        {
            string action = shortcutsList[i, 0];
            string gesture = shortcutsList[i, 1];
            if (gesture.Length == 0)
            {
                var section = new Label { Text = action, AutoSize = true, ForeColor = ShootTheme.Accent,
                    Margin = new Padding(0, i == 0 ? 0 : 10, 0, 4) };
                keys.Controls.Add(section, 0, i);
                keys.SetColumnSpan(section, 2);
                continue;
            }
            bool keyboard = shortcutsList[i, 2] == "tecla";
            var rowMargin = new Padding(0, 1, 0, i == shortcutsList.GetLength(0) - 1 ? 0 : 1);
            keys.Controls.Add(new Label { Text = action, AutoSize = true, Anchor = AnchorStyles.Left,
                Margin = rowMargin }, 0, i);
            keys.Controls.Add(new Label { Text = gesture, AutoSize = true, Anchor = AnchorStyles.Right,
                Margin = rowMargin, Padding = keyboard ? new Padding(6, 1, 6, 1) : new Padding(0, 1, 0, 1),
                BackColor = keyboard ? ShootTheme.ControlBackground : ShootTheme.PanelBackground, ForeColor = keyboard ? ShootTheme.TextColor : ShootTheme.MutedText }, 1, i);
        }
        keys.Paint += delegate(object sender, PaintEventArgs e)
        {
            using (var dots = new Pen(Color.FromArgb(93, 107, 124)) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot })
            {
                for (int row = 0; row < keys.RowCount; row++)
                {
                    Control action = keys.GetControlFromPosition(0, row);
                    Control shortcut = keys.GetControlFromPosition(1, row);
                    if (action == null || shortcut == null || action == shortcut) continue;
                    int start = action.Right + 7;
                    int end = shortcut.Left - 7;
                    if (end <= start) continue;
                    int y = action.Top + action.Height / 2;
                    e.Graphics.DrawLine(dots, start, y, end, y);
                }
            }
        };
        keys.Layout += delegate { keys.Invalidate(); };
        shortcuts.Controls.Add(keys);

        var windowLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
        windowLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        windowLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        titleBar = BuildTitleBar();
        windowLayout.Controls.Add(titleBar, 0, 0);
        settingsLayout.Margin = Padding.Empty;
        windowLayout.Controls.Add(settingsLayout, 0, 1);
        Controls.Add(windowLayout);

        trayMenu = new ContextMenuStrip();
        trayMenu.Items.Add("Configurações", null, delegate { OpenSettings(); });
        trayMenu.Items.Add("Tela inteira", null, delegate { BeginCapture(false); });
        trayMenu.Items.Add("Sair do Shoot", null, delegate
        {
            if (recordingStop != null)
            {
                recordingStop.Cancel();
                return;
            }
            exitRequested = true;
            Close();
        });
        trayIcon = new NotifyIcon
        {
            Icon = AppIcon, Text = "Shoot", ContextMenuStrip = trayMenu, Visible = true
        };
        trayIcon.MouseClick += delegate(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (recordingStop != null) recordingStop.Cancel();
            else BeginCapture(true);
        };
        RegisterSettingTranslations(settingsLayout);
        TranslateSettings();
        languageSelector.SelectedIndexChanged += delegate
        {
            AppLanguage.Selected = languageSelector.SelectedIndex;
            TranslateSettings();
            FitSettingsHeight();
            SavePreferences();
        };
        LocationChanged += delegate { UpdateWindowShadow(); };
        SizeChanged += delegate
        {
            UpdateWindowCorners();
            UpdateWindowShadow();
        };
        VisibleChanged += delegate { UpdateWindowShadow(); };
        Activated += delegate { UpdateWindowShadow(); };
        windowShadow = new SettingsShadow();
        UpdateWindowCorners();
    }

    private static ChoiceSelector FormatChoice(params string[] options)
    {
        return new ChoiceSelector(options) { Dock = DockStyle.Fill, Margin = new Padding(0, 3, 0, 3) };
    }

    private static void AddFormatHeading(TableLayoutPanel table, string text)
    {
        int row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, row == 0 ? 23 : 32));
        var heading = new Label { Text = text, ForeColor = ShootTheme.Accent, AutoSize = true,
            Anchor = AnchorStyles.Left | AnchorStyles.Bottom, Margin = new Padding(3, 0, 0, 4) };
        table.Controls.Add(heading, 0, row);
        table.SetColumnSpan(heading, 2);
    }

    private static void AddFormatRow(TableLayoutPanel table, string text, Control control, int height = 40)
    {
        int row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        table.Controls.Add(new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        control.AccessibleName = text;
        table.Controls.Add(control, 1, row);
    }

    private void RegisterSettingTranslations(Control parent)
    {
        if (AppLanguage.HasTranslation(parent.Text)) settingsTranslations.Add(parent, parent.Text);
        foreach (Control child in parent.Controls) RegisterSettingTranslations(child);
    }

    private void TranslateSettings()
    {
        settingsLayout.SuspendLayout();
        try
        {
            foreach (var entry in settingsTranslations) entry.Key.Text = AppLanguage.Get(entry.Value);
            foreach (Control control in titleBar.Controls)
                if (control.Tag is string) control.AccessibleName = AppLanguage.Get((string)control.Tag);
            languageSelector.AccessibleName = AppLanguage.Get("Idioma");
            videoFrameRate.SetOptionLabels(AppLanguage.Get("Automático"), "30 fps", "60 fps");
            videoQuality.SetOptionLabels(AppLanguage.Get("Padrão"), AppLanguage.Get("Alta"), AppLanguage.Get("Máxima"));
            recordingAudioSource.SetOptionLabels(RecordingAudioDialog.ModeLabels());
            videoFrameRate.AccessibleName = AppLanguage.Get("Taxa de quadros");
            videoQuality.AccessibleName = AppLanguage.Get("Qualidade do vídeo");
            recordingAudioSource.AccessibleName = AppLanguage.Get("Fonte de áudio padrão");
            recordingAudioQuality.AccessibleName = AppLanguage.Get("Qualidade do áudio");
            exportFormat.AccessibleName = AppLanguage.Get("Formato padrão ao salvar");
            exportQuality.AccessibleName = AppLanguage.Get("Qualidade do print");
            trayMenu.Items[0].Text = AppLanguage.Get("Configurações");
            trayMenu.Items[1].Text = AppLanguage.Get("Tela inteira");
            trayMenu.Items[2].Text = AppLanguage.Get("Sair do Shoot");
        }
        finally { settingsLayout.ResumeLayout(true); }
    }

    private void AddSettingsSection(FlowLayoutPanel navigation, Panel page, string title, bool selected)
    {
        settingsPages.Controls.Add(page);
        page.Visible = selected;
        if (selected) activeSettingsPage = page;
        var button = new SectionTab
        {
            Text = title, IsSelected = selected, AutoSize = true, FlatStyle = FlatStyle.Flat,
            Padding = new Padding(7, 1, 7, 1), Margin = new Padding(0, 0, 2, 0)
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += delegate
        {
            foreach (Control section in settingsPages.Controls) section.Visible = section == page;
            activeSettingsPage = page;
            foreach (SectionTab item in navigation.Controls)
            {
                item.IsSelected = item == button;
                item.Invalidate();
            }
            FitSettingsHeight();
        };
        navigation.Controls.Add(button);
    }

    private void FitSettingsHeight()
    {
        if (!settingsLayout.Visible || activeSettingsPage == null || activeSettingsPage.Controls.Count == 0 ||
            WindowState != FormWindowState.Normal) return;
        int width = ClientSize.Width;
        int contentWidth = Math.Max(1, width - settingsLayout.Padding.Horizontal - activeSettingsPage.Padding.Horizontal);
        Size preferred = activeSettingsPage.Controls[0].GetPreferredSize(new Size(contentWidth, 0));
        int panelHeight = preferred.Height + activeSettingsPage.Padding.Vertical;
        settingsLayout.RowStyles[1].Height = panelHeight;
        Control navigation = settingsLayout.GetControlFromPosition(0, 0);
        int navigationHeight = navigation.GetPreferredSize(new Size(contentWidth, 0)).Height + navigation.Margin.Vertical;
        ClientSize = new Size(width, titleBar.Height + settingsLayout.Padding.Vertical + navigationHeight + panelHeight);
    }

    private void LoadPreferences()
    {
        ShootPreferences preferences = ShootPreferences.Load(SettingsPath);
        rememberArea.Checked = preferences.RememberArea;
        mainCapture.Checked = preferences.UsePrintScreen;
        lastSelection = preferences.LastSelection;
        PrintExport.PreferJpeg = preferences.PreferJpeg;
        exportQuality.Value = PrintExport.JpegQuality = preferences.JpegQuality;
        videoFrameRate.SelectedIndex = preferences.VideoFrameRate;
        videoQuality.SelectedIndex = preferences.VideoQuality;
        recordingAudioSource.SelectedIndex = preferences.RecordingAudioSource;
        recordingAudioQuality.SelectedIndex = preferences.RecordingAudioQuality;
        AppLanguage.Selected = preferences.Language;
    }

    private void SavePreferences()
    {
        var preferences = new ShootPreferences
        {
            RememberArea = rememberArea.Checked,
            LastSelection = lastSelection,
            UsePrintScreen = mainCapture.Checked,
            PreferJpeg = PrintExport.PreferJpeg,
            JpegQuality = PrintExport.JpegQuality,
            VideoFrameRate = videoFrameRate.SelectedIndex,
            VideoQuality = videoQuality.SelectedIndex,
            RecordingAudioSource = recordingAudioSource.SelectedIndex,
            RecordingAudioQuality = recordingAudioQuality.SelectedIndex,
            Language = AppLanguage.Selected
        };
        preferences.Save(SettingsPath);
    }

}
