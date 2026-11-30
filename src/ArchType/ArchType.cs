using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("ArchType")]
[assembly: AssemblyProduct("ArchType")]
[assembly: AssemblyDescription("ArchType · Multilingual typing practice")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

sealed class ArchType : Form {
    const int MaxVisibleWords=40;
    static readonly string[][] Lists = {
        "sabah akşam bugün yarın ışık çiçek gölge deniz dalga gözlük çanta köprü yağmur küçük büyük düşünce şehir kış sıcak güzel şarkı gülüş çağrı üzüm öykü açık kapı yol adım dünya çocuk sayfa kitap bulut pencere güneş yavaş hızlı temiz okul orman öğrenmek çalışmak oyun tuş parmak umut araç kıyı".Split(' '),
        "morning evening today tomorrow light flower shadow ocean wave glasses bridge rain small great thought city winter warm song smile grape story open door road step world child page book cloud window sunshine slowly quickly clean school forest learn work game key finger hope field river green sound garden friend".Split(' ')
    };
    static readonly LanguageSpec[] Languages=LanguageData.Create(string.Join(" ",Lists[1]),string.Join(" ",Lists[0]));
    readonly Dictionary<string,Font> scriptFonts=new Dictionary<string,Font>();
    enum PracticeMode { Time, Words, Beginner }
    readonly ModernSelect theme = new ModernSelect(), lang = new ModernSelect();
    readonly ModernSelect wordTarget = new ModernSelect();
    readonly ModernSelect timeTarget = new ModernSelect();
    readonly ModernSelect levelTarget=new ModernSelect();
    int lessonLevel; bool localizing;
    UiText Ui {get{return UiText.All[Math.Max(0,lang.SelectedIndex)];}}
    readonly PillButton numbersButton=new PillButton(),functionButton=new PillButton();
    bool numbersEnabled,functionEnabled;
    int drawSerial;
    readonly PillButton[] modeButtons = { new PillButton(), new PillButton(), new PillButton() };
    readonly RoundButton reset = new RoundButton();
    readonly Label settingsHint = new Label();
    readonly Label footer = new Label();
    PracticeMode mode;
    int timePresetIndex=1,wordPresetIndex=1;
    int presetIndex { get { return IsTimedMode?timePresetIndex:wordPresetIndex; } set { if(IsTimedMode)timePresetIndex=value;else wordPresetIndex=value; } }
    double finalDuration;
    float fitScale=1;
    bool layingOut;
    readonly PracticeLabel target = new PracticeLabel();
    readonly Label preview = new Label(), score = new Label(), clock = new Label();
    readonly Label mistakesHeading = new Label();
    readonly TextBox mistakesList = new TextBox { ReadOnly=true, Multiline=true, BorderStyle=BorderStyle.None, ScrollBars=ScrollBars.Vertical };
    readonly RoundButton retryButton = new RoundButton();
    readonly RunChart runChart = new RunChart();
    readonly RunTimeline timeline = new RunTimeline();
    readonly RunHistory history;
    readonly Label speed = new Label(), accuracy = new Label(), elapsedLabel = new Label();
    readonly RoundedPanel toolbar = new RoundedPanel();
    readonly KeyboardView keyboard = new KeyboardView();
    readonly RoundButton close = new RoundButton(), minimize = new RoundButton(), fullscreenButton=new RoundButton();
    readonly RoundButton focusButton = new RoundButton(), settingsButton = new RoundButton(), historyButton = new RoundButton();
    readonly string settingsPath;
    PracticeSettings preferences;
    bool fullscreen;Rectangle savedBounds;Size savedMinimum;FormWindowState savedState;float savedFitScale;
    bool focusMode;
    int viewportStart;
    readonly ImeTextBox box = new ImeTextBox();
    readonly Timer timer = new Timer();
    readonly Stopwatch watch = new Stopwatch();
    readonly Queue<string> words = new Queue<string>();
    readonly Queue<string> completed = new Queue<string>();
    readonly List<string> missedWords = new List<string>();
    readonly HashSet<string> missedWordKeys = new HashSet<string>(StringComparer.Ordinal);
    static readonly char[] PracticePunctuation = { '،', '.', ',', '!', '?', '؟', '、', '。', '！', '？', '।' };
    string[] reviewWords;
    readonly List<string> availableWords = new List<string>();
    readonly Queue<string> recentWords = new Queue<string>();
    readonly Queue<int> recentNumbers = new Queue<int>();
    int visibleWordLimit;
    readonly Random rng = new Random();
    readonly List<Font> fonts = new List<Font>();
    readonly Func<double> elapsed;
    readonly PictureBox badge=new PictureBox();
    readonly Label title=new Label();
    readonly NotifyIcon tray=new NotifyIcon();
    Image logo;
    Icon ownedIcon,ownedTrayIcon;
    bool trayReleased;
    Color accent, error;
    int hits, attempts, units;
    bool editing, finished;

    // A supplied monotonic clock lets the same UI logic be checked without waiting a minute.
    internal ArchType(Func<double> clockSource=null,string preferenceFile=null,string historyFile=null) {
        elapsed = clockSource ?? (() => watch.Elapsed.TotalSeconds);
        settingsPath=preferenceFile;
        preferences=PracticeSettings.Load(settingsPath);
        history=new RunHistory(historyFile);
        Text = "ArchType  |  Yazma pratiği";
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.None;
        ClientSize = new Size(1160, 840);
        MinimumSize = new Size(940, 800);
        DoubleBuffered = true;
        StartPosition = FormStartPosition.CenterScreen;
        Font = MakeFont(12);
        using (Stream stream = typeof(ArchType).Assembly.GetManifestResourceStream("archfire.png"))
        using (Image original = Image.FromStream(stream)) logo = new Bitmap(original);
        ownedIcon = LoadBrandIcon(SystemInformation.IconSize);
        ownedTrayIcon = LoadBrandIcon(SystemInformation.SmallIconSize);
        Icon = ownedIcon;
        tray.Icon=ownedTrayIcon;tray.Text="ArchType";tray.MouseClick+=TrayClicked;
        badge.Image=logo;badge.SizeMode=PictureBoxSizeMode.Zoom;
        Add(badge,32,8,64,64);
        title.Text="ArchType";title.Font=MakeFont(18);title.AutoSize=false;
        Add(title,110,20,220,42);
        badge.MouseDown += DragWindow; title.MouseDown += DragWindow; MouseDown += DragWindow;
        Add(toolbar, 32, 82, 1096, 64);
        toolbar.MouseDown += DragWindow;
        close.Text = "×"; close.AccessibleName = "Kapat"; close.Font = MakeFont(18);
        minimize.Text = "−"; minimize.AccessibleName = "Küçült"; minimize.Font = MakeFont(18);
        Add(minimize, 1038, 20, 40, 36); Add(close, 1086, 20, 40, 36);
        close.Anchor = minimize.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        fullscreenButton.Text="□";fullscreenButton.Font=MakeFont(17);Add(fullscreenButton,990,20,40,36);fullscreenButton.Click+=(s,e)=>ToggleFullscreen();
        Add(focusButton, 500, 20, 120, 36);
        focusButton.Click += (s,e) => SetFocusMode(true);
        settingsButton.Text="⚙";
        settingsButton.Font=ScriptFont("Segoe UI Symbol",16);
        Add(settingsButton,942,20,40,36);
        settingsButton.Click += (s,e) => OpenSettings();
        historyButton.Text="◴";historyButton.Font=ScriptFont("Segoe UI Symbol",17);
        Add(historyButton,894,20,40,36);
        historyButton.Click += (s,e) => OpenHistory();
        close.Click += (s,e) => Close(); minimize.Click += (s,e) => WindowState = FormWindowState.Minimized;
        lang.Items.AddRange(UiText.Names.Cast<object>().ToArray());
        lang.AccessibleName = "Dil";
        lang.SelectedIndex = preferences.Language;
        toolbar.Controls.Add(lang);
        wordTarget.Items.AddRange(new object[]{"10","25","50","100"}); wordTarget.SelectedIndex=1;wordTarget.AccessibleName="Kelime hedefi (kelime)";
        toolbar.Controls.Add(wordTarget);wordTarget.Visible=false;
        wordTarget.SelectedIndexChanged+=(s,e)=>SelectPreset(wordTarget.SelectedIndex);
        timeTarget.Items.AddRange(new object[]{"15 sn","30 sn","60 sn","120 sn"});timeTarget.SelectedIndex=1;timeTarget.AccessibleName="Süre (saniye)";
        toolbar.Controls.Add(levelTarget);for(int i=0;i<7;i++)levelTarget.Items.Add("");levelTarget.SelectedIndex=0;levelTarget.Visible=false;levelTarget.SelectedIndexChanged+=(s,e)=>{if(localizing)return;lessonLevel=levelTarget.SelectedIndex;SettingsChanged();};
        toolbar.Controls.Add(timeTarget);timeTarget.SelectedIndexChanged+=(s,e)=>SelectPreset(timeTarget.SelectedIndex);
        numbersButton.Text="Numbers";numbersButton.AccessibleName="Numbers: sayı pratiği";
        functionButton.Text="Function";functionButton.AccessibleName="Function: Noktalama ve özel karakterler";
        numbersButton.AccessibleRole=functionButton.AccessibleRole=AccessibleRole.CheckButton;
        toolbar.Controls.Add(numbersButton);toolbar.Controls.Add(functionButton);
        numbersButton.Click+=(s,e)=> { if(Reviewing || mode==PracticeMode.Beginner)return;numbersEnabled=!numbersEnabled;SettingsChanged(); };
        functionButton.Click+=(s,e)=> { if(Reviewing || mode==PracticeMode.Beginner)return;functionEnabled=!functionEnabled;SettingsChanged(); };
        for(int i=0;i<3;i++) {
            int index=i; modeButtons[i].Text=((PracticeMode)i).ToString(); modeButtons[i].AccessibleName=modeButtons[i].Text+" modu";
            toolbar.Controls.Add(modeButtons[i]); modeButtons[i].Click+=(s,e)=>SelectMode(index);
        }
        reset.Text="Yeniden başla";
        reset.UseVisualStyleBackColor = false;
        Add(reset,634,20,165,36); reset.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        theme.Items.AddRange(new object[] { "Gri", "Siyah", "Mavi", "Beyaz", "Sarı" });
        theme.AccessibleName = "Tema"; theme.SelectedIndex = preferences.Theme;
        Add(theme,814,23,170,32); theme.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        settingsHint.Font=MakeFont(9); settingsHint.TextAlign=ContentAlignment.MiddleCenter; Add(settingsHint,32,148,1096,24);
        foreach(Control c in toolbar.Controls) c.Font=MonoFont(10);
        speed.Text = "NET WPM\n0"; accuracy.Text = "DOĞRULUK\n%0"; elapsedLabel.Text = "GEÇEN\n0,0 sn";
        Label[] stats = { speed, accuracy, elapsedLabel, clock };
        for(int i=0;i<stats.Length;i++) { stats[i].Font=MonoFont(13); stats[i].TextAlign=ContentAlignment.MiddleCenter; Add(stats[i], 260+i*160,180,160,62); }
        target.Font = MonoFont(27); target.TextAlign = ContentAlignment.MiddleLeft;
        Add(target, 72, 254, 1016, 100);
        preview.Visible = false;
        box.AutoSize=false;box.Region=new Region(Rectangle.Empty);box.Font = MonoFont(21); box.AccessibleName = "Kelime girişi"; box.BorderStyle = BorderStyle.None;
        Add(box, 80, 375, 1000, 42);
        score.Font = MakeFont(10); score.TextAlign = ContentAlignment.MiddleCenter;
        Add(score, 64, 423, 1032, 44);
        Add(runChart,48,198,1064,254);
        mistakesHeading.TextAlign=ContentAlignment.MiddleCenter;
        Add(mistakesHeading,72,240,1016,30);
        Add(mistakesList,72,280,1016,140);
        Add(retryButton,440,444,280,34);
        retryButton.Click+=(s,e)=>StartReview();
        Add(keyboard, 64, 480, 1032, 278); keyboard.Font = MonoFont(12); keyboard.AccessibleName = "Türkçe Q tuş rehberi";
        Label formula = footer;
        formula.Text = "İlk harfle başla  ·  Kelimeyi boşlukla tamamla  ·  Vurgulu tuş sıradaki harfi gösterir"; formula.Font=MakeFont(10); formula.TextAlign=ContentAlignment.MiddleCenter;
        Add(formula, 64, 778, 1032, 30);
        target.Anchor = box.Anchor = score.Anchor = keyboard.Anchor = formula.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        formula.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        timer.Interval = 50;
        timer.Tick += (s, e) => TickTest();
        reset.Click += (s, e) => ResetTest();
        lang.SelectedIndexChanged += (s, e) => { reviewWords=null; preferences.Language=lang.SelectedIndex; ConfigureLanguage(); ResetTest(); preferences.Save(settingsPath); };
        theme.SelectedIndexChanged += (s, e) => { preferences.Theme=theme.SelectedIndex; Palette(); preferences.Save(settingsPath); if (box.Enabled) box.Focus(); };
        box.TextChanged += (s, e) => Typed();
        box.CompositionCommitted+=(s,e)=>CommitComposition();
        box.CompositionAnchor=()=>target.InputCaret;
        box.CompositionUpdated+=(s,e)=>{target.CompositionText=box.CompositionText;target.Invalidate();};
        target.MouseDown+=(s,e)=>{if(box.Enabled)box.Focus();};
        Shown += (s, e) => { FitToWorkArea(Screen.FromControl(this).WorkingArea); tray.Visible=true;box.Focus(); };
        Resize += (s,e) => { LayoutSurface(); RoundWindow(); };
        foreach(Control c in Controls)c.Anchor=AnchorStyles.Top|AnchorStyles.Left;
        ConfigureLanguage(); Palette(); UpdateMenu(); ResetTest(); UpdateDisplayVisibility(); LayoutSurface(); RoundWindow();
    }
    Font MakeFont(int size) { Font f = new Font("Segoe UI", size); fonts.Add(f); return f; }
    static Icon LoadBrandIcon(Size size) {
        using(Stream stream=typeof(ArchType).Assembly.GetManifestResourceStream("archtype.ico"))
        using(Icon icon=new Icon(stream,size))return (Icon)icon.Clone();
    }
    void TrayClicked(object sender,MouseEventArgs e) {
        if(e.Button!=MouseButtons.Left || IsDisposed)return;
        RestoreWindowState();
        Show();Activate();
    }
    void RestoreWindowState(){if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;if(fullscreen)LayoutSurface();}
    Font MonoFont(int size) { Font f = new Font("Consolas", size); fonts.Add(f); return f; }
    Font ScriptFont(string family,int size) {
        string key=family+":"+size;
        Font value;
        if(!scriptFonts.TryGetValue(key,out value)) { value=new Font(family,size); fonts.Add(value); scriptFonts[key]=value; }
        return value;
    }
    LanguageSpec Language { get { return Languages[Math.Max(0,lang.SelectedIndex)]; } }
    void ApplyTypingFont() {
        target.Font=ScriptFont(Language.FontName,preferences.FontSize);
        box.Font=ScriptFont(Language.FontName,preferences.FontSize-6);
    }
    void ConfigureLanguage() {
        LanguageSpec spec=Language;
        ApplyTypingFont();
        target.NativeShaping=!spec.Latin; target.Rtl=spec.Rtl;
        box.RightToLeft=spec.Rtl?RightToLeft.Yes:RightToLeft.No; box.TextAlign=spec.Rtl?HorizontalAlignment.Right:HorizontalAlignment.Left;
        keyboard.Turkish=lang.SelectedIndex==15;keyboard.Layout=KeyboardData.Layouts[lang.SelectedIndex];keyboard.Ui=Ui;keyboard.GuideOnly=false;
        Localize();keyboard.Invalidate(); LayoutSurface();
    }
    void Localize() {
        localizing=true;
        try {
            Text="ArchType | "+Ui.T("Practice");reset.Text=Ui.T("Reset");close.AccessibleName=Ui.T("Close");minimize.AccessibleName=Ui.T("Minimize");fullscreenButton.AccessibleName=Ui.T(fullscreen?"Restore":"Fullscreen")+" (F11)";
            focusButton.Text=Ui.T("FocusMode");
            focusButton.AccessibleName=focusButton.Text+" (F8)";
            settingsButton.AccessibleName=Ui.T("Preferences");
            historyButton.AccessibleName=Ui.T("History");
            retryButton.Text=retryButton.AccessibleName=Ui.T("RetryMistakes");
            mistakesList.AccessibleName=Ui.F("MistakesHeading",missedWords.Count);
            theme.AccessibleName=Ui.T("Theme");lang.AccessibleName=Ui.T("Language");wordTarget.AccessibleName=Ui.T("Target");timeTarget.AccessibleName=Ui.T("Duration");levelTarget.AccessibleName=Ui.T("Level");box.AccessibleName=Ui.T("Practice");
            string[] modes={"Time","Words","Beginner"},themes={"Gray","Black","Blue","White","Yellow"};
            for(int i=0;i<3;i++){modeButtons[i].Text=Ui.T(modes[i]);modeButtons[i].AccessibleName=modeButtons[i].Text;}
            for(int i=0;i<5;i++)theme.Items[i]=Ui.T(themes[i]);
            for(int i=0;i<4;i++)timeTarget.Items[i]=new[]{15,30,60,120}[i]+" "+Ui.T("Seconds");
            for(int i=0;i<7;i++)levelTarget.Items[i]=Ui.T("Level"+(i+1));
            foreach(ModernSelect select in new[]{theme,lang,timeTarget,wordTarget,levelTarget}){select.Ui=Ui;select.RightToLeft=Language.Rtl?RightToLeft.Yes:RightToLeft.No;select.Invalidate();}
            numbersButton.Text=Ui.T("Numbers");functionButton.Text=Ui.T("Function");numbersButton.AccessibleName=numbersButton.Text;functionButton.AccessibleName=Ui.T("FunctionDesc");
            footer.Text=Ui.T("Hint");keyboard.AccessibleName=Ui.F("Keyboard",keyboard.Layout.Name);keyboard.GuideText=Ui.T("LayoutNotice");
            Font font=ScriptFont(Language.Latin?"Segoe UI":Language.FontName,10);
            foreach(Control c in toolbar.Controls)c.Font=font;theme.Font=font;reset.Font=font;focusButton.Font=font;settingsHint.Font=font;footer.Font=font;score.Font=font;
            retryButton.Font=mistakesHeading.Font=font;
            runChart.Ui=Ui;runChart.Font=font;
            mistakesList.Font=ScriptFont(Language.FontName,16);
            mistakesList.RightToLeft=Language.Rtl?RightToLeft.Yes:RightToLeft.No;
            mistakesList.TextAlign=HorizontalAlignment.Center;
            foreach(Label c in new[]{speed,accuracy,elapsedLabel,clock})c.Font=ScriptFont(Language.Latin?"Segoe UI":Language.FontName,12);
            keyboard.Font=ScriptFont(Language.Latin?"Segoe UI":Language.FontName,11);
            foreach(Control c in new Control[]{settingsHint,footer,score,speed,accuracy,elapsedLabel,clock})c.RightToLeft=Language.Rtl?RightToLeft.Yes:RightToLeft.No;
        } finally {localizing=false;}
        UpdateMenu();
    }
    void CommitComposition() {
        if(editing || finished || !box.Enabled)return;
        SetInput(LanguageData.Normalize(box.Text.TrimEnd(' ')));
        if(box.Text.Trim().Length>0 && !watch.IsRunning) { watch.Start();timer.Start(); }
        ColorTarget(); UpdateStats(); UpdateProgress();
    }
    void Add(Control c, int x, int y, int w, int h) { c.SetBounds(x, y, w, h); Controls.Add(c); }
    static Color Hex(string s) { return ColorTranslator.FromHtml("#" + s); }
    void Palette() {
        string[] palettes = { "303235 E3E5E8 242629 F8CC38 FFA49A", "111215 F4F4F5 28292E A5EBC4 FFA8A8", "102840 E4F1FF 23415E 80DDFF FFB5A6", "FAFAF7 212725 E8ECE7 11654B A82225", "FFF1B5 352D17 F7DC7C 55400B 8B271E" };
        string[] p = palettes[Math.Max(0, theme.SelectedIndex)].Split(' ');
        BackColor = Hex(p[0]); ForeColor = Hex(p[1]); accent = Hex(p[3]); error = Hex(p[4]);
        ApplyColors(this, Hex(p[2]));
        toolbar.BackColor = Hex(p[2]); box.BackColor = BackColor;
        mistakesList.BackColor=toolbar.BackColor;
        mistakesHeading.ForeColor=retryButton.ForeColor=accent;
        runChart.BackColor=toolbar.BackColor;runChart.Accent=accent;runChart.Error=error;runChart.Invalidate();
        levelTarget.Accent=theme.Accent=lang.Accent=wordTarget.Accent=timeTarget.Accent=accent;levelTarget.RefreshPopupPalette(); theme.RefreshPopupPalette(); lang.RefreshPopupPalette();wordTarget.RefreshPopupPalette();timeTarget.RefreshPopupPalette();
        keyboard.BackColor = Hex(p[2]); keyboard.KeyColor = BackColor; keyboard.Accent = accent; keyboard.Error = error;
        target.Upcoming = ForeColor; target.Accent = accent; target.Error = error;
        speed.ForeColor = accuracy.ForeColor = elapsedLabel.ForeColor = clock.ForeColor = accent; ColorTarget();
        lang.Invalidate(); theme.Invalidate(); UpdateMenu();
    }
    void ApplyColors(Control parent, Color surface) {
        foreach(Control c in parent.Controls) { c.ForeColor=ForeColor; c.BackColor=c is ModernSelect || c is Button ? surface : BackColor; ApplyColors(c,surface); }
    }
    void OpenSettings() {
        using(var dialog=new PracticeSettingsDialog(Ui,preferences,settingsHint.Font,BackColor,ForeColor,toolbar.BackColor,accent,Language.Rtl)) {
            if(dialog.ShowDialog(this)==DialogResult.OK && !ApplySettings(dialog.Selection)) {
                MessageBox.Show(this,Ui.T("SaveSettingsFailed"),Ui.T("Preferences"),MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
        }
        if(box.Enabled)box.Focus();
    }
    void OpenHistory() {
        using(var dialog=new RunHistoryDialog(Ui,history,settingsHint.Font,BackColor,ForeColor,toolbar.BackColor,accent,Language.Rtl))dialog.ShowDialog(this);
        if(box.Enabled)box.Focus();
    }
    internal bool ApplySettings(PracticeSettings settings) {
        preferences=settings;
        ApplyTypingFont();
        UpdateDisplayVisibility();
        LayoutSurface();
        return preferences.Save(settingsPath);
    }
    void ColorTarget() {
        target.ForeColor = words.Count == 0 || LanguageData.Normalize(words.Peek()).StartsWith(LanguageData.Normalize(box.Text), StringComparison.Ordinal) ? accent : error;
        target.Input = box.Text; target.Invalidate();
        if(words.Count>0) { string next=LanguageData.Normalize(words.Peek()),input=LanguageData.Normalize(box.Text);int index=0;while(index<input.Length&&index<next.Length&&input[index]==next[index])index++;keyboard.HasError=!next.StartsWith(input,StringComparison.Ordinal);keyboard.Expected=index<next.Length?System.Globalization.StringInfo.GetNextTextElement(next,index):" "; }
        keyboard.Beginner=mode==PracticeMode.Beginner;
        keyboard.Invalidate();
    }
    bool Reviewing { get { return reviewWords!=null; } }
    bool IsTimedMode { get { return mode!=PracticeMode.Words; } }
    bool IsTimed { get { return !Reviewing && IsTimedMode; } }
    bool WritingInFocus { get { return focusMode && !finished; } }
    bool ShowMistakeResults { get { return finished && missedWords.Count>0; } }
    int Seconds { get { return new[]{15,30,60,120}[timePresetIndex]; } }
    int WordGoal { get { return Reviewing?reviewWords.Length:new[]{10,25,50,100}[wordPresetIndex]; } }
    void SelectMode(int index) { if((int)mode==index && !Reviewing)return; mode=(PracticeMode)index; SettingsChanged(); }
    void SelectPreset(int index) { if(localizing || presetIndex==index)return; presetIndex=index; SettingsChanged(); }
    void SettingsChanged() { reviewWords=null; UpdateMenu(); ResetTest(); }
    void UpdateMenu() {
        for(int i=0;i<3;i++)modeButtons[i].Selected=!Reviewing && i==(int)mode;
        levelTarget.Visible=!Reviewing && mode==PracticeMode.Beginner;
        wordTarget.Visible=!Reviewing && !IsTimedMode;wordTarget.SelectedIndex=wordPresetIndex;
        timeTarget.Visible=!Reviewing && IsTimedMode;timeTarget.SelectedIndex=timePresetIndex;
        numbersButton.Visible=functionButton.Visible=!Reviewing && mode!=PracticeMode.Beginner;
        numbersButton.Selected=numbersEnabled;functionButton.Selected=functionEnabled;
        numbersButton.AccessibleDescription=Ui.T("Numbers")+" · "+Ui.T(numbersEnabled?"On":"Off");
        functionButton.AccessibleDescription=Ui.T("FunctionDesc")+" · "+Ui.T(functionEnabled?"On":"Off");
        foreach(PillButton b in modeButtons.Concat(new[]{numbersButton,functionButton})) { b.SelectionColor=accent; b.Invalidate(); }
        footer.Text=mode==PracticeMode.Beginner && lessonLevel<6 && keyboard.Layout.Ime?Ui.T("PhoneticGuide"):Ui.T("Hint");
        settingsHint.Text=(Reviewing?Ui.T("MistakePractice"):Ui.T("SettingsReset"))+" · "+(IsTimed?Seconds+" "+Ui.T("Seconds"):Ui.F("Goal",WordGoal));
    }
    string Draw() {
        if(mode==PracticeMode.Beginner) {
            string[] lesson=KeyboardData.Lesson(lang.SelectedIndex,lessonLevel,Language);
            return lesson[rng.Next(lesson.Length)];
        }
        int serial=drawSerial++;
        string token;
        if(numbersEnabled && serial%4==2) {
            int number;
            do { number=rng.Next(10,1000); } while(recentNumbers.Contains(number));
            recentNumbers.Enqueue(number);
            if(recentNumbers.Count>=visibleWordLimit)recentNumbers.Dequeue();
            token=number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        } else {
            // Keep every possible visible span unique, using the word before punctuation.
            int index=rng.Next(availableWords.Count);
            token=availableWords[index];
            availableWords.RemoveAt(index);
            recentWords.Enqueue(token);
            if(recentWords.Count>=visibleWordLimit)availableWords.Add(recentWords.Dequeue());
        }
        if(functionEnabled && serial%3==1) {
            string[] marks=Language.Rtl?new[]{"،",".","!","؟"}:lang.SelectedIndex==1||lang.SelectedIndex==12?new[]{"、","。","！","？"}:lang.SelectedIndex==2||lang.SelectedIndex==6||lang.SelectedIndex==13?new[]{"।",",","!","?"}:new[]{",",".","!","?"};
            token+=marks[rng.Next(marks.Length)];
        }
        return token;
    }
    void ShowWords() {
        target.Flow=Reviewing || mode!=PracticeMode.Beginner;
        target.BalancedRows=(mode==PracticeMode.Words && !Reviewing?Math.Min(visibleWordLimit,WordGoal):visibleWordLimit)<=16;
        int pastCount;
        if(target.Flow) {
            int line=target.FirstLineCount;
            if(line<=0)viewportStart=Math.Max(viewportStart,attempts-2);
            int threshold=target.AdvanceAfterCount;
            if(line>0 && threshold>0)while(attempts-viewportStart>=threshold)viewportStart+=line;
            if(attempts-viewportStart+words.Count<6)viewportStart=Math.Min(viewportStart,Math.Max(0,attempts+words.Count-6));
            int historyLimit=words.Count==0?visibleWordLimit:visibleWordLimit-1;
            pastCount=Math.Min(historyLimit,Math.Min(completed.Count,Math.Max(0,attempts-viewportStart)));
        } else pastCount=Math.Min(completed.Count,Math.Max(2,6-words.Count));
        target.History=completed.Reverse().Take(pastCount).Reverse().ToArray();
        target.Words=words.Take((target.Flow?visibleWordLimit:6)-pastCount).ToArray();target.Text=words.Count>0?words.Peek():"";
        preview.Text=string.Join("   ",words.Skip(1).ToArray());target.Invalidate();
    }
    void SetInput(string text) { editing = true; try { box.Text = text; box.SelectionStart = box.TextLength; } finally { editing = false; } }
    void RememberMistake(string expected) {
        if(missedWordKeys.Add(expected.TrimEnd(PracticePunctuation)))missedWords.Add(expected);
    }
    void StartReview() {
        if(!ShowMistakeResults)return;
        reviewWords=missedWords.ToArray();
        UpdateMenu();
        ResetTest();
    }
    void ResetTest() {
        timer.Stop(); watch.Reset(); finished = false;
        editing=true;try{box.CancelComposition();}finally{editing=false;}
        target.Finished=false;keyboard.Finished=false;
        keyboard.ClearFlash();
        finalDuration=0;drawSerial=0;
        timeline.Reset();
        missedWords.Clear();missedWordKeys.Clear();
        mistakesList.Clear();
        viewportStart=0;target.FirstLineCount=target.AdvanceAfterCount=0;completed.Clear();words.Clear();
        if(Reviewing) {
            visibleWordLimit=Math.Min(MaxVisibleWords,reviewWords.Length);
            foreach(string word in reviewWords)words.Enqueue(word);
        } else {
            availableWords.Clear();recentWords.Clear();recentNumbers.Clear();
            availableWords.AddRange(Language.Words.Distinct(StringComparer.OrdinalIgnoreCase));
            visibleWordLimit=Math.Min(MaxVisibleWords,availableWords.Count);
            int count=mode==PracticeMode.Beginner?6:IsTimed?96:Math.Min(96,WordGoal);
            for(int i=0;i<count;i++)words.Enqueue(Draw());
        }
        hits = attempts = units = 0; box.Enabled = true; SetInput("");
        score.Text = Ui.T("Ready"); UpdateProgress(); ShowWords(); ColorTarget(); UpdateStats();
        UpdateDisplayVisibility();LayoutSurface();box.Focus();
    }
    void Typed() {
        if (editing || box.IsComposing || finished || !box.Enabled || words.Count == 0) return;
        if (watch.IsRunning && IsTimed && elapsed() >= Seconds) { Finish(); return; }
        string input = LanguageData.Normalize(box.Text.TrimStart());
        bool endedWithSpace=input.EndsWith(" "), lastCompletedCorrect=false;
        if (input != box.Text) SetInput(input);
        if (input.Length == 0) { ColorTarget(); return; }
        if (!watch.IsRunning) { watch.Start(); timer.Start(); }
        int separator;
        while ((separator = input.IndexOf(' ')) >= 0) {
            if (IsTimed && elapsed() >= Seconds) { Finish(); return; }
            string word = input.Substring(0, separator);
            if (word.Length > 0) {
                string expected = words.Peek();
                bool correct=word==LanguageData.Normalize(expected);
                timeline.RecordAttempt(word,correct);
                if(mode==PracticeMode.Beginner && !correct) {
                    if(!Reviewing)RememberMistake(expected);
                    SetInput(word);score.Text=Ui.T("FixInput");keyboard.Flash(word.Substring(word.Length-1),false);ColorTarget();UpdateStats();UpdateProgress();return;
                }
                if(!correct)RememberMistake(expected);
                attempts++; words.Dequeue();
                completed.Enqueue(expected);while(completed.Count>96)completed.Dequeue();
                lastCompletedCorrect=correct;
                if (lastCompletedCorrect) { hits++; units += LanguageData.Units(expected) + 1; score.Text = Ui.T("Correct"); }
                else score.Text = Ui.F("Expected",expected);
                if(!IsTimed && attempts>=WordGoal) { SetInput(""); Finish(); return; }
                if(!Reviewing && (IsTimed || attempts+words.Count<WordGoal))words.Enqueue(Draw());
            }
            input = input.Substring(separator + 1).TrimStart();
        }
        if (input != box.Text) { SetInput(input); ShowWords(); }
        if(input.Length>0) keyboard.Flash(input[input.Length-1].ToString(),words.Peek().StartsWith(input,StringComparison.Ordinal));
        else if(endedWithSpace) keyboard.Flash(" ",lastCompletedCorrect);
        ColorTarget(); UpdateStats(); UpdateProgress();
    }
    void TickTest() {
        if (finished || !watch.IsRunning) return;
        double seconds=elapsed();
        if(IsTimed && seconds>=Seconds)Finish();
        else { timeline.Sample(seconds,units);UpdateProgress(); }
        UpdateStats(); keyboard.Invalidate();
    }
    void Finish() {
        if(finished)return;
        finalDuration=IsTimed?Seconds:Math.Max(0,elapsed());
        timeline.Sample(finalDuration,units,true);
        finished = true; timer.Stop(); watch.Stop(); box.Enabled = false; clock.Text = IsTimed?Ui.T("TimeUp"):Ui.T("Finished")+"\n"+attempts+" / "+WordGoal;
        box.CancelComposition();target.Finished=true;target.Input="";keyboard.Finished=true;keyboard.Expected="";keyboard.HasError=false;keyboard.ClearFlash();
        score.Text = string.Format(Ui.Culture,Ui.T("Wpm")+": {0:0.#}     "+Ui.T("Accuracy")+": {1:0}%\n"+Ui.T("Correct")+": {2}/{3}", finalDuration<=0?0:units * 12.0 / finalDuration, attempts == 0 ? 0 : 100.0 * hits / attempts, hits, attempts);
        mistakesHeading.Text=mistakesList.AccessibleName=Ui.F("MistakesHeading",missedWords.Count);
        mistakesList.Text=string.Join("   ·   ",missedWords);
        mistakesList.Select(0,0);
        var result=new RunResult {
            Id=Guid.NewGuid(),CompletedUtc=DateTime.UtcNow,Language=lang.SelectedIndex,Mode=(int)mode,
            Review=Reviewing,Goal=IsTimed?Seconds:WordGoal,Level=mode==PracticeMode.Beginner?lessonLevel:0,
            Numbers=mode!=PracticeMode.Beginner && !Reviewing && numbersEnabled,Punctuation=mode!=PracticeMode.Beginner && !Reviewing && functionEnabled,
            HitCount=hits,AttemptCount=attempts,Duration=finalDuration,Net=finalDuration>0?units*12.0/finalDuration:0,Raw=timeline.RawWpm(finalDuration)
        };
        runChart.SetResult(result,timeline.Snapshot());
        history.Add(result);
        ShowWords();
        UpdateStats();
        UpdateDisplayVisibility();LayoutSurface();
        if(ShowMistakeResults)retryButton.Focus();
    }
    void UpdateProgress() { if(!finished)clock.Text=IsTimed?Ui.T("Remaining")+"\n"+Math.Ceiling(Math.Max(0,Seconds-(watch.IsRunning?elapsed():0)))+" "+Ui.T("Seconds"):Ui.T("Progress")+"\n"+attempts+" / "+WordGoal; }
    void UpdateStats() {
        double duration = finished ? finalDuration : watch.IsRunning ? (IsTimed?Math.Min(Seconds,elapsed()):elapsed()) : 0;
        speed.Text = string.Format(Ui.Culture,Ui.T("Wpm")+"\n{0:0.#}",duration<=0 ? 0 : units*12.0/(finished?duration:Math.Max(1,duration)));
        accuracy.Text=string.Format(Ui.Culture,Ui.T("Accuracy")+"\n%{0:0}",attempts==0?0:100.0*hits/attempts);
        elapsedLabel.Text=string.Format(Ui.Culture,Ui.T("Elapsed")+"\n{0:0.0} "+Ui.T("Seconds"),duration);
    }
    void RoundWindow() {
        if(ClientSize.Width<=0 || ClientSize.Height<=0) return;
        if(fullscreen){Region old=Region;Region=null;if(old!=null)old.Dispose();return;}
        using(GraphicsPath path=Shapes.Round(new Rectangle(0,0,Width,Height),24)) {
            Region old=Region; Region=new Region(path); if(old!=null) old.Dispose();
        }
    }
    void LayoutSurface() { LayoutSurfaceAtScale(Math.Max(.65f,DeviceDpi/96f*fitScale)); }
    IEnumerable<Control> TestControls { get { return Reviewing?modeButtons.Cast<Control>():modeButtons.Cast<Control>().Concat(new Control[]{IsTimedMode?timeTarget:wordTarget}); } }
    IEnumerable<Control> ContentControls { get { return Reviewing?new Control[]{lang}:new Control[]{lang}.Concat(mode==PracticeMode.Beginner?new Control[]{levelTarget}:new Control[]{numbersButton,functionButton}); } }
    internal IEnumerable<Control> MenuItems { get { return TestControls.Concat(ContentControls); } }
    void LayoutPracticeArea(int width,int top,int height,int inputTop,int inputHeight,int maxInputWidth=int.MaxValue) {
        target.SetBounds((ClientSize.Width-width)/2,top,width,height);
        int inset=mode==PracticeMode.Beginner && !Reviewing?target.NativeInset:Math.Max(target.NativeInset,width/20);
        int inputWidth=Math.Min(width-inset*2,maxInputWidth);
        // Keep the native editor focusable for keyboard, accessibility and IME.
        // The exercise surface covers it; input is drawn only in the word block.
        box.Bounds=target.Bounds;target.BringToFront();
    }
    internal void LayoutSurfaceAtScale(float scale) {
        if(layingOut || toolbar==null || Controls.Count<10)return;
        layingOut=true;
        try {
            Func<float,int> S=v=>(int)Math.Round(v*scale);
            bool lesson=mode==PracticeMode.Beginner && !Reviewing;
            bool compactReading=!lesson && !WritingInFocus && ClientSize.Height<S(900);
            int textGrowth=S(Math.Max(0,preferences.FontSize-27)*(lesson?3:6));
            int practiceHeight=S(lesson?70:compactReading?178:200)+textGrowth, inputHeight=Math.Max(box.PreferredHeight,S(42));
            int practiceWidth=ClientSize.Width-S(144);
            if(!lesson) {
                int wordCapacity=Reviewing?visibleWordLimit:Math.Min(MaxVisibleWords,Language.Words.Length);
                if(!IsTimed)wordCapacity=Math.Min(wordCapacity,WordGoal);
                practiceWidth=Math.Min(practiceWidth,S(Math.Max(360,96+34*wordCapacity)));
            }
            if(WritingInFocus) {
                int inputGap=S(8);
                inputHeight=box.PreferredHeight;
                int top=(ClientSize.Height-practiceHeight)/2;
                LayoutPracticeArea(Math.Min(practiceWidth,S(1160)),top,practiceHeight,top+practiceHeight+inputGap,inputHeight,lesson?S(320):int.MaxValue);
                return;
            }
            badge.SetBounds(S(32),S(8),S(64),S(64));
            int margin=S(32), gap=S(8), padding=S(16), rowHeight=Math.Max(S(36),lang.Font.Height+12), inner=ClientSize.Width-margin*2;
            Control[] first=TestControls.ToArray(),second=ContentControls.ToArray();
            foreach(Control c in first.Concat(second)) c.Width=c==lang?Math.Max(S(240),200):c==levelTarget?S(210):c==wordTarget||c==timeTarget?S(124):TextRenderer.MeasureText(c.Text,c.Font,Size.Empty,TextFormatFlags.NoPadding).Width+S(26);
            Func<Control[],int> WidthOf=items=>items.Sum(c=>c.Width)+gap*(items.Length-1);
            bool wrap=WidthOf(first)+S(16)+WidthOf(second)+S(24)>inner-padding*2;
            int height=rowHeight+S(24)+(wrap?rowHeight+gap:0);
            toolbar.SetBounds(margin,S(82),inner,height);
            toolbar.Separators.Clear();
            int x=padding,y=S(12);
            foreach(Control c in first) {
                if(c==timeTarget || c==wordTarget) { toolbar.Separators.Add(new Rectangle(x+S(4),y+S(7),1,rowHeight-S(14)));x+=S(16); }
                c.SetBounds(x,y,c.Width,rowHeight); x+=c.Width+gap;
            }
            if(wrap) { x=padding;y+=rowHeight+gap; }
            else { x=Math.Max(x+S(16),inner-padding-WidthOf(second));toolbar.Separators.Add(new Rectangle(x-S(12),y+S(7),1,rowHeight-S(14))); }
            foreach(Control c in second) {
                c.SetBounds(x,y,c.Width,rowHeight);x+=c.Width+gap;
            }
            int delta=height-S(60);
            settingsHint.SetBounds(margin,toolbar.Bottom+S(2),inner,S(24));
            var stats=new List<Label>(4);
            if(preferences.ShowSpeed)stats.Add(speed);
            if(preferences.ShowAccuracy)stats.Add(accuracy);
            if(preferences.ShowTimer)stats.AddRange(new[]{elapsedLabel,clock});
            int statWidth=Math.Min(S(160),(ClientSize.Width-S(100))/Math.Max(1,stats.Count)),statX=(ClientSize.Width-statWidth*stats.Count)/2;
            int statTop=S(lesson?160:compactReading?172:180)+delta;
            for(int i=0;i<stats.Count;i++)stats[i].SetBounds(statX+i*statWidth,statTop,statWidth,S(compactReading?44:62));
            int practiceTop=S(lesson?226:compactReading?222:242)+delta;
            int inputTop=practiceTop+practiceHeight+S(lesson?4:3);
            LayoutPracticeArea(practiceWidth,practiceTop,practiceHeight,inputTop,inputHeight);
            int chartWidth=Math.Min(ClientSize.Width-S(96),S(1340));
            int chartTop=settingsHint.Bottom+S(20);
            int chartHeight=Math.Max(232,S(254));
            runChart.SetBounds((ClientSize.Width-chartWidth)/2,chartTop,chartWidth,chartHeight);
            int resultWidth=Math.Min(chartWidth,S(900));
            int resultLeft=(ClientSize.Width-resultWidth)/2;
            mistakesHeading.SetBounds(resultLeft,runChart.Bottom+S(12),resultWidth,S(28));
            int resultHeight=S(37);
            if(ShowMistakeResults) {
                int textHeight=TextRenderer.MeasureText(mistakesList.Text,mistakesList.Font,new Size(resultWidth-S(12),32767),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height;
                int maximumHeight=Math.Max(resultHeight,Math.Min(S(123),ClientSize.Height-mistakesHeading.Bottom-S(72)));
                resultHeight=Math.Min(maximumHeight,Math.Max(resultHeight,textHeight+S(12)));
                mistakesList.ScrollBars=textHeight+S(12)>maximumHeight?ScrollBars.Vertical:ScrollBars.None;
            }
            mistakesList.SetBounds(resultLeft,mistakesHeading.Bottom+S(4),resultWidth,resultHeight);
            int retryWidth=Math.Min(resultWidth,TextRenderer.MeasureText(retryButton.Text,retryButton.Font).Width+S(38));
            retryButton.SetBounds((ClientSize.Width-retryWidth)/2,mistakesList.Bottom+S(14),retryWidth,S(33));
            int scoreTop=Math.Max(S(lesson?342:compactReading?440:488)+delta+textGrowth,inputTop+box.PreferredHeight+S(3));
            score.SetBounds(S(64),scoreTop,ClientSize.Width-S(128),S(lesson||compactReading?28:36));
            int keyY=Math.Max(S(lesson?380:compactReading?471:530)+delta+textGrowth,score.Bottom+S(3));
            int keyboardWidth=Math.Min(S(1160),ClientSize.Width-S(128));
            int keyboardMinimum=Math.Max(S(150),keyboard.MinimumReadableHeight);
            int keyboardIdeal=Math.Max(keyboardMinimum,ClientSize.Height-S(82)-keyY);
            int keyboardHeight=Math.Min(Math.Min(ClientSize.Height/3,S(320)),Math.Min(Math.Max(1,ClientSize.Height-S(64)-keyY),keyboardIdeal));
            keyboard.SetBounds((ClientSize.Width-keyboardWidth)/2,keyY,keyboardWidth,keyboardHeight);
            footer.SetBounds(S(64),ClientSize.Height-S(62),ClientSize.Width-S(128),S(30));
            reset.SetBounds(ClientSize.Width-S(526),S(20),S(116),S(36));
            int focusWidth=TextRenderer.MeasureText(focusButton.Text,focusButton.Font,Size.Empty,TextFormatFlags.NoPadding).Width+S(28);
            focusButton.SetBounds(reset.Left-S(16)-focusWidth,S(20),focusWidth,S(36));
            int titleWidth=Math.Min(S(220),focusButton.Left-S(126));
            title.SetBounds(S(110),S(20),Math.Max(1,titleWidth),S(42));
            theme.SetBounds(ClientSize.Width-S(394),S(23),S(120),Math.Max(theme.PreferredHeight,S(32)));
            historyButton.SetBounds(ClientSize.Width-S(266),S(20),S(40),S(36));
            settingsButton.SetBounds(ClientSize.Width-S(218),S(20),S(40),S(36));
            fullscreenButton.SetBounds(ClientSize.Width-S(170),S(20),S(40),S(36));
            minimize.SetBounds(ClientSize.Width-S(122),S(20),S(40),S(36));
            close.SetBounds(ClientSize.Width-S(74),S(20),S(40),S(36));
            toolbar.Invalidate();
        } finally { layingOut=false; }
    }
    internal void FitToWorkArea(Rectangle area) {
        double factor=Math.Min(1,Math.Min((area.Width-24)/(double)Width,(area.Height-24)/(double)Height));
        if(factor<1 && factor>0) {
            Size minimum=MinimumSize; MinimumSize=Size.Empty;
            fitScale*=(float)factor;
            Scale(new SizeF((float)factor,(float)factor));
            MinimumSize=new Size((int)(minimum.Width*factor),(int)(minimum.Height*factor));
            Location=new Point(area.X+(area.Width-Width)/2,area.Y+(area.Height-Height)/2);
            RoundWindow();
            LayoutSurface();
        }
    }
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr handle,int message,IntPtr wparam,IntPtr lparam);
    void DragWindow(object sender,MouseEventArgs e) { if(e.Button==MouseButtons.Left && !fullscreen) { ReleaseCapture(); SendMessage(Handle,0xA1,(IntPtr)2,IntPtr.Zero); } }
    internal int ResizeHit(Point p) {
        if(fullscreen)return 1;
        int margin=Math.Max(6,9*DeviceDpi/96);bool l=p.X<margin,r=p.X>=ClientSize.Width-margin,t=p.Y<margin,b=p.Y>=ClientSize.Height-margin;
        return l&&t?13:r&&t?14:l&&b?16:r&&b?17:l?10:r?11:t?12:b?15:1;
    }
    protected override void WndProc(ref Message m) {
        base.WndProc(ref m);
        if(m.Msg==0x84 && (int)m.Result==1) {
            Point p=PointToClient(new Point(unchecked((short)((long)m.LParam&0xffff)),unchecked((short)(((long)m.LParam>>16)&0xffff))));m.Result=(IntPtr)ResizeHit(p);
        }
    }
    void UpdateDisplayVisibility() {
        foreach(Control control in Controls)
            control.Visible=!WritingInFocus || control==target || control==box;
        bool showResults=ShowMistakeResults;
        mistakesHeading.Visible=mistakesList.Visible=retryButton.Visible=showResults;
        target.Visible=box.Visible=!finished;
        runChart.Visible=finished;
        if(!WritingInFocus) {
            score.Visible=footer.Visible=!finished;
            keyboard.Visible=!finished && preferences.ShowKeyboard;
            speed.Visible=!finished && preferences.ShowSpeed;
            accuracy.Visible=!finished && preferences.ShowAccuracy;
            elapsedLabel.Visible=clock.Visible=!finished && preferences.ShowTimer;
        }
    }
    void SetFocusMode(bool enabled) {
        if(focusMode==enabled)return;
        focusMode=enabled;
        UpdateDisplayVisibility();
        LayoutSurface();
        if(box.Enabled)box.Focus();
        else if(ShowMistakeResults)retryButton.Focus();
    }
    void ToggleFullscreen(){if(fullscreen)ExitFullscreen();else EnterFullscreen(Screen.FromControl(this).Bounds);if(box.Enabled)box.Focus();}
    internal void EnterFullscreen(Rectangle screenBounds) {
        if(fullscreen)return;
        savedBounds=WindowState==FormWindowState.Normal?Bounds:RestoreBounds;savedMinimum=MinimumSize;savedState=WindowState;savedFitScale=fitScale;
        fullscreen=true;MinimumSize=Size.Empty;WindowState=FormWindowState.Normal;
        fitScale=Math.Min(savedFitScale,Math.Min(1,Math.Min(screenBounds.Width/(1160f*DeviceDpi/96f),screenBounds.Height/(840f*DeviceDpi/96f))));
        Bounds=screenBounds;fullscreenButton.Text="▣";fullscreenButton.AccessibleName=Ui.T("Restore")+" (F11)";LayoutSurface();RoundWindow();
    }
    internal void ExitFullscreen() {
        if(!fullscreen)return;fullscreen=false;WindowState=FormWindowState.Normal;fitScale=savedFitScale;Bounds=savedBounds;MinimumSize=savedMinimum;WindowState=savedState;
        fullscreenButton.Text="□";fullscreenButton.AccessibleName=Ui.T("Fullscreen")+" (F11)";LayoutSurface();RoundWindow();
        if(box.Enabled)box.Focus();
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData) {
        if(keyData==Keys.F11){ToggleFullscreen();return true;}
        if(!box.IsComposing) {
            if(keyData==Keys.F8){SetFocusMode(!focusMode);return true;}
            if(keyData==Keys.Escape && focusMode){SetFocusMode(false);return true;}
            if(keyData==Keys.Escape && fullscreen){ExitFullscreen();return true;}
        }
        return base.ProcessCmdKey(ref msg,keyData);
    }
    protected override void Dispose(bool disposing) {
        if (disposing) {
            timer.Dispose();watch.Stop();
            if(!trayReleased) { tray.Visible=false;tray.Icon=null;tray.Dispose();trayReleased=true; }
        }
        base.Dispose(disposing);
        if (disposing) {
            if (logo != null) { logo.Dispose(); logo = null; }
            if (ownedIcon != null) { ownedIcon.Dispose(); ownedIcon = null; }
            if (ownedTrayIcon != null) { ownedTrayIcon.Dispose(); ownedTrayIcon = null; }
            foreach (Font f in fonts) f.Dispose(); fonts.Clear();
        }
    }
    protected override void OnFormClosed(FormClosedEventArgs e) { if(!trayReleased)tray.Visible=false;base.OnFormClosed(e); }
    [STAThread] static void Main() {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        using (ArchType form = new ArchType(preferenceFile:PracticeSettings.DefaultPath,historyFile:RunHistory.DefaultPath)) Application.Run(form);
    }
}

static class Shapes {
    internal static GraphicsPath Round(Rectangle bounds, int radius) {
        int d=Math.Max(2,Math.Min(radius*2,Math.Min(bounds.Width,bounds.Height)));
        GraphicsPath p=new GraphicsPath();
        p.AddArc(bounds.X,bounds.Y,d,d,180,90); p.AddArc(bounds.Right-d,bounds.Y,d,d,270,90);
        p.AddArc(bounds.Right-d,bounds.Bottom-d,d,d,0,90); p.AddArc(bounds.X,bounds.Bottom-d,d,d,90,90); p.CloseFigure(); return p;
    }
}
sealed class RoundedPanel : Panel {
    internal readonly List<Rectangle> Separators=new List<Rectangle>();
    internal RoundedPanel() { DoubleBuffered=true; SetStyle(ControlStyles.ResizeRedraw,true); }
    protected override void OnPaintBackground(PaintEventArgs e) {
        e.Graphics.Clear(Parent==null ? BackColor : Parent.BackColor); e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using(GraphicsPath path=Shapes.Round(ClientRectangle,24)) using(Brush b=new SolidBrush(BackColor)) e.Graphics.FillPath(b,path);
    }
    protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); using(Pen pen=new Pen(Color.FromArgb(60,ForeColor)))foreach(Rectangle r in Separators)e.Graphics.DrawLine(pen,r.X,r.Y,r.X,r.Bottom); }
}
class RoundButton : Button {
    internal RoundButton() { SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true); FlatStyle=FlatStyle.Flat; Cursor=Cursors.Hand; }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.Clear(Parent.BackColor); e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using(GraphicsPath path=Shapes.Round(new Rectangle(0,0,Width-1,Height-1),12)) {
            using(Brush b=new SolidBrush(BackColor)) e.Graphics.FillPath(b,path);
            using(Pen pen=new Pen(Focused ? ForeColor : Color.FromArgb(90,ForeColor))) e.Graphics.DrawPath(pen,path);
        }
        TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
    }
}
sealed class PillButton : RoundButton {
    internal bool Selected;
    internal Color SelectionColor;
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.Clear(Parent.BackColor); e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        Color color=Selected?SelectionColor:ForeColor;
        using(GraphicsPath path=Shapes.Round(new Rectangle(0,0,Width-1,Height-1),Height/2)) {
            using(Pen pen=new Pen(Selected?SelectionColor:Color.FromArgb(65,ForeColor)))e.Graphics.DrawPath(pen,path);
        }
        TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,color,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
        if(Focused && ShowFocusCues)using(GraphicsPath ring=Shapes.Round(new Rectangle(4,4,Width-9,Height-9),Math.Max(2,Height/2-4)))using(Pen pen=new Pen(SelectionColor,1.5f))e.Graphics.DrawPath(pen,ring);
    }
}
sealed class PracticeLabel : Label {
    const int FlowRows=3;
    internal string[] Words=new string[0],History=new string[0];
    internal string Input="";
    internal Color Accent,Error,Upcoming;
    internal bool NativeShaping,Rtl,Flow,Finished,BalancedRows;
    internal int FirstLineCount,AdvanceAfterCount;
    internal string CompositionText="";
    internal PracticeLabel() { DoubleBuffered=true; SetStyle(ControlStyles.ResizeRedraw,true); }
    internal sealed class WordPlacement { internal string Word;internal int Index;internal Rectangle Bounds; }
    internal int NativeInset { get { return Math.Max(10,Font.Height/4); } }
    string[] placedWords,placedHistory; Font placedFont,drawFont,pastFont; Size placedSize; bool placedNative,placedRtl,placedFlow,placedBalanced; float placedDpiX,placedDpiY;
    List<WordPlacement> placed;
    internal float RenderPointSize {get{return drawFont==null?Font.Size:drawFont.Size;}}
    int Measure(Graphics g,string word,Font font,TextFormatFlags flags) {
        return NativeShaping?TextRenderer.MeasureText(g,word,font,new Size(32767,32767),flags).Width:word.Sum(c=>TextRenderer.MeasureText(g,c.ToString(),font,new Size(32767,32767),flags).Width);
    }
    List<WordPlacement> Arrange(Graphics graphics,Font font) {
        var result=new List<WordPlacement>();var row=new List<WordPlacement>();
        int inset=Flow?Math.Max(NativeInset,Width/20):NativeInset,available=Width-inset*2,y=4,rowWidth=0,rowNumber=0;
        TextFormatFlags flags=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|(NativeShaping?0:TextFormatFlags.NoPadding);
        int gap=TextRenderer.MeasureText(graphics," ",font,Size.Empty,flags).Width;
        Action flush=()=> {
            int left=Flow?inset:(Width-rowWidth)/2,cursor=Rtl?(Flow?Width-inset:left+rowWidth):left;
            foreach(var item in row) {int width=item.Bounds.Width;item.Bounds=new Rectangle(Rtl?cursor-width:cursor,y,width,font.Height+4);result.Add(item);cursor+=Rtl?-width-gap:width+gap;}
            row.Clear();rowWidth=0;
        };
        var display=History.Concat(Words).ToArray();
        var widths=display.Select(word=>Measure(graphics,word,font,flags)).ToArray();
        // Dense reading uses natural width wrapping. Sparse languages/finite
        // context keep balanced rows without changing their quota mid-page.
        int wordsPerRow=Flow && BalancedRows?(display.Length+FlowRows-1)/FlowRows:int.MaxValue;
        for(int index=0;index<display.Length;index++) {
            string word=display[index];int width=widths[index];
            if(width>available)break;
            if(row.Count>0 && (rowWidth+gap+width>available || row.Count>=wordsPerRow)) {
                flush();rowNumber++;y+=font.Height+Math.Max(4,font.Height/5);
            }
            if(!Flow && y+font.Height+7>Height)break;
            if(row.Count>0)rowWidth+=gap;rowWidth+=width;
            row.Add(new WordPlacement{Word=word,Index=index,Bounds=new Rectangle(0,0,width,font.Height+4)});
        }
        flush();
        if(Flow && result.Count>0) {
            int stride=font.Height+Math.Max(4,font.Height/5);
            var active=result.FirstOrDefault(p=>p.Index==History.Length);
            int firstTop=result[0].Bounds.Top;
            int lastPageTop=Math.Max(firstTop,result[result.Count-1].Bounds.Top-stride*(FlowRows-1));
            int top=active==null?firstTop:Math.Min(Math.Max(firstTop,active.Bounds.Top-stride),lastPageTop);
            result=result.Where(p=>p.Bounds.Top>=top && p.Bounds.Top<top+stride*FlowRows).ToList();
            foreach(var item in result)item.Bounds=new Rectangle(item.Bounds.Left,item.Bounds.Top-top+4,item.Bounds.Width,item.Bounds.Height);
            result=result.Where(p=>p.Bounds.Bottom+2<=Height).ToList();
        }
        return result;
    }
    internal List<WordPlacement> NativePlacements(Graphics graphics) {
        if(placed!=null && ReferenceEquals(placedWords,Words) && ReferenceEquals(placedHistory,History) && ReferenceEquals(placedFont,Font) && placedSize==Size && placedNative==NativeShaping && placedRtl==Rtl && placedFlow==Flow && placedBalanced==BalancedRows && placedDpiX==graphics.DpiX && placedDpiY==graphics.DpiY)return placed;
        if(drawFont!=null)drawFont.Dispose();if(pastFont!=null)pastFont.Dispose();
        float minimum=Math.Min(Font.Size,18*Font.Size/27f),step=Math.Max(.5f,Font.Size/27f),point=Font.Size;
        int count=History.Length+Words.Length;
        while(true) {
            drawFont=new Font(Font.FontFamily,point,Font.Style);
            placed=Arrange(graphics,drawFont);
            if((Flow?placed.Count>=Math.Min(6,count) && fontHeightFits(drawFont):placed.Count==count) || point<=minimum+.01f)break;
            drawFont.Dispose();point=Math.Max(minimum,point-step);
        }
        pastFont=new Font(drawFont,drawFont.Style|FontStyle.Strikeout);
        placedWords=Words;placedHistory=History;placedFont=Font;placedSize=Size;FirstLineCount=placed.Count==0?0:placed.Count(p=>p.Bounds.Top==placed[0].Bounds.Top);
        var rows=placed.GroupBy(p=>p.Bounds.Top).OrderBy(row=>row.Key).ToArray();AdvanceAfterCount=rows.Length>=3?rows.Take(2).Sum(row=>row.Count()):0;placedNative=NativeShaping;placedRtl=Rtl;placedFlow=Flow;placedBalanced=BalancedRows;placedDpiX=graphics.DpiX;placedDpiY=graphics.DpiY;return placed;
    }
    internal Rectangle InputCaret {
        get {
            var current=placed==null?null:placed.FirstOrDefault(p=>p.Index==History.Length);
            if(current==null||drawFont==null)return new Rectangle(Width/2,4,2,Font.Height);
            int length=Math.Min(Input.Length,current.Word.Length),advance=length==0?0:TextRenderer.MeasureText(current.Word.Substring(0,length),drawFont,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix).Width;
            int x=Rtl?current.Bounds.Right-3-advance:current.Bounds.Left+advance;
            return new Rectangle(Math.Max(0,Math.Min(Width-2,x)),current.Bounds.Top,2,drawFont.Height);
        }
    }
    bool fontHeightFits(Font f){return f.Height*FlowRows+Math.Max(4,f.Height/5)*(FlowRows-1)+8<=Height;}
    Color MutedColor {get{return Color.FromArgb((Upcoming.R*3+BackColor.R)/4,(Upcoming.G*3+BackColor.G)/4,(Upcoming.B*3+BackColor.B)/4);}}
    Color PastColor {get{return Color.FromArgb((Upcoming.R+BackColor.R)/2,(Upcoming.G+BackColor.G)/2,(Upcoming.B+BackColor.B)/2);}}
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.Clear(BackColor);
        var positions=NativePlacements(e.Graphics);
        TextFormatFlags flags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.PreserveGraphicsClipping;
        int gap=TextRenderer.MeasureText(e.Graphics," ",drawFont,Size.Empty,flags).Width;
        foreach(var placement in positions) {
            Rectangle rect=placement.Bounds;string word=placement.Word;bool past=placement.Index<History.Length,current=!Finished && placement.Index==History.Length && Words.Length>0;
            if(NativeShaping) {
                TextRenderer.DrawText(e.Graphics,word,past&&!Flow?pastFont:drawFont,rect,past?(Flow?Upcoming:PastColor):current&&Input.Length>0?ForeColor:Flow?MutedColor:Upcoming,TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.PreserveGraphicsClipping|(Rtl?TextFormatFlags.RightToLeft|TextFormatFlags.Right:TextFormatFlags.Left));
                if(current)using(Pen pen=new Pen(Accent,2)) {
                    if(Flow){string prefix=Input.Substring(0,Math.Min(Input.Length,word.Length));int advance=prefix.Length==0?0:TextRenderer.MeasureText(e.Graphics,prefix,drawFont,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix).Width;int caret=Math.Max(rect.Left+2,Math.Min(rect.Right-2,Rtl?rect.Right-3-advance:rect.Left+3+advance));e.Graphics.DrawLine(pen,caret,rect.Top+2,caret,rect.Bottom-3);}
                    else e.Graphics.DrawLine(pen,rect.Left+3,rect.Bottom-1,rect.Right-3,rect.Bottom-1);
                }
            } else if(current) {
                int cx=rect.Left,y=rect.Top;
                for(int i=0;i<word.Length;i++) {
                    Color color=i<Input.Length?(word[i]==Input[i]?(Flow?Upcoming:Accent):Error):(Flow?MutedColor:Upcoming);
                    string ch=word[i].ToString();int cw=TextRenderer.MeasureText(e.Graphics,ch,drawFont,Size.Empty,flags).Width;
                    TextRenderer.DrawText(e.Graphics,ch,drawFont,new Point(cx,y),color,flags);
                    if(i==Input.Length)using(Pen pen=new Pen(Accent,2)){if(Flow)e.Graphics.DrawLine(pen,cx,y+2,cx,y+drawFont.Height-2);else e.Graphics.DrawLine(pen,cx,y+drawFont.Height+2,cx+cw-2,y+drawFont.Height+2);}cx+=cw;
                }
                if(Input.Length>=word.Length)using(Pen pen=new Pen(Accent,2)){int end=Math.Min(Width-NativeInset,cx+gap-2);if(Flow)e.Graphics.DrawLine(pen,Math.Min(cx,Width-NativeInset),rect.Top+2,Math.Min(cx,Width-NativeInset),rect.Top+drawFont.Height-2);else e.Graphics.DrawLine(pen,Math.Min(cx,end-3),rect.Top+drawFont.Height+2,end,rect.Top+drawFont.Height+2);}
            } else TextRenderer.DrawText(e.Graphics,word,past&&!Flow?pastFont:drawFont,new Point(rect.Left,rect.Top),past?(Flow?Upcoming:PastColor):Flow?MutedColor:Upcoming,flags);
        }
        PaintComposition(e.Graphics);
    }
    void PaintComposition(Graphics graphics) {
        if(string.IsNullOrEmpty(CompositionText)||Finished||drawFont==null)return;
        Rectangle caret=InputCaret;
        var flags=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.PreserveGraphicsClipping;
        int width=Math.Min(Width-NativeInset*2,TextRenderer.MeasureText(graphics,CompositionText,drawFont,Size.Empty,flags).Width);
        int left=Math.Max(NativeInset,Math.Min(Width-NativeInset-width,Rtl?caret.X-width:caret.X));
        var area=new Rectangle(left,caret.Top,width,Math.Min(drawFont.Height+4,Height-caret.Top));
        using(var brush=new SolidBrush(BackColor))graphics.FillRectangle(brush,area);
        TextRenderer.DrawText(graphics,CompositionText,drawFont,area,Accent,flags|(Rtl?TextFormatFlags.Right|TextFormatFlags.RightToLeft:TextFormatFlags.Left));
        using(var pen=new Pen(Accent))graphics.DrawLine(pen,area.Left,area.Bottom-2,area.Right,area.Bottom-2);
    }
    protected override void Dispose(bool disposing){if(disposing){if(drawFont!=null)drawFont.Dispose();if(pastFont!=null)pastFont.Dispose();drawFont=pastFont=null;}base.Dispose(disposing);}
}
