using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Text;
static class Tests {
    static int checks;
    static BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static T Get<T>(object f, string name) { return (T)f.GetType().GetField(name, flags).GetValue(f); }
    static void Call(object f, string name) { f.GetType().GetMethod(name, flags).Invoke(f, null); }
    static void Select(ArchType f,string name,int index) { f.GetType().GetMethod(name,flags).Invoke(f,new object[]{index}); }
    static void Click(Control c) { c.GetType().GetMethod("OnClick",flags).Invoke(c,new object[]{EventArgs.Empty}); }
    static void Ime(ImeTextBox box,int code) { object[] args={Message.Create(box.Handle,code,IntPtr.Zero,IntPtr.Zero)}; typeof(ImeTextBox).GetMethod("WndProc",flags).Invoke(box,args); }
    // Inspect a control's own visibility while its parent form stays hidden.
    static readonly MethodInfo controlGetState=typeof(Control).GetMethod("GetState",flags);
    static bool LocallyVisible(Control control) { return (bool)controlGetState.Invoke(control,new object[]{2}); }
    // Draw each control's own surface while the whole form stays hidden. No Show,
    // foreground activation, desktop capture, or injected mouse/keyboard input.
    static void PaintTree(Control control,Graphics destination,Point origin) {
        // Native WM_PRINT ignores an empty window region. Respect the editor's
        // real clip instead of painting a false opaque rectangle over the words.
        if(control is ImeTextBox && control.Region!=null && control.Region.IsEmpty(destination))return;
        using(var surface=new Bitmap(control.Width,control.Height)) {
            if(control is PracticeLabel)using(var graphics=Graphics.FromImage(surface))
                typeof(PracticeLabel).GetMethod("OnPaint",flags).Invoke(control,new object[]{new PaintEventArgs(graphics,new Rectangle(Point.Empty,control.Size))});
            else control.DrawToBitmap(surface,new Rectangle(Point.Empty,control.Size));
            destination.DrawImageUnscaled(surface,origin);
        }
        var form=control.FindForm() as ArchType;
        IEnumerable<Control> children=form!=null && control==Get<RoundedPanel>(form,"toolbar")?form.MenuItems:control.Controls.Cast<Control>();
        foreach(Control child in children.Reverse().Where(LocallyVisible))PaintTree(child,destination,new Point(origin.X+child.Left,origin.Y+child.Top));
    }
    static void Render(ArchType form,string path) {
        using(var bitmap=new Bitmap(form.Width,form.Height))using(Graphics graphics=Graphics.FromImage(bitmap)) { PaintTree(form,graphics,Point.Empty);bitmap.Save(path); }
    }
    static Rectangle AnchorInForm(Control control) {
        Point point=control.Location;Control parent=control.Parent;
        while(parent!=null && !(parent is Form)) { point.Offset(parent.Left,parent.Top);parent=parent.Parent; }
        return new Rectangle(point,control.Size);
    }
    static void RenderOpenList(ArchType form,ModernSelect select,string path,bool firstPage) {
        using(var list=select.CreateChoiceList()) {
            if(firstPage)list.HandleKey(Keys.Home);
            Rectangle bounds=ModernSelect.PopupBounds(AnchorInForm(select),new Size(Math.Max(select.Width,260),list.RowHeight*Math.Min(8,list.Items.Length)+16),new Rectangle(Point.Empty,form.Size));
            list.Size=bounds.Size;list.EnsureCursorVisible();
            using(var bitmap=new Bitmap(form.Width,form.Height))using(Graphics graphics=Graphics.FromImage(bitmap)) {
                PaintTree(form,graphics,Point.Empty);
                var state=graphics.Save();
                using(var clip=Shapes.Round(bounds,14))graphics.SetClip(clip);
                PaintTree(list,graphics,bounds.Location);graphics.Restore(state);bitmap.Save(path);
            }
        }
    }
    static void MenuFits(ArchType f,string label) {
        var toolbar=Get<RoundedPanel>(f,"toolbar"); var items=f.MenuItems.ToArray();
        Check(items.All(c=>c.Right<=toolbar.Width && c.Bottom<=toolbar.Height && c.Left>=0 && c.Top>=0),label+" menu items inside capsule");
        Check(!items.Any(a=>items.Any(b=>a!=b && a.Bounds.IntersectsWith(b.Bounds))),label+" menu items do not overlap");
    }
    static void Check(bool result, string name) { if (!result) throw new Exception(name); checks++; Console.WriteLine("PASS " + name); }
    static void Queue(ArchType f, params string[] values) { var q = Get<Queue<string>>(f, "words"); q.Clear(); Get<Queue<string>>(f,"completed").Clear(); foreach (var v in values) q.Enqueue(v); }
    static double L(Color c) { Func<byte,double> s = v => v/255.0 <= .04045 ? v/255.0/12.92 : Math.Pow((v/255.0+.055)/1.055,2.4); return .2126*s(c.R)+.7152*s(c.G)+.0722*s(c.B); }
    static double Contrast(Color a, Color b) { return (Math.Max(L(a),L(b))+.05)/(Math.Min(L(a),L(b))+.05); }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr LoadLibraryEx(string file,IntPtr reserved,uint flags);
    [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr module);
    delegate bool ResourceCallback(IntPtr module,IntPtr type,IntPtr name,IntPtr parameter);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool EnumResourceNames(IntPtr module,IntPtr type,ResourceCallback callback,IntPtr parameter);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindResource(IntPtr module,IntPtr name,IntPtr type);
    [DllImport("kernel32.dll")] static extern uint SizeofResource(IntPtr module,IntPtr resource);
    [DllImport("kernel32.dll")] static extern IntPtr LoadResource(IntPtr module,IntPtr resource);
    [DllImport("kernel32.dll")] static extern IntPtr LockResource(IntPtr resource);
    static byte[] NativeResource(IntPtr module,IntPtr name,int type) {
        IntPtr resource=FindResource(module,name,(IntPtr)type);if(resource==IntPtr.Zero)throw new Exception("Missing native resource "+type);
        byte[] bytes=new byte[SizeofResource(module,resource)];Marshal.Copy(LockResource(LoadResource(module,resource)),bytes,0,bytes.Length);return bytes;
    }
    static Dictionary<int,byte[]> ReadIco(string path) {
        byte[] file=File.ReadAllBytes(path);var frames=new Dictionary<int,byte[]>();
        using(var reader=new BinaryReader(new MemoryStream(file))) {
            Check(reader.ReadUInt16()==0 && reader.ReadUInt16()==1,"valid ICO directory");int count=reader.ReadUInt16();
            for(int i=0;i<count;i++) { int size=reader.ReadByte();if(size==0)size=256;reader.ReadBytes(7);int length=reader.ReadInt32(),offset=reader.ReadInt32();byte[] data=new byte[length];Buffer.BlockCopy(file,offset,data,0,length);frames.Add(size,data); }
        }
        return frames;
    }
    static void CheckNativeIcons(string path,Dictionary<int,byte[]> frames) {
        IntPtr module=LoadLibraryEx(path,IntPtr.Zero,0x22);if(module==IntPtr.Zero)throw new Exception("Could not inspect PE resources: "+path);
        try {
            IntPtr group=IntPtr.Zero;ResourceCallback callback=(m,t,n,p)=> { group=n;return false; };EnumResourceNames(module,(IntPtr)14,callback,IntPtr.Zero);GC.KeepAlive(callback);
            using(var reader=new BinaryReader(new MemoryStream(NativeResource(module,group,14)))) {
                reader.ReadUInt16();reader.ReadUInt16();int count=reader.ReadUInt16();Check(count==frames.Count,"EXE contains all icon resolutions: "+Path.GetFileName(path));
                for(int i=0;i<count;i++) { int size=reader.ReadByte();if(size==0)size=256;reader.ReadBytes(7);int length=reader.ReadInt32();int id=reader.ReadUInt16();byte[] data=NativeResource(module,(IntPtr)id,3);Check(data.Length==length && data.SequenceEqual(frames[size]),"EXE icon resource matches source "+Path.GetFileName(path)+" "+size); }
            }
        } finally { FreeLibrary(module); }
    }
    static bool SameBitmap(Bitmap a,Bitmap b) {
        if(a.Size!=b.Size)return false;
        for(int y=0;y<a.Height;y++)for(int x=0;x<a.Width;x++)if(a.GetPixel(x,y)!=b.GetPixel(x,y))return false;
        return true;
    }
    static void RenderHeader(ArchType f,string path) {
        int height=Get<RoundedPanel>(f,"toolbar").Top;
        using(var full=new Bitmap(f.Width,f.Height))using(Graphics g=Graphics.FromImage(full)) { PaintTree(f,g,Point.Empty);using(var header=full.Clone(new Rectangle(0,0,f.Width,height),full.PixelFormat))header.Save(path); }
    }
    static void CheckHeader(ArchType f,string label) {
        var badge=Get<PictureBox>(f,"badge");var title=Get<Label>(f,"title");var toolbar=Get<RoundedPanel>(f,"toolbar");var reset=Get<RoundButton>(f,"reset");
        var focus=Get<RoundButton>(f,"focusButton");
        var settings=Get<RoundButton>(f,"settingsButton");
        var historyButton=Get<RoundButton>(f,"historyButton");
        var theme=Get<ModernSelect>(f,"theme");
        Check(badge.Width>36 && badge.Width==badge.Height && badge.Right<title.Left && title.Right<focus.Left && focus.Right<reset.Left && reset.Right<theme.Left && theme.Right<historyButton.Left && historyButton.Right<settings.Left && settings.Right<Get<RoundButton>(f,"fullscreenButton").Left && badge.Top>=0 && badge.Bottom<toolbar.Top,"logo, focus, history and settings fit header: "+label);
    }
    static void CheckLocalizationAndLessons(LanguageSpec[] languages,string renderRoot) {
        var required=UiText.All[0].Keys.OrderBy(x=>x).ToArray();
        Check(required.Length==98,"central UI dictionary has all 98 required strings");
        for(int i=0;i<16;i++) {
            var ui=UiText.All[i];var layout=KeyboardData.Layouts[i];
            Check(ui.Keys.OrderBy(x=>x).SequenceEqual(required) && ui.Keys.All(k=>!string.IsNullOrWhiteSpace(ui.T(k))),"complete localized strings: "+languages[i].Name);
            Check(layout.Keys.Count>=30 && layout.Keys.All(k=>new[]{"LP","LR","LM","LI","RI","RM","RR","RP"}.Contains(k.Finger)),"documented layout and finger data: "+layout.Name);
            foreach(var key in layout.Keys)for(int layer=0;layer<4;layer++) {
                string value=key.Values[layer];if(value.Length==0 || value.Contains('\uFFFF') || value.Any(char.IsControl))continue;
                var match=layout.Match(value);if(!layout.Ime && (match==null || !match.Key.Values.Contains(value)))throw new Exception("Missing physical mapping "+layout.Name+" "+value);
            }
            Check(true,"all direct layers round-trip without dead-key guesses: "+layout.Name);
            var lessons=Enumerable.Range(0,7).Select(level=>KeyboardData.Lesson(i,level,languages[i])).ToArray();
            Check(lessons.All(l=>l.Length>1 && l.All(LanguageData.IsLetterPractice)) && lessons.Select(l=>string.Join(" ",l)).Distinct().Count()==7,"seven distinct letter-only progressive lessons: "+languages[i].Name);
            using(var f=new ArchType()) {
                var lang=Get<ModernSelect>(f,"lang");lang.SelectedIndex=i;var keyboard=Get<KeyboardView>(f,"keyboard");var box=Get<TextBox>(f,"box");
                Check(f.Text=="ArchType | "+ui.T("Practice") && Get<RoundButton>(f,"reset").Text==ui.T("Reset") && Get<PillButton[]>(f,"modeButtons")[2].Text==ui.T("Beginner") && Get<ModernSelect>(f,"theme").Items[0].ToString()==ui.T("Gray"),"language changes app controls, caption and theme names: "+languages[i].Name);
                f.ClientSize=new Size(940,800);f.LayoutSurfaceAtScale(1);
                CheckHeader(f,"minimum / "+languages[i].Name);
                foreach(int practiceMode in new[]{0,1}) {
                    Select(f,"SelectMode",practiceMode);Click(Get<PillButton>(f,"numbersButton"));Click(Get<PillButton>(f,"functionButton"));
                    f.ClientSize=new Size(940,800);f.LayoutSurfaceAtScale(1);MenuFits(f,"localized extras minimum "+languages[i].Name+" / "+practiceMode);
                    f.ClientSize=new Size(1740,1260);f.LayoutSurfaceAtScale(1.5f);MenuFits(f,"localized extras 150% "+languages[i].Name+" / "+practiceMode);
                    Click(Get<PillButton>(f,"numbersButton"));Click(Get<PillButton>(f,"functionButton"));
                }
                Select(f,"SelectMode",2);var select=Get<ModernSelect>(f,"levelTarget");
                Check(select.Items.Count==7 && select.AccessibleName==ui.T("Level"),"all seven levels selectable: "+languages[i].Name);
                for(int level=0;level<7;level++) {
                    using(var list=select.CreateChoiceList()){list.HandleKey(Keys.Home);for(int n=0;n<level;n++)list.HandleKey(Keys.Down);list.HandleKey(Keys.Enter);}
                    Check(select.SelectedIndex==level && Get<Queue<string>>(f,"words").All(w=>lessons[level].Contains(w)) && Get<int>(f,"attempts")==0,"lesson selection regenerates correct content: "+languages[i].Name+" / "+(level+1));
                }
                select.SelectedIndex=0;string expected=Get<Queue<string>>(f,"words").Peek();box.Text="1 ";Check(Get<int>(f,"attempts")==0 && Get<Queue<string>>(f,"words").Peek()==expected && keyboard.HasError,"Beginner waits at error: "+languages[i].Name);
                box.Text=expected+" ";Check(Get<int>(f,"hits")==1,"Beginner correction counts once: "+languages[i].Name);
                string[] queued=Get<Queue<string>>(f,"words").ToArray();Get<ModernSelect>(f,"theme").SelectedIndex=2;
                Check(select.SelectedIndex==0 && queued.SequenceEqual(Get<Queue<string>>(f,"words")) && Get<int>(f,"hits")==1,"theme preserves lesson and progress: "+languages[i].Name);
                f.ClientSize=new Size(940,800);f.LayoutSurfaceAtScale(1);MenuFits(f,"localized Beginner minimum "+languages[i].Name);
                Check(keyboard.KeyHeight>=keyboard.Font.Height && !keyboard.TargetDescription.Contains("Â"),"full key glyph height and Unicode separator: "+languages[i].Name);
                Call(f,"ResetTest");keyboard.ClearFlash();
                if(new[]{15,5,2,1,12,14}.Contains(i)){Get<ModernSelect>(f,"theme").SelectedIndex=0;Render(f,Path.Combine(renderRoot,"beginner-"+i+"-small.png"));}
                f.Scale(new SizeF(1.5f,1.5f));f.ClientSize=new Size(1740,1260);f.LayoutSurfaceAtScale(1.5f);MenuFits(f,"localized Beginner 150% "+languages[i].Name);
                Check(keyboard.KeyHeight>=keyboard.Font.Height,"scaled font fits full keyboard key height: "+languages[i].Name);
                if(new[]{15,5,1}.Contains(i))RenderOpenList(f,select,Path.Combine(renderRoot,"levels-"+i+"-150.png"),true);
            }
        }
        Check(KeyboardData.Layouts[1].Match("水")==null && KeyboardData.Layouts[12].Match("ひ")==null,"native IME characters never assigned random physical keys");
        Check(KeyboardData.Layouts[14].At(37)=="ڪ" && KeyboardData.Layouts[14].Name=="Keyman MBSindhi","Sindhi uses documented dedicated layout, not incomplete Urdu mapping");
        Check(KeyboardData.Layouts[5].At(48)=="لا" && KeyboardData.Layouts[14].At(12)=="ڏ","Arabic ligature and Sindhi full top row retained");
        Check(KeyboardData.Layouts[4].Keys.First(k=>k.Scan==26).Values[0].StartsWith("\uFFFF") && KeyboardData.Layouts[11].Keys.First(k=>k.Scan==41).Values[0].StartsWith("\uFFFF") && (KeyboardData.Layouts[4].Match("^")==null || KeyboardData.Layouts[4].Match("^").Key.Scan!=26) && KeyboardData.Layouts[11].Match("^")==null,"dead accents are not advertised as direct standalone keystrokes");
        Check(KeyboardData.Layouts[3].At(39)=="ñ" && KeyboardData.Layouts[11].At(21)=="z" && KeyboardData.Layouts[4].At(16)=="a" && KeyboardData.Layouts[8].At(16)=="й","Spanish, QWERTZ, AZERTY and Cyrillic variant anchors");
        using(var f=new ArchType()) {
            Select(f,"SelectMode",2);Queue(f,"fj","f");Call(f,"ShowWords");var box=Get<TextBox>(f,"box");var keyboard=Get<KeyboardView>(f,"keyboard");
            box.Text="fx";Check(keyboard.Expected=="j" && keyboard.FingerCode=="RI" && keyboard.HasError,"error keeps correct next key and right index finger");
            box.Text="f";Check(keyboard.Expected=="j" && !keyboard.HasError,"backspace clears error without skipping expected key");
            box.Text="fj";Check(keyboard.Expected==" " && keyboard.FingerCode=="Thumb","completed token guides thumb to Space");
            Font original=keyboard.Font;using(var larger=new Font(original.FontFamily,original.Size*1.5f))try {
                f.ClientSize=new Size(1740,1260);f.LayoutSurfaceAtScale(1.5f);keyboard.Font=larger;Check(keyboard.KeyHeight>=keyboard.Font.Height,"150 percent font fits guide heading, keys and hands");
                Render(f,Path.Combine(renderRoot,"guide-large-font.png"));
            } finally {keyboard.Font=original;}
        }
    }
    static void CheckVideoFlow(string renderRoot) {
        foreach(int language in Enumerable.Range(0,16))foreach(int mode in new[]{0,1})using(var f=new ArchType(()=>0)) {
            Get<ModernSelect>(f,"lang").SelectedIndex=language;Select(f,"SelectMode",mode);Select(f,"SelectPreset",3);
            var target=Get<PracticeLabel>(f,"target");var box=Get<ImeTextBox>(f,"box");
            f.ClientSize=new Size(1160,840);f.LayoutSurfaceAtScale(1);
            var original=Placements(target).ToArray();var rows=original.GroupBy(p=>p.Bounds.Top).OrderBy(row=>row.Key).ToArray();
            int trigger=target.AdvanceAfterCount;Check(rows.Length==3 && trigger==rows.Take(2).Sum(row=>row.Count()),"video flow advances at entry to row three: "+language+" / "+mode);
            Check(box.AutoSize==false && box.Bounds==target.Bounds && LocallyVisible(box) && box.TabStop && f.Controls.GetChildIndex(target)<f.Controls.GetChildIndex(box),"native IME editor covered by exercise, no separate input row: "+language+" / "+mode);
            Render(f,Path.Combine(renderRoot,"video-"+language+"-mode"+mode+"-start.png"));
            bool fixedRows=true;
            for(int n=0;n<trigger;n++) {
                string current=Get<Queue<string>>(f,"words").Peek();var placed=Placements(target);
                box.Text=current.Substring(0,1);fixedRows&=ReferenceEquals(placed,Placements(target));box.Text=current+" ";
                var after=Placements(target);
                if(n<trigger-1)fixedRows&=after.Count==original.Length && after.Zip(original,(a,b)=>a.Word==b.Word && a.Bounds==b.Bounds).All(x=>x);
                if(n==rows[0].Count()-1)Render(f,Path.Combine(renderRoot,"video-"+language+"-mode"+mode+"-row2.png"));
            }
            var shifted=Placements(target);var shiftedRows=shifted.GroupBy(p=>p.Bounds.Top).OrderBy(row=>row.Key).ToArray();
            Check(fixedRows,"all word positions stay fixed through first two reading rows: "+language+" / "+mode);
            Check(shiftedRows.Length==3 && shiftedRows[0].Select(p=>p.Word).SequenceEqual(rows[1].Select(p=>p.Word)) && shiftedRows[1].Select(p=>p.Word).SequenceEqual(rows[2].Select(p=>p.Word)),"third-row entry retains old rows two/three and adds new bottom row: "+language+" / "+mode+" before="+string.Join(" / ",rows.Select(row=>string.Join(" ",row.Select(p=>p.Word))))+" after="+string.Join(" / ",shiftedRows.Select(row=>string.Join(" ",row.Select(p=>p.Word)))));
            Check(Get<int>(f,"attempts")==trigger && Get<int>(f,"hits")==trigger && Get<Queue<string>>(f,"words").Peek()==target.Words[0],"video paging leaves scoring and actual target order intact: "+language+" / "+mode);
            Render(f,Path.Combine(renderRoot,"video-"+language+"-mode"+mode+"-shift.png"));

        }
        using(var f=new ArchType(()=>0)) {
            Get<ModernSelect>(f,"lang").SelectedIndex=1;var target=Get<PracticeLabel>(f,"target");var box=Get<ImeTextBox>(f,"box");
            Queue(f,"水","家","书","天","夜","花");Call(f,"ShowWords");Placements(target);Ime(box,0x10D);box.SetCompositionPreview("shui");box.Text="水 ";
            Check(box.IsComposing && target.CompositionText=="shui" && Get<int>(f,"attempts")==0,"inline IME preedit is visible without counting candidate Space");
            var caret=box.CompositionAnchor();Check(caret.Left>=0 && caret.Right<=target.Width && caret.Bottom<=target.Height,"IME candidate anchor remains at word-block caret");
            Render(f,Path.Combine(renderRoot,"video-ime-preedit.png"));Ime(box,0x10E);Call(f,"CommitComposition");
            Check(!box.IsComposing && target.CompositionText=="" && box.Text=="水" && Get<int>(f,"attempts")==0,"IME commit clears inline preedit and requires separate delimiter");
            box.Text+=" ";Check(Get<int>(f,"hits")==1,"inline editor still accepts committed Unicode and separate Space");
        }
    }
    static void CheckAllInlineLanguages(string renderRoot) {
        var languages=(LanguageSpec[])typeof(ArchType).GetField("Languages",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
        foreach(int language in Enumerable.Range(0,16))using(var f=new ArchType(()=>0)) {
            var select=Get<ModernSelect>(f,"lang");select.SelectedIndex=language;
            var target=Get<PracticeLabel>(f,"target");var box=Get<ImeTextBox>(f,"box");string word=languages[language].Words[0];
            Queue(f,languages[language].Words.Take(6).ToArray());Call(f,"ShowWords");var before=Placements(target);
            box.Text=word.Normalize(NormalizationForm.FormD);
            Check(box.Text==word.Normalize(NormalizationForm.FormC) && target.Input==box.Text && ReferenceEquals(before,Placements(target)),"inline normalized Unicode and stable layout: "+languages[language].Name);
            Check(box.AccessibilityObject.Value==box.Text && box.TabStop && box.Bounds==target.Bounds,"native accessible input value retained without lower row: "+languages[language].Name);
            box.Text+=" ";Check(Get<int>(f,"hits")==1 && Get<int>(f,"units")==LanguageData.Units(word)+1,"inline correct scoring: "+languages[language].Name);
            box.Text="zzwrong";Check(Get<KeyboardView>(f,"keyboard").HasError,"inline wrong feedback: "+languages[language].Name);box.Text+=" ";
            Check(Get<int>(f,"attempts")==2 && Get<int>(f,"hits")==1,"inline wrong word counted once: "+languages[language].Name);
            Call(f,"ResetTest");Queue(f,languages[language].Words.Take(6).ToArray());Call(f,"ShowWords");Placements(target);
            Ime(box,0x10D);box.SetCompositionPreview(word);box.Text=word+" ";
            Check(box.IsComposing && target.CompositionText==word && Get<int>(f,"attempts")==0,"composition Space guarded in every script: "+languages[language].Name);
            var caret=box.CompositionAnchor();Check(caret.Left>=0 && caret.Right<=target.Width && caret.Top>=0 && caret.Bottom<=target.Height,"composition anchor bounds: "+languages[language].Name);
            Render(f,Path.Combine(renderRoot,"audit-composition-"+language+".png"));
            Call(f,"ResetTest");Check(!box.IsComposing && target.CompositionText=="" && box.Text=="" && !Get<Stopwatch>(f,"watch").IsRunning,"restart cancels old composition and preedit: "+languages[language].Name);
            Ime(box,0x10D);box.SetCompositionPreview(word);select.SelectedIndex=(language+1)%16;
            Check(!box.IsComposing && target.CompositionText=="" && box.Text=="" && Get<int>(f,"attempts")==0,"language switch cancels previous script composition: "+languages[language].Name);
            Ime(box,0x10D);box.SetCompositionPreview(word);Call(f,"Finish");
            Check(!box.IsComposing && target.CompositionText=="" && Get<int>(f,"attempts")==0 && !box.Enabled,"finish cancels uncommitted text without scoring it: "+languages[language].Name);
        }
        foreach(int language in new[]{1,12})using(var f=new ArchType(()=>0)) {
            Get<ModernSelect>(f,"lang").SelectedIndex=language;var box=Get<ImeTextBox>(f,"box");int commits=0;box.CompositionCommitted+=(s,e)=>commits++;
            Ime(box,0x10D);box.SetCompositionPreview("old");Ime(box,0x10E);Call(f,"ResetTest");Ime(box,0x10E);Application.DoEvents();
            Check(commits==0 && box.Text=="" && Get<int>(f,"attempts")==0,"late or queued IME end cannot commit into restarted test: "+language);
            string word=Get<Queue<string>>(f,"words").Peek();Ime(box,0x10D);Ime(box,0x10E);Ime(box,0x10D);box.Text=word+" ";Application.DoEvents();
            bool waiting=commits==0 && box.IsComposing && Get<int>(f,"attempts")==0;Ime(box,0x10E);Application.DoEvents();
            Check(waiting && commits==1 && box.Text==word && Get<int>(f,"attempts")==0,"previous IME callback cannot interrupt new composition: "+language);
        }
    }
    static void CheckPracticeSettings(string renderRoot) {
        string path=Path.GetTempFileName();
        try {
            string[] queue;
            using(var f=new ArchType(()=>4,path)) {
                var keyboard=Get<KeyboardView>(f,"keyboard");
                var target=Get<PracticeLabel>(f,"target");
                var box=Get<ImeTextBox>(f,"box");
                var accuracy=Get<Label>(f,"accuracy");
                var speed=Get<Label>(f,"speed");
                var timer=Get<Label>(f,"clock");
                var elapsedLabel=Get<Label>(f,"elapsedLabel");
                var settingsButton=Get<RoundButton>(f,"settingsButton");
                var preferences=Get<PracticeSettings>(f,"preferences");
                Check(LocallyVisible(settingsButton) && settingsButton.AccessibleName==UiText.All[15].T("Preferences"),"settings entry point is visible and localized");
                Check(LocallyVisible(keyboard) && LocallyVisible(accuracy) && LocallyVisible(speed) && LocallyVisible(timer) && preferences.FontSize==27,"empty configuration preserves established defaults");
                f.ClientSize=new Size(940,800);f.LayoutSurfaceAtScale(1);
                Placements(target);float normalFont=target.RenderPointSize;
                box.Text=Get<Queue<string>>(f,"words").Peek()+" ";
                string typed=Get<Queue<string>>(f,"words").Peek().Substring(0,2);
                box.Text=typed;box.SelectionStart=1;
                queue=Get<Queue<string>>(f,"words").ToArray();
                using(var dialog=new PracticeSettingsDialog(UiText.All[15],preferences,f.Font,f.BackColor,f.ForeColor,Get<RoundedPanel>(f,"toolbar").BackColor,Get<Color>(f,"accent"),false)) {
                    using(var bitmap=new Bitmap(dialog.Width,dialog.Height))using(var graphics=Graphics.FromImage(bitmap)) {
                        dialog.DrawToBitmap(bitmap,new Rectangle(Point.Empty,dialog.Size));
                        Point client=dialog.PointToScreen(Point.Empty);
                        client.Offset(-dialog.Left,-dialog.Top);
                        foreach(Control control in dialog.Controls.Cast<Control>().Reverse())
                            PaintTree(control,graphics,new Point(client.X+control.Left,client.Y+control.Top));
                        bitmap.Save(Path.Combine(renderRoot,"practice-settings.png"));
                    }
                    var size=Get<ModernSelect>(dialog,"textSize");
                    using(var list=size.CreateChoiceList()) {list.HandleKey(Keys.End);list.HandleKey(Keys.Enter);}
                    Get<CheckBox>(dialog,"keyboard").Checked=false;
                    Get<CheckBox>(dialog,"speed").Checked=false;
                    Get<CheckBox>(dialog,"accuracy").Checked=false;
                    Check(target.Font.Size==27 && LocallyVisible(keyboard) && PracticeSettings.Load(path).FontSize==27,"a draft neither changes the current test nor writes preferences");
                    Check(f.ApplySettings(dialog.Selection),"settings save successfully to an isolated file");
                }
                var placed=Placements(target);
                Check(target.RenderPointSize>normalFont && placed.Select(p=>p.Bounds.Top).Distinct().Count()==3 && placed.All(p=>p.Bounds.Bottom<=target.Height),"large text is visibly larger and retains all three lines at minimum size");
                Check(!LocallyVisible(keyboard) && !LocallyVisible(speed) && !LocallyVisible(accuracy) && LocallyVisible(timer) && LocallyVisible(elapsedLabel),"keyboard, WPM and accuracy can be hidden while duration stays visible");
                Check(typed==box.Text && box.SelectionStart==1 && queue.SequenceEqual(Get<Queue<string>>(f,"words")) && Get<int>(f,"hits")==1 && Get<Stopwatch>(f,"watch").IsRunning,"appearance changes preserve input, cursor, words, score and clock");
                f.EnterFullscreen(Screen.FromControl(f).Bounds);
                var handler=typeof(ArchType).GetMethod("ProcessCmdKey",flags);
                var message=Message.Create(f.Handle,0,IntPtr.Zero,IntPtr.Zero);
                handler.Invoke(f,new object[]{message,Keys.F8});
                f.ExitFullscreen();
                handler.Invoke(f,new object[]{message,Keys.Escape});
                Check(!LocallyVisible(keyboard) && !LocallyVisible(speed) && LocallyVisible(timer),"exiting focus restores the user's visibility preferences");
                var version=Get<PracticeSettings>(f,"preferences").Copy();
                version.ShowTimer=false;version.ShowSpeed=true;
                Check(f.ApplySettings(version) && !LocallyVisible(timer) && !LocallyVisible(elapsedLabel) && LocallyVisible(speed) && !LocallyVisible(accuracy),"duration can be hidden independently of WPM");
                Get<ModernSelect>(f,"theme").SelectedIndex=2;
                Get<ModernSelect>(f,"lang").SelectedIndex=0;
                Render(f,Path.Combine(renderRoot,"practice-settings-applied.png"));
            }
            using(var f=new ArchType(preferenceFile:path)) {
                Check(Get<PracticeLabel>(f,"target").Font.Size==31 && Get<ModernSelect>(f,"lang").SelectedIndex==0 && Get<ModernSelect>(f,"theme").SelectedIndex==2,"a fresh window restores saved text size, language and theme");
                Check(!LocallyVisible(Get<KeyboardView>(f,"keyboard")) && !LocallyVisible(Get<Label>(f,"clock")) && LocallyVisible(Get<Label>(f,"speed")) && !LocallyVisible(Get<Label>(f,"accuracy")),"a fresh window restores each saved visibility option");
            }
            using(var f=new ArchType()) {
                f.ClientSize=new Size(940,800);f.LayoutSurfaceAtScale(1);
                var keyboard=Get<KeyboardView>(f,"keyboard");
                var size=Get<PracticeSettings>(f,"preferences").Copy();
                size.FontSize=31;f.ApplySettings(size);
                Check(LocallyVisible(keyboard) && keyboard.KeyHeight>=keyboard.Font.Height && keyboard.Bottom<Get<Label>(f,"footer").Top,"large text leaves the keyboard readable at minimum window size: keys "+keyboard.KeyHeight+" / "+keyboard.Font.Height+", keyboard "+keyboard.Bounds+", footer "+Get<Label>(f,"footer").Top+", client "+f.ClientSize);
                size.FontSize=20;f.ApplySettings(size);
                var target=Get<PracticeLabel>(f,"target");
                Check(Placements(target).Select(p=>p.Bounds.Top).Distinct().Count()==3 && target.RenderPointSize==20,"small text still shows a complete three-line exercise");
            }
            File.WriteAllText(path,"fontSize=900\nlanguage=-1\ntheme=99\nkeyboard=broken\naccuracy=0\nfutureKey=100\n");
            var recovered=PracticeSettings.Load(path);
            Check(recovered.FontSize==27 && recovered.Language==15 && recovered.Theme==0 && recovered.ShowKeyboard && !recovered.ShowAccuracy,"invalid preference values fall back without losing other valid entries");
        } finally { File.Delete(path); }
    }
    static void CheckCenteredPractice(LanguageSpec[] languages,string renderRoot) {
        foreach(int language in new[]{15,5,1})using(var f=new ArchType()) {
            Get<ModernSelect>(f,"lang").SelectedIndex=language;
            var target=Get<PracticeLabel>(f,"target");var spec=languages[language];
            foreach(int mode in new[]{0,1,2}) {
                Select(f,"SelectMode",mode);
                foreach(int variant in new[]{0,1,2,3}) {
                    f.ClientSize=variant==0?new Size(1160,840):variant==3?new Size(1740,1260):new Size(940,800);f.LayoutSurfaceAtScale(variant==3?1.5f:1);
                    string[] sample=variant==1?new[]{spec.Words[0]}:variant==0?spec.Words.Take(6).ToArray():Enumerable.Range(0,12).Select(i=>spec.Words.OrderByDescending(w=>w.Length).ElementAt(i%spec.Words.Length)).ToArray();
                    Queue(f,sample);Call(f,"ShowWords");Call(f,"ColorTarget");Font original=target.Font;
                    using(var scaledFont=new Font(original.FontFamily,original.Size*(variant==3?1.5f:1)))try {
                        target.Font=scaledFont;
                        using(var bitmap=new Bitmap(target.Width,target.Height))using(var graphics=Graphics.FromImage(bitmap)) {
                            var positions=target.NativePlacements(graphics);
                            Check(positions.Count>0 && (target.Flow?positions.GroupBy(p=>p.Bounds.Top).All(row=>spec.Rtl?row.Max(p=>p.Bounds.Right)==positions.Max(p=>p.Bounds.Right):row.Min(p=>p.Bounds.Left)==positions.Min(p=>p.Bounds.Left)):positions.GroupBy(p=>p.Bounds.Top).All(row=>Math.Abs(row.Min(p=>p.Bounds.Left)+row.Max(p=>p.Bounds.Right)-target.Width)<=1)) && positions.All(p=>p.Bounds.Left>=target.NativeInset && p.Bounds.Right<=target.Width-target.NativeInset && p.Bounds.Bottom+2<=target.Height),"whole practice rows centered and glyph bounds: language "+language+" mode "+mode+" variant "+variant);
                            Check(positions.GroupBy(p=>p.Bounds.Top).All(row=>row.Zip(row.Skip(1),(a,b)=>spec.Rtl?a.Bounds.Left>b.Bounds.Left:a.Bounds.Left<b.Bounds.Left).All(x=>x)),"center preserves word direction: "+language+" / "+mode+" / "+variant);
                            target.Input=sample[0].Substring(0,1);Check(ReferenceEquals(positions,target.NativePlacements(graphics)),"typing reuses stable centered layout: "+language+" / "+mode+" / "+variant);
                        }
                        Render(f,Path.Combine(renderRoot,"center-"+language+"-mode"+mode+"-"+new[]{"normal","small","long","150"}[variant]+".png"));
                    }finally {target.Font=original;target.Input="";}
                }
            }
        }
    }
    static List<PracticeLabel.WordPlacement> Placements(PracticeLabel target) {using(var bitmap=new Bitmap(target.Width,target.Height))using(var graphics=Graphics.FromImage(bitmap))return target.NativePlacements(graphics);}
    static string Unpunctuated(string token) { return token.TrimEnd('،','.',',','!','?','؟','、','。','！','？','।'); }
    static void CheckSixAndWindow(string renderRoot) {
        foreach(int language in Enumerable.Range(0,16))using(var f=new ArchType()) {
            Get<ModernSelect>(f,"lang").SelectedIndex=language;var target=Get<PracticeLabel>(f,"target");
            f.ClientSize=new Size(940,800);f.LayoutSurfaceAtScale(1);Select(f,"SelectMode",2);bool lessonsFit=true;
            for(int level=0;level<7;level++){Get<ModernSelect>(f,"levelTarget").SelectedIndex=level;var layout=Placements(target);lessonsFit&=layout.Count>=6 && target.RenderPointSize>=18 && layout.Select(p=>p.Word).SequenceEqual(target.History.Concat(target.Words));}
            Check(lessonsFit,"six genuine readable Beginner units in all seven levels, minimum window: "+language);
        }
        foreach(int language in new[]{15,0,5,1,14})foreach(int mode in new[]{0,1,2})using(var f=new ArchType()) {
            Get<ModernSelect>(f,"lang").SelectedIndex=language;Select(f,"SelectMode",mode);if(mode==1)Select(f,"SelectPreset",3);
            var target=Get<PracticeLabel>(f,"target");var box=Get<TextBox>(f,"box");
            if(mode==2)Get<ModernSelect>(f,"levelTarget").SelectedIndex=6;
            foreach(int size in new[]{0,1,2}) {
                f.ClientSize=size==0?new Size(1160,840):size==1?new Size(940,800):new Size(1740,1260);f.LayoutSurfaceAtScale(size==2?1.5f:1);
                var layout=Placements(target);
                Check(layout.Count>=6 && layout.All(p=>p.Bounds.Left>=target.NativeInset && p.Bounds.Right<=target.Width-target.NativeInset && p.Bounds.Bottom+2<=target.Height) && (mode==2 || layout.Select(p=>p.Bounds.Top).Distinct().Count()==3 && layout.Select(p=>Unpunctuated(p.Word)).Distinct(StringComparer.OrdinalIgnoreCase).Count()==layout.Count),"six visible / three distinct reading rows in normal mode: "+language+" mode "+mode+" size "+size);
                Check(mode==2 || (box.Bounds==target.Bounds && f.Controls.GetChildIndex(target)<f.Controls.GetChildIndex(box)),"input shares normal reading block gutters: "+language+" / "+mode+" / "+size);
                string current=Get<Queue<string>>(f,"words").Peek();box.Text=current.Substring(0,1);Check(ReferenceEquals(layout,Placements(target)),"character entry leaves six-word window fixed: "+language+" / "+mode+" / "+size);box.Text="";
                Render(f,Path.Combine(renderRoot,"six-"+language+"-mode"+mode+"-"+new[]{"normal","small","150"}[size]+".png"));
            }
            if(mode!=2) {
                var layout=Placements(target);int firstLine=target.AdvanceAfterCount;var before=layout.Select(p=>p.Word).ToArray();box.Text=Get<Queue<string>>(f,"words").Peek()+" ";var next=Placements(target);
                Check(next.Select(p=>p.Word).SequenceEqual(before) && target.History.Length==1,"completed word stays in reading row until line boundary: "+language+" / "+mode);
                for(int n=1;n<firstLine;n++){box.Text=Get<Queue<string>>(f,"words").Peek()+" ";Placements(target);}
                Check(target.History.Length>0 && Placements(target).Any(p=>p.Index==target.History.Length) && !Placements(target).Select(p=>p.Word).SequenceEqual(before),"third-row entry advances one whole row: "+language+" / "+mode);
            }
        }
        double seconds=0;using(var f=new ArchType(()=>seconds)) {
            Select(f,"SelectMode",1);Select(f,"SelectPreset",0);var target=Get<PracticeLabel>(f,"target");var box=Get<TextBox>(f,"box");var all=Get<Queue<string>>(f,"words").ToArray();
            for(int n=0;n<10;n++) {Placements(target);seconds=n+1;box.Text=Get<Queue<string>>(f,"words").Peek()+" ";
                var layout=Placements(target);Check(layout.Count>=6 && layout.Select(p=>p.Bounds.Top).Distinct().Count()==3 && layout.Select(p=>p.Word).Distinct().Count()==layout.Count && target.History.Concat(target.Words).All(all.Contains) && Get<int>(f,"attempts")==n+1 && Get<Queue<string>>(f,"words").Count==9-n,"finite goal keeps three unique rows without adding scored targets: "+(n+1));
                if(n==8)Render(f,Path.Combine(renderRoot,"six-words-last-target.png"));
            }
            Check(!box.Enabled && target.Words.Length==0 && target.History.Length==6 && Get<int>(f,"hits")==10 && Get<double>(f,"finalDuration")==10,"finished finite test shows only six genuine completed units");
            Check(target.Finished && Get<KeyboardView>(f,"keyboard").Finished && Get<KeyboardView>(f,"keyboard").Expected=="","finished view clears next-key instruction and active caret");
            Render(f,Path.Combine(renderRoot,"six-words-finished.png"));
        }
        using(var f=new ArchType()) {
            var box=Get<TextBox>(f,"box");box.Text=Get<Queue<string>>(f,"words").Peek()+" ";string typed=Get<Queue<string>>(f,"words").Peek().Substring(0,1);box.Text=typed;var before=Get<Queue<string>>(f,"words").ToArray();int hits=Get<int>(f,"hits");Rectangle saved=new Rectangle(120,80,940,800);f.StartPosition=FormStartPosition.Manual;f.Bounds=saved;Size min=f.MinimumSize;
            Render(f,Path.Combine(renderRoot,"normal-typing.png"));
            foreach(var area in new[]{Screen.FromControl(f).Bounds}) {
                f.EnterFullscreen(area);Check(f.Bounds==area && f.Region==null && f.ResizeHit(new Point(1,1))==1 && Get<RoundButton>(f,"fullscreenButton").AccessibleName.Contains(UiText.All[15].T("Restore")),"fullscreen uses complete monitor bounds: "+area+" actual="+f.Bounds+" region="+(f.Region==null)+" hit="+f.ResizeHit(new Point(1,1))+" name="+Get<RoundButton>(f,"fullscreenButton").AccessibleName);
                Check(before.SequenceEqual(Get<Queue<string>>(f,"words")) && box.Text==typed && Get<int>(f,"hits")==hits && Get<Stopwatch>(f,"watch").IsRunning,"fullscreen preserves active test: "+area);
                Check(!f.Visible && !Get<NotifyIcon>(f,"tray").Visible,"native fullscreen verification stays hidden; no desktop or tray activation");
                MenuFits(f,"fullscreen "+area);Check(f.Controls.Cast<Control>().All(c=>c.Right<=f.ClientSize.Width+2 && c.Bottom<=f.ClientSize.Height+2),"fullscreen controls fit: "+area);
                Render(f,Path.Combine(renderRoot,"fullscreen-normal.png"));
                f.WindowState=FormWindowState.Minimized;Call(f,"RestoreWindowState");Check(f.WindowState==FormWindowState.Normal && f.Bounds==area && Get<bool>(f,"fullscreen"),"tray restore state preserves fullscreen without invoking Show: "+area);
                f.ExitFullscreen();Check(f.Bounds==saved && f.MinimumSize==min && f.Region!=null,"fullscreen restores previous bounds and rounded window: "+area+" actual="+f.Bounds+" min="+f.MinimumSize+" savedMin="+min+" region="+(f.Region!=null));
            }
            Check(f.ResizeHit(new Point(1,1))==13 && f.ResizeHit(new Point(f.Width-2,1))==14 && f.ResizeHit(new Point(1,f.Height-2))==16 && f.ResizeHit(new Point(f.Width-2,f.Height-2))==17 && f.ResizeHit(new Point(1,f.Height/2))==10 && f.ResizeHit(new Point(f.Width/2,1))==12 && f.ResizeHit(new Point(f.Width/2,f.Height/2))==1,"all resize corners/edges and interior hit codes");
            object[] args={Message.Create(IntPtr.Zero,0,IntPtr.Zero,IntPtr.Zero),Keys.F11};typeof(ArchType).GetMethod("ProcessCmdKey",flags).Invoke(f,args);Check(Get<bool>(f,"fullscreen"),"F11 enters fullscreen through key handler");args[1]=Keys.Escape;typeof(ArchType).GetMethod("ProcessCmdKey",flags).Invoke(f,args);Check(!Get<bool>(f,"fullscreen") && f.Bounds==saved,"Escape exits fullscreen through key handler");
            f.EnterFullscreen(Screen.FromControl(f).Bounds);Ime((ImeTextBox)box,0x10D);typeof(ArchType).GetMethod("ProcessCmdKey",flags).Invoke(f,args);Check(Get<bool>(f,"fullscreen"),"IME composition Escape is not stolen by fullscreen");Ime((ImeTextBox)box,0x10E);f.ExitFullscreen();
        }
        using(var f=new ArchType()) {
            var box=Get<TextBox>(f,"box");var target=Get<PracticeLabel>(f,"target");
            var queued=Get<Queue<string>>(f,"words").Take(12).ToArray();box.Text=string.Join(" ",queued)+" ";
            Check(Placements(target).Any(p=>p.Index==target.History.Length),"large committed paste leaves active word visible before first paint");
            target.Size=new Size(500,200);Check(Placements(target).Any(p=>p.Index==target.History.Length) && Placements(target).Count>=6,"narrow reflow keeps active target in visible three-row window");
        }
    }
    static void CheckKeyboardAndFocus(string renderRoot) {
        double now=0;
        using(var f=new ArchType(()=>now)) {
            f.StartPosition=FormStartPosition.Manual;
            var handle=f.Handle;
            var original=f.Bounds;
            var keyboard=Get<KeyboardView>(f,"keyboard");
            var box=Get<ImeTextBox>(f,"box");
            var target=Get<PracticeLabel>(f,"target");
            var button=Get<RoundButton>(f,"focusButton");
            var keyHandler=typeof(ArchType).GetMethod("ProcessCmdKey",flags);
            Action<Keys> press=key=>keyHandler.Invoke(f,new object[]{Message.Create(handle,0,IntPtr.Zero,IntPtr.Zero),key});
            Check(LocallyVisible(button) && button.Text==UiText.All[15].T("FocusMode"),"windowed mode shows the localized focus button");
            foreach(int mode in new[]{0,1,2}) {
                now=0;
                Select(f,"SelectMode",mode);
                Check(keyboard.Height<=f.ClientSize.Height/3,"windowed keyboard respects one-third height: "+mode);
                box.Text=Get<Queue<string>>(f,"words").Peek()+" ";
                string word=Get<Queue<string>>(f,"words").Peek();
                box.Text=word.Substring(0,1);
                int hits=Get<int>(f,"hits");
                string[] queue=Get<Queue<string>>(f,"words").ToArray();
                if(mode==0) {
                    Render(f,Path.Combine(renderRoot,"windowed-focus-button.png"));
                    Click(button);
                } else press(Keys.F8);
                var windowedVisible=f.Controls.Cast<Control>().Where(LocallyVisible).ToArray();
                Check(windowedVisible.Length==2 && windowedVisible.Contains(target) && windowedVisible.Contains(box) && f.Bounds==original && !Get<bool>(f,"fullscreen"),"windowed focus isolates the practice without resizing: "+mode);
                if(mode==0)Render(f,Path.Combine(renderRoot,"focus-mode-windowed.png"));
                press(Keys.Escape);
                Check(!Get<bool>(f,"focusMode") && LocallyVisible(button) && f.Bounds==original && box.Text==word.Substring(0,1) && Get<int>(f,"hits")==hits && queue.SequenceEqual(Get<Queue<string>>(f,"words")) && Get<Stopwatch>(f,"watch").IsRunning,"windowed Escape restores controls without disturbing the active test: "+mode);
                f.EnterFullscreen(Screen.FromControl(f).Bounds);
                Check(keyboard.Height<=f.ClientSize.Height/3 && Math.Abs(keyboard.Left-(f.ClientSize.Width-keyboard.Right))<=1 && keyboard.Top>box.Bottom,"fullscreen keyboard stays compact, centered and below the text: "+mode);
                Check(LocallyVisible(button) && button.Text==UiText.All[15].T("FocusMode") && button.Right<Get<RoundButton>(f,"reset").Left,"fullscreen shows a localized focus button: "+mode);
                if(mode==0)Render(f,Path.Combine(renderRoot,"compact-keyboard-fullscreen.png"));

                Click(button);
                var visible=f.Controls.Cast<Control>().Where(LocallyVisible).ToArray();
                Check(visible.Length==2 && visible.Contains(target) && visible.Contains(box),"only practice words and text entry are visible in focus mode: "+mode);
                Check(Math.Abs(target.Top+target.Bottom-f.ClientSize.Height)<=1 && box.Bounds==target.Bounds && Placements(target).Count>=6,"focus mode centers the complete practice block: "+mode);
                Check(box.Text==word.Substring(0,1) && queue.SequenceEqual(Get<Queue<string>>(f,"words")) && Get<int>(f,"hits")==hits && Get<Stopwatch>(f,"watch").IsRunning,"entering focus keeps input, words, score and clock: "+mode);
                if(mode==0)Render(f,Path.Combine(renderRoot,"focus-mode.png"));
                if(mode==2) {
                    Check(box.Bounds==target.Bounds && f.Controls.GetChildIndex(target)<f.Controls.GetChildIndex(box),"Beginner focus keeps text entry close to the centered exercise");
                    Render(f,Path.Combine(renderRoot,"focus-mode-beginner.png"));
                }

                now=2;
                box.Text=word+" ";
                Check(Get<int>(f,"hits")==hits+1,"writing and scoring continue in focus mode: "+mode);
                Ime(box,0x10D);
                press(Keys.Escape);
                press(Keys.F8);
                Check(Get<bool>(f,"focusMode"),"focus shortcuts respect an active IME composition: "+mode);
                Ime(box,0x10E);
                press(Keys.Escape);
                Check(!Get<bool>(f,"focusMode") && Get<bool>(f,"fullscreen") && LocallyVisible(keyboard) && LocallyVisible(button) && Get<int>(f,"hits")==hits+1,"Escape exits only focus mode and restores the fullscreen controls: "+mode);
                press(Keys.F8);
                Check(Get<bool>(f,"focusMode"),"F8 opens focus mode in fullscreen: "+mode);
                if(mode==0) {
                    now=30;
                    Call(f,"TickTest");
                    Check(!box.Enabled && LocallyVisible(Get<RunChart>(f,"runChart")) && Get<bool>(f,"fullscreen"),"finished focus test automatically shows the chart in fullscreen");
                    Call(f,"ResetTest");
                    Check(Get<bool>(f,"focusMode") && !LocallyVisible(Get<RunChart>(f,"runChart")) && !LocallyVisible(keyboard),"another test immediately returns to focus writing");
                }
                press(Keys.F11);
                Check(Get<bool>(f,"focusMode") && !Get<bool>(f,"fullscreen") && f.Bounds==original && !LocallyVisible(button) && !LocallyVisible(keyboard),"F11 restores the original window without leaving focus mode: "+mode);
                press(Keys.F8);
                Check(!Get<bool>(f,"focusMode") && LocallyVisible(button) && LocallyVisible(keyboard),"F8 closes windowed focus and restores controls: "+mode);
            }
        }
    }
    static void CheckMistakeReview(string renderRoot) {
        double now=0;
        using(var f=new ArchType(()=>now)) {
            var box=Get<TextBox>(f,"box");
            var list=Get<TextBox>(f,"mistakesList");
            var button=Get<RoundButton>(f,"retryButton");
            var words=Get<Queue<string>>(f,"words");
            var expected=new[]{"kalem.","kitap","güneş"};
            Check(!LocallyVisible(button) && !LocallyVisible(list),"retry action is hidden before there are results");
            Queue(f,"kalem.","defter","kalem","kitap","pencere","güneş","rüzgar");
            box.Text="kale. defter kale kitapx pencere günes ";
            box.Text="ru";
            now=30;Call(f,"TickTest");
            Check(Get<List<string>>(f,"missedWords").SequenceEqual(expected) && LocallyVisible(list) && LocallyVisible(button) && !LocallyVisible(box),"results show distinct submitted mistakes, excluding unfinished input");
            Check(list.Text==string.Join("   ·   ",expected) && Get<Label>(f,"score").Text.Contains("2/6"),"results show original score and the expected word forms");
            f.ClientSize=new Size(940,800);f.LayoutSurfaceAtScale(1);
            Check(Get<RunChart>(f,"runChart").Bottom<=Get<Label>(f,"mistakesHeading").Top && list.Bottom<=button.Top && button.Bottom<=f.ClientSize.Height && button.Right<=f.ClientSize.Width && list.ScrollBars==ScrollBars.None,"mistake list, action and chart fit the minimum window");
            Render(f,Path.Combine(renderRoot,"mistake-results.png"));
            Call(f,"ToggleFullscreen");
            var keyHandler=typeof(ArchType).GetMethod("ProcessCmdKey",flags);
            var message=Message.Create(f.Handle,0,IntPtr.Zero,IntPtr.Zero);
            keyHandler.Invoke(f,new object[]{message,Keys.F8});
            Check(LocallyVisible(button) && LocallyVisible(list) && LocallyVisible(Get<RunChart>(f,"runChart")),"completed rounds still show their chart and retry action in focus mode");
            keyHandler.Invoke(f,new object[]{message,Keys.Escape});
            Call(f,"ExitFullscreen");
            Check(LocallyVisible(button) && LocallyVisible(list),"leaving focus restores the same completed result in the original window");

            now=0;Click(button);
            Check(words.SequenceEqual(expected) && Get<int>(f,"attempts")==0 && box.Enabled && !LocallyVisible(button) && !LocallyVisible(Get<ModernSelect>(f,"timeTarget")),"retry starts a separate test with only missed tokens");
            Check(Get<Label>(f,"settingsHint").Text.Contains(UiText.All[15].T("MistakePractice")),"retry identifies the special practice in the header");
            Render(f,Path.Combine(renderRoot,"mistake-practice.png"));
            box.Text="kalem.";
            now=120;Call(f,"TickTest");
            Check(box.Enabled && words.SequenceEqual(expected),"retry stays active past the old time preset");
            box.Text="kalem. yanlış güneş ";
            Check(Get<int>(f,"attempts")==3 && Get<int>(f,"hits")==2 && words.Count==0 && !box.Enabled && list.Text=="kitap","retry finishes exactly at its target and keeps only remaining mistakes");
            now=0;Click(button);
            Check(words.SequenceEqual(new[]{"kitap"}),"another retry can contain just one real target");
            now=2;box.Text="kitap ";
            Check(!LocallyVisible(button) && !LocallyVisible(list) && Get<int>(f,"hits")==1,"perfect retry hides the empty retry action");
            Select(f,"SelectMode",0);
            Check(Get<string[]>(f,"reviewWords")==null && Get<ModernSelect>(f,"timeTarget").SelectedIndex==1 && box.Enabled && words.Count==96,"selecting the original mode restores the regular timed test");

            now=0;Select(f,"SelectMode",2);Queue(f,"fj","jf");box.Text="jj ";
            Check(Get<int>(f,"attempts")==0 && words.Peek()=="fj","beginner still waits for a correction after a missed word");
            box.Text="fj ";now=30;Call(f,"TickTest");
            Check(list.Text=="fj" && Get<int>(f,"hits")==1 && LocallyVisible(button),"beginner reports attempted misses without changing score rules");
            now=0;Click(button);box.Text="jj ";
            Check(box.Enabled && words.Peek()=="fj" && Get<int>(f,"attempts")==0,"beginner's correction rule also applies during retry");
            box.Text="fj ";Check(!box.Enabled && Get<int>(f,"hits")==1 && !LocallyVisible(button),"correcting the last target completes beginner retry");

            now=0;Select(f,"SelectMode",1);Select(f,"SelectPreset",3);
            string[] longList=Enumerable.Range(100,100).Select(value=>value.ToString()).ToArray();
            Queue(f,longList);
            box.Text=string.Concat(Enumerable.Repeat("yanlış ",100));
            Check(Get<List<string>>(f,"missedWords").SequenceEqual(longList) && list.ScrollBars==ScrollBars.Vertical && button.Bottom<=f.ClientSize.Height,"long mistake lists keep every target in a scrollable result");
            Click(button);
            Check(words.SequenceEqual(longList) && Get<string[]>(f,"reviewWords").Length==100,"retry queue does not truncate a long result list");
        }
    }
    static RunResult SampleResult(int index,int goal,double net,bool review=false,int language=15,int mode=0) {
        return new RunResult {
            Id=Guid.NewGuid(),CompletedUtc=new DateTime(2026,11,24,8,0,0,DateTimeKind.Utc).AddMinutes(index),
            Language=language,Mode=mode,Goal=goal,HitCount=16,AttemptCount=18,Duration=30,Net=net,Raw=net+5,Review=review
        };
    }

    static void CheckRunResults(string renderRoot) {
        var timeline=new RunTimeline();timeline.Reset();
        timeline.RecordAttempt("sabah",true);timeline.Sample(1,6);
        timeline.RecordAttempt("yanlış",false);timeline.Sample(2,6);
        timeline.Sample(2,6,true);
        var samples=timeline.Snapshot();
        Check(samples.Length==3 && samples[1].Net==72 && samples[2].Net==36 && samples[2].Raw==78 && samples[2].Burst==84 && samples[2].Errors==1,"timeline measures net, raw, burst and errors with no duplicate final point");
        for(int second=3;second<=1500;second++){timeline.RecordAttempt("x",false);timeline.Sample(second,6);}
        timeline.Sample(1500,6,true);
        Check(timeline.Snapshot().Length<=720 && timeline.Snapshot().Sum(point=>point.Errors)==timeline.Errors,"long rounds keep bounded samples without dropping errors");
        timeline.Reset();timeline.Sample(0,0,true);
        Check(timeline.Snapshot().Length==1 && timeline.RawWpm(0)==0,"an immediate round has a zero-safe chart");

        string path=Path.GetTempFileName();
        try {
            double now=0;
            using(var f=new ArchType(()=>now,historyFile:path)) {
                var chart=Get<RunChart>(f,"runChart");
                var box=Get<TextBox>(f,"box");
                var words=Get<Queue<string>>(f,"words");
                Check(!LocallyVisible(chart) && LocallyVisible(Get<RoundButton>(f,"historyButton")),"history is available during practice and the chart waits for a result");
                for(int second=1;second<30;second++) {
                    now=second;
                    if(second%6!=0) {
                        string word=words.Peek();
                        box.Text=(second%7==0?"yanlis":word)+" ";
                    }
                    Call(f,"TickTest");
                }
                now=30;Call(f,"TickTest");Call(f,"Finish");
                var stored=new RunHistory(path);var completed=stored.Recent(false).Single();
                Check(LocallyVisible(chart) && completed.Duration==30 && completed.Raw>completed.Net && Get<RunSample[]>(chart,"samples").Sum(point=>point.Errors)==4,"finished test shows real chart data and saves a single history entry");
                Check(chart.AccessibleName.Contains(UiText.All[15].T("Wpm")) && chart.AccessibleName.Contains(UiText.All[15].T("Accuracy")),"chart exposes readable result totals");
                typeof(RunChart).GetMethod("OnMouseMove",flags).Invoke(chart,new object[]{new MouseEventArgs(MouseButtons.None,0,chart.Width/2,70,0)});
                Check(Get<int>(chart,"hover")>=0,"chart selects the nearest time point on hover");
                typeof(RunChart).GetMethod("OnMouseLeave",flags).Invoke(chart,new object[]{EventArgs.Empty});
                Render(f,Path.Combine(renderRoot,"result-chart.png"));

                now=0;Click(Get<RoundButton>(f,"retryButton"));
                string reviewText=string.Join(" ",words)+" ";box.Text=reviewText;
                stored=new RunHistory(path);
                Check(stored.Recent(true).Count()==1 && stored.Recent(false).Count()==1 && stored.Records.Count()==1 && LocallyVisible(chart),"retry rounds also show a chart and never enter normal records");
            }

            var history=new RunHistory(path);
            var staleReader=new RunHistory(path);
            const int baseMinute=120;
            RunResult best=SampleResult(baseMinute,60,90);
            Check(history.Add(best),"first result saved to local history");
            for(int i=1;i<=12;i++)if(!history.Add(SampleResult(baseMinute+i,60,45+i)))throw new Exception("Could not save test history.");
            staleReader.Add(SampleResult(baseMinute+13,25,55,false,15,1));
            staleReader.Add(SampleResult(baseMinute+14,60,66,false,0));
            staleReader.Add(SampleResult(baseMinute+15,3,555,true));
            File.AppendAllText(path,"\ninvalid\trow\n");
            var reopened=new RunHistory(path);
            Check(reopened.Recent(false).Count()==10 && !reopened.Recent(false).Any(value=>value.Id==best.Id) && reopened.Records.Any(value=>value.Id==best.Id),"older personal records survive beyond the latest ten tests");
            Check(reopened.Records.Any(value=>value.Mode==1 && value.Goal==25) && reopened.Records.Any(value=>value.Language==0) && reopened.Records.All(value=>!value.Review),"language, mode and preset have separate records across writes and reloads");
            Check(reopened.Recent(true).Any(value=>value.Net==555),"reviews remain visible in their own history");
            using(var dialog=new RunHistoryDialog(UiText.All[15],reopened,SystemFonts.MessageBoxFont,Color.FromArgb(48,50,53),Color.Gainsboro,Color.FromArgb(36,38,41),Color.FromArgb(248,204,56),false)) {
                var section=Get<ModernSelect>(dialog,"section");var table=Get<DataGridView>(dialog,"table");
                Check(table.Rows.Count==10,"history shows ten recent normal tests");
                section.SelectedIndex=1;Check(table.Rows.Count==reopened.Records.Count(),"records can be viewed in their own list");
                section.SelectedIndex=2;Check(table.Rows.Count==reopened.Recent(true).Count(),"review results can be viewed in their own list");
                section.SelectedIndex=0;
                using(var bitmap=new Bitmap(dialog.Width,dialog.Height))using(var graphics=Graphics.FromImage(bitmap)) {
                    dialog.DrawToBitmap(bitmap,new Rectangle(Point.Empty,dialog.Size));
                    Point origin=dialog.PointToScreen(Point.Empty);origin.Offset(-dialog.Left,-dialog.Top);
                    foreach(Control control in dialog.Controls.Cast<Control>().Reverse().Where(LocallyVisible))
                        PaintTree(control,graphics,new Point(origin.X+control.Left,origin.Y+control.Top));
                    bitmap.Save(Path.Combine(renderRoot,"run-history.png"));
                }
            }
        } finally { File.Delete(path); }
    }
    [STAThread] static void Main() {
        Application.EnableVisualStyles();
        Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"qa-renders"));
        double now = 0;
        using (var f = new ArchType(() => now)) {
            var box = Get<TextBox>(f,"box"); var lang = Get<ModernSelect>(f,"lang"); var theme = Get<ModernSelect>(f,"theme"); var watch = Get<Stopwatch>(f,"watch");
            var tray=Get<NotifyIcon>(f,"tray");bool trayDisposed=false;tray.Disposed+=(senderObject,eventArgs)=>trayDisposed=true;
            Check(tray.Text=="ArchType" && tray.Icon==Get<Icon>(f,"ownedTrayIcon") && f.Icon==Get<Icon>(f,"ownedIcon") && !tray.Visible,"real tray and Form icons bound; hidden test does not register shell icon");
            box.Text = "   "; Check(!watch.IsRunning && box.Text == "" && Get<int>(f,"attempts")==0,"leading spaces do not start timer");
            Check(f.Text.StartsWith("ArchType") && f.Icon != null && Get<Image>(f,"logo") != null,"name and embedded branding loaded");
            Check(f.FormBorderStyle==FormBorderStyle.None && f.Region!=null && !f.Region.IsVisible(0,0),"borderless window has rounded corners");
            Check(Get<KeyboardView>(f,"keyboard").Rows.SelectMany(r=>r).Contains("ğ") && Get<KeyboardView>(f,"keyboard").Rows.SelectMany(r=>r).Contains("ı"),"Turkish Q keyboard layout");
            foreach (string word in new [] {"çığ", "ışık", "İstanbul", "gölüşü", "öykü", "çağrı"}) {
                Queue(f,word,"sabah"); box.Text = word.Substring(0,1); Check(watch.IsRunning,"first valid character starts timer " + word);
                box.Text = word + " ";
            }
            Check(Get<int>(f,"hits")==6 && Get<int>(f,"attempts")==6,"Turkish characters score correctly");
            Queue(f,"sabah","akşam"); box.Text="yanlış "; Check(Get<int>(f,"hits")==6 && Get<int>(f,"attempts")==7,"wrong Turkish word counted once");
            lang.SelectedIndex=0; now=0;
            var lists = (string[][])typeof(ArchType).GetField("Lists",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            Check(Get<Queue<string>>(f,"words").All(w=>lists[1].Contains(w)) && !watch.IsRunning && Get<int>(f,"attempts")==0,"language change resets with English list");
            Check(!Get<KeyboardView>(f,"keyboard").Turkish && !Get<KeyboardView>(f,"keyboard").Rows.SelectMany(r=>r).Contains("ğ") && Get<KeyboardView>(f,"keyboard").Rows.SelectMany(r=>r).Contains("["),"English US keyboard layout");
            Queue(f,"hello","world","light"); box.Text="hello "; box.Text="wrong "; box.Text="li";
            Check(Get<KeyboardView>(f,"keyboard").Expected=="g","next key guide follows current input");
            Check(Get<int>(f,"hits")==1 && Get<int>(f,"attempts")==2 && Get<int>(f,"units")==6,"English correct and wrong scores");
            var before = Get<Queue<string>>(f,"words").ToArray(); now=12.3;
            foreach(int i in new []{0,1,2,3,4}) {
                theme.SelectedIndex=i;
                Check(box.Text=="li" && watch.IsRunning && Get<int>(f,"hits")==1 && Get<int>(f,"attempts")==2 && before.SequenceEqual(Get<Queue<string>>(f,"words")) && now==12.3,"theme preserves active test " + i);
                Check(Contrast(box.ForeColor,box.BackColor)>=4.5 && Contrast(Get<Label>(f,"target").ForeColor,f.BackColor)>=4.5,"readable correct/input contrast " + i);
                box.Text="X"; Check(Contrast(Get<Label>(f,"target").ForeColor,f.BackColor)>=4.5,"readable error contrast " + i); box.Text="li";
            }
            now=29.999; Queue(f,"light","world"); box.Text="light "; Check(Get<int>(f,"hits")==2,"accept word before 30 seconds");
            now=30; box.Text="world "; Check(!box.Enabled && Get<int>(f,"attempts")==3 && Get<int>(f,"hits")==2,"reject word exactly at deadline");
            Check(Get<Label>(f,"score").Text.Contains("4,8") || Get<Label>(f,"score").Text.Contains("4.8"),"30 second WPM: 12 correct units = 4.8");
            Check(Get<Label>(f,"score").Text.Contains("67%"),"accuracy 2/3 rounds to 67 percent");
            box.Text="late "; Call(f,"TickTest"); Check(Get<int>(f,"attempts")==3,"no scoring after finish");
            Call(f,"ResetTest"); now=0; Check(box.Enabled && box.Text=="" && Get<int>(f,"units")==0 && !watch.IsRunning,"restart resets test");
            Check(Get<string>(Get<KeyboardView>(f,"keyboard"),"pressed")=="","restart clears stale key error highlight");
            Select(f,"SelectPreset",2); Queue(f,"hello","world"); box.Text="hello "; now=59.999; Call(f,"TickTest"); Check(box.Enabled,"60 second test remains active before boundary");
            now=60; Call(f,"TickTest"); Check(!box.Enabled && Get<Label>(f,"score").Text.Contains("1,2") || !box.Enabled && Get<Label>(f,"score").Text.Contains("1.2"),"60 second WPM: 6 units = 1.2");
            now=0; Call(f,"ResetTest"); box.Text="x"; now=60; Call(f,"TickTest"); Check(Get<Label>(f,"score").Text.Contains("WPM") && Get<Label>(f,"score").Text.Contains("0%") && !Get<Label>(f,"score").Text.Contains("NaN"),"zero completed words safe");
            now=0; Call(f,"ResetTest"); Queue(f,"hello","world","light"); box.Text="hello wor";
            Check(Get<int>(f,"hits")==1 && box.Text=="wor" && Get<Queue<string>>(f,"words").Peek()=="world","completed words retain trailing input");
            Check(Get<bool>(Get<KeyboardView>(f,"keyboard"),"pressedCorrect"),"correct trailing input flashes correctly after a completed word");
            box.Text="XYZ"; Check(!Get<bool>(Get<KeyboardView>(f,"keyboard"),"pressedCorrect"),"wrong input uses error key feedback"); box.Text="wor";
            foreach (Control c in f.Controls) Check(c.Bottom<=f.ClientSize.Height && c.Right<=f.ClientSize.Width,"control fits base window: "+c.GetType().Name);
            MenuFits(f,"normal");
            f.ClientSize = new Size(940,800); f.LayoutSurfaceAtScale(1);
            foreach(Control c in f.Controls) Check(c.Bottom<=f.ClientSize.Height && c.Right<=f.ClientSize.Width,"control fits minimum window: "+c.GetType().Name+" "+c.Text+" "+c.Bounds+" in "+f.ClientSize);
            Check(Get<KeyboardView>(f,"keyboard").Height>=190,"minimum-size keyboard remains readable");
            MenuFits(f,"minimum");
            Render(f,Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),"qa-renders","minimum-window.png"));
            f.ClientSize = new Size(1160,840); f.LayoutSurfaceAtScale(1);
            string renderRoot=Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),"qa-renders"); Directory.CreateDirectory(renderRoot);
            for(int i=0;i<5;i++) {
                theme.SelectedIndex=i;
                Render(f,Path.Combine(renderRoot,"theme-"+i+".png"));
            }
            f.Scale(new SizeF(1.5f,1.5f));
            f.LayoutSurfaceAtScale(1.5f);
            MenuFits(f,"150 percent");
            foreach (Control c in f.Controls) Check(c.Bottom<=f.ClientSize.Height+2 && c.Right<=f.ClientSize.Width+2,"control fits 150 percent layout: "+c.GetType().Name);
            Render(f,Path.Combine(renderRoot,"scaled-150.png"));
            f.Dispose(); Check(!watch.IsRunning,"dispose stops active clock");
            Check(trayDisposed && !tray.Visible && tray.Icon==null && Get<Icon>(f,"ownedIcon")==null && Get<Icon>(f,"ownedTrayIcon")==null,"form disposal removes/disposes tray and owned icons");
        }
        using(var compact=new ArchType()) {
            compact.FitToWorkArea(new Rectangle(0,0,1280,720));
            Check(compact.Height<=696 && compact.Width<=1256,"window fits a smaller working area");
            foreach(Control c in compact.Controls) Check(c.Bottom<=compact.ClientSize.Height+2 && c.Right<=compact.ClientSize.Width+2,"fitted control remains inside window: "+c.GetType().Name);
            MenuFits(compact,"fitted");
        }
        foreach(int preset in new[]{0,1,2,3}) {
            foreach(int mode in new[]{0,2}) {
                now=0;
                using(var f=new ArchType(()=>now)) {
                    Select(f,"SelectMode",mode);
                    var timeTarget=Get<ModernSelect>(f,"timeTarget");
                    using(var choices=timeTarget.CreateChoiceList()) { choices.HandleKey(Keys.Home);for(int step=0;step<preset;step++)choices.HandleKey(Keys.Down);choices.HandleKey(Keys.Enter); }
                    int limit=new[]{15,30,60,120}[preset]; var box=Get<TextBox>(f,"box");
                    string testCase=(mode==2?"Beginner":"Time")+" "+limit;
                    Queue(f,"hello","world"); box.Text="h"; now=limit-.001; box.Text="hello ";
                    now=limit; box.Text="world ";
                    Check(timeTarget.SelectedIndex==preset && Get<int>(f,"hits")==1 && Get<int>(f,"attempts")==1 && !box.Enabled,"duration dropdown preset boundary "+testCase);
                    Check(Math.Abs(Get<double>(f,"finalDuration")-limit)<.001,"timed WPM denominator "+testCase);
                    Check(Get<Label>(f,"score").Text.Contains((72.0/limit).ToString("0.#",UiText.All[15].Culture)),"timed WPM formula "+testCase);
                }
            }
            now=0;
            using(var f=new ArchType(()=>now)) {
                Select(f,"SelectMode",1);
                using(var choices=Get<ModernSelect>(f,"wordTarget").CreateChoiceList()) { choices.HandleKey(Keys.Home);for(int step=0;step<preset;step++)choices.HandleKey(Keys.Down);choices.HandleKey(Keys.Enter); }
                int goal=new[]{10,25,50,100}[preset]; var box=Get<TextBox>(f,"box");
                Queue(f,"hello","world"); box.Text="h";
                for(int i=0;i<goal;i++) { Queue(f,"hello","world"); now=150.0*(i+1)/goal; box.Text=i==0?"wrong ":"hello "; }
                Check(!box.Enabled && Get<int>(f,"attempts")==goal && Get<int>(f,"hits")==goal-1,"words target includes wrong attempts "+goal);
                Check(Get<double>(f,"finalDuration")==150 && Get<Label>(f,"score").Text.Contains(((goal-1)*6*12.0/150).ToString("0.#",UiText.All[15].Culture)),"words uses actual 150 seconds "+goal);
                box.Text="hello hello ";Check(Get<int>(f,"attempts")==goal,"words rejects input after finish "+goal);
            }
        }
        now=0;
        using(var f=new ArchType(()=>now)) {
            Select(f,"SelectMode",1); Select(f,"SelectPreset",0); var box=Get<TextBox>(f,"box");
            for(int i=0;i<10;i++) { Queue(f,"hello","world");box.Text="hello "; }
            Check(Get<double>(f,"finalDuration")==0 && !Get<Label>(f,"score").Text.Contains("NaN") && !Get<Label>(f,"score").Text.Contains("Infinity"),"zero-duration words result safe");
        }
        LanguageSpec[] languages=(LanguageSpec[])typeof(ArchType).GetField("Languages",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
        Check(languages.Length==16 && languages[0].Name=="English" && languages[14].Name=="Sindhi" && languages[15].Name=="Türkçe","all sixteen languages in requested order");
        string langRenderRoot=Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),"qa-renders");
        for(int index=0;index<languages.Length;index++) {
            now=0;
            using(var f=new ArchType(()=>now)) {
                var lang=Get<ModernSelect>(f,"lang"); lang.SelectedIndex=index; var spec=languages[index]; var box=Get<TextBox>(f,"box"); var target=Get<PracticeLabel>(f,"target");
                Check(spec.Words.Length>=6 && Get<Queue<string>>(f,"words").All(w=>spec.Words.Contains(w)),"genuine vocabulary selected: "+spec.Name);
                Check(target.NativeShaping==!spec.Latin && target.Rtl==spec.Rtl && box.RightToLeft==(spec.Rtl?RightToLeft.Yes:RightToLeft.No),"native shaping and direction: "+spec.Name);
                Check(target.Font.Name==spec.FontName,"requested script font available: "+spec.Name);
                Check(!Get<KeyboardView>(f,"keyboard").GuideOnly && Get<KeyboardView>(f,"keyboard").Layout==KeyboardData.Layouts[index],"honest keyboard/IME guide: "+spec.Name);
                Queue(f,spec.Words[0],spec.Words[1]); box.Text=spec.Words[0].Normalize(NormalizationForm.FormD)+" ";
                Check(Get<int>(f,"hits")==1 && Get<int>(f,"units")==LanguageData.Units(spec.Words[0])+1,"NFC scoring and Unicode units: "+spec.Name);
                box.Text="zzwrong "; Check(Get<int>(f,"attempts")==2 && Get<int>(f,"hits")==1,"wrong word scoring: "+spec.Name);
                Select(f,"SelectMode",2);
                Check(Get<Queue<string>>(f,"words").All(w=>KeyboardData.Lesson(index,0,spec).Contains(w)),"language-specific beginner content: "+spec.Name);
                var generated=Get<Queue<string>>(f,"words").ToArray();
                Check(LanguageData.IsLetterPractice(spec.Beginner) && generated.All(LanguageData.IsLetterPractice),"Beginner has local letters/marks only: "+spec.Name);
                for(int sample=0;sample<100;sample++) {
                    string word=(string)typeof(ArchType).GetMethod("Draw",flags).Invoke(f,null);
                    if(!LanguageData.IsLetterPractice(word))throw new Exception("Unexpected Beginner number/punctuation: "+spec.Name);
                }
                Check(true,"100 generated Beginner tokens stay letter-only: "+spec.Name);
                Check(!Get<Stopwatch>(f,"watch").IsRunning && Get<int>(f,"attempts")==0 && box.Text=="","content changes prepare a fresh test: "+spec.Name);
                Select(f,"SelectMode",0);
                Check(Get<string>(Get<KeyboardView>(f,"keyboard"),"pressed")=="","ready state clears old key feedback: "+spec.Name);
                Render(f,Path.Combine(langRenderRoot,"language-"+index+".png"));
                if(index==15) {
                    RenderOpenList(f,Get<ModernSelect>(f,"theme"),Path.Combine(langRenderRoot,"theme-open-default.png"),false);
                    RenderOpenList(f,lang,Path.Combine(langRenderRoot,"language-open-default.png"),false);
                    RenderOpenList(f,lang,Path.Combine(langRenderRoot,"language-open-top.png"),true);
                    Select(f,"SelectMode",1);
                    RenderOpenList(f,Get<ModernSelect>(f,"wordTarget"),Path.Combine(langRenderRoot,"words-target-turkish.png"),false);
                    Select(f,"SelectMode",2);Render(f,Path.Combine(langRenderRoot,"beginner-turkish.png"));
                }
                if(!spec.Latin) {
                    Font originalFont=target.Font;
                    foreach(int fontSize in new[]{18,27,36})foreach(int width in new[]{320,600,1000}) {
                        using(var font=new Font(spec.FontName,fontSize))using(var measure=new Bitmap(width,220))using(var graphics=Graphics.FromImage(measure)) {
                            try {
                                target.Font=font; target.Size=new Size(width,220); target.Words=spec.Words; target.Rtl=spec.Rtl;
                                var placements=target.NativePlacements(graphics);
                                Check(placements.Count>0 && placements[0].Index==0 && placements.All(p=>p.Bounds.Left>=target.NativeInset && p.Bounds.Right<=target.Width-target.NativeInset && p.Bounds.Bottom+2<=target.Height),"joined-script glyph/underline bounds: "+spec.Name+" "+fontSize+"pt / "+width);
                            } finally { target.Font=originalFont; }
                        }
                    }
                }
            }
        }
        now=0;
        using(var f=new ArchType(()=>now)) {
            Get<ModernSelect>(f,"lang").SelectedIndex=1; var box=Get<ImeTextBox>(f,"box"); Queue(f,"水","家");
            Ime(box,0x010D); box.Text="水 ";
            Check(box.IsComposing && Get<int>(f,"attempts")==0 && !Get<Stopwatch>(f,"watch").IsRunning,"IME composition Space does not start or score unfinished text");
            Ime(box,0x010E); Application.DoEvents();
            Check(!box.IsComposing && box.Text=="水" && Get<int>(f,"attempts")==0 && Get<Stopwatch>(f,"watch").IsRunning,"IME candidate commit requires a separate delimiter");
            now=2;box.Text+=" ";Check(Get<int>(f,"hits")==1,"explicit space after IME commit scores once");
            Ime(box,0x010D);box.Text="家 ";now=30;Call(f,"TickTest");Ime(box,0x010E);Application.DoEvents();
            Check(!box.Enabled && Get<int>(f,"attempts")==1,"deadline during IME composition rejects late commit");
        }
        Check(LanguageData.Units("e\u0301")==1 && LanguageData.Units("😀")==1 && LanguageData.Units("पानी")<"पानी".Length,"text element counts normalize accents and surrogate pairs");
        Check(LanguageData.IsLetterPractice("ç ğ ı İ ö ş ü e\u0301 पानी") && !LanguageData.IsLetterPractice("f 1") && !LanguageData.IsLetterPractice("f !"),"Beginner validation preserves letters/marks and rejects digits/punctuation");
        Check(!languages[1].Beginner.Split(' ').Any(w=>new[]{"一","二","三"}.Contains(w)),"Chinese Beginner avoids number characters");
        now=0;
        using(var f=new ArchType(()=>now)) {
            var lang=Get<ModernSelect>(f,"lang");var theme=Get<ModernSelect>(f,"theme");var wordTarget=Get<ModernSelect>(f,"wordTarget");var timeTarget=Get<ModernSelect>(f,"timeTarget");var box=Get<TextBox>(f,"box");
            Check(f.MenuItems.Count()==7 && f.MenuItems.Contains(timeTarget) && !Get<bool>(f,"numbersEnabled") && !Get<bool>(f,"functionEnabled"),"Time uses dropdown and content switches default off");
            for(int i=0;i<16;i++)using(var list=lang.CreateChoiceList()) {
                list.HandleKey(Keys.Home);for(int step=0;step<i;step++)list.HandleKey(Keys.Down);list.HandleKey(Keys.Enter);
                Check(lang.SelectedIndex==i && lang.Text==UiText.Names[i],"language list keyboard commit "+i);
            }
            using(var list=lang.CreateChoiceList()) {
                int selected=lang.SelectedIndex;list.HandleKey(Keys.Home);list.HandleKey(Keys.PageDown);list.HandleKey(Keys.Escape);
                Check(lang.SelectedIndex==selected,"Escape cancels language selection");
            }
            using(var list=lang.CreateChoiceList()) {
                list.Size=new Size(260,list.RowHeight*5+16);list.HandleKey(Keys.End);
                Check(list.TopIndex>0 && list.ItemBounds(15).Bottom<list.Height && list.AccessibilityObject.GetChildCount()==16,"all sixteen options accessible in scrollable list");
                list.HandleKey(Keys.Home);list.HandleKey(Keys.Down);
                Rectangle row=list.ItemBounds(1);
                typeof(ChoiceList).GetMethod("OnMouseDown",flags).Invoke(list,new object[]{new MouseEventArgs(MouseButtons.Left,1,row.Left+20,row.Top+10,0)});
                Check(lang.SelectedIndex==1,"mouse event commits highlighted language option");
            }
            Select(f,"SelectPreset",3);Select(f,"SelectMode",1);
            Check(f.MenuItems.Count()==7 && wordTarget.Items.Select(v=>v.ToString()).SequenceEqual(new[]{"10","25","50","100"}) && !wordTarget.Text.Contains("w"),"Words has one numeric dropdown without w suffix");
            using(var list=wordTarget.CreateChoiceList()) { list.HandleKey(Keys.End);list.HandleKey(Keys.Enter); }
            Check(wordTarget.Text=="100" && Get<Label>(f,"settingsHint").Text.Contains(UiText.All[lang.SelectedIndex].F("Goal",100)),"Words list updates explicit word goal");
            Select(f,"SelectMode",0);Check(timeTarget.SelectedIndex==3,"time target preserved after Words");
            Select(f,"SelectPreset",0);Select(f,"SelectMode",2);Check(timeTarget.SelectedIndex==0 && f.MenuItems.ElementAt(3)==timeTarget && f.MenuItems.Count()==6,"Beginner retains the duration with a single dropdown and a level selector");
            using(var list=timeTarget.CreateChoiceList()) { list.HandleKey(Keys.End);list.HandleKey(Keys.Enter); }
            Select(f,"SelectMode",0);Check(timeTarget.SelectedIndex==3,"Time inherits the duration selected in Beginner");
            Select(f,"SelectMode",1);Check(wordTarget.Text=="100","word target preserved after Time and Beginner");
            MenuFits(f,"Words normal");
            Queue(f,"hello","world");box.Text="hello ";box.Text="wo";now=7.5;
            string[] queue=Get<Queue<string>>(f,"words").ToArray();
            for(int i=0;i<5;i++)using(var list=theme.CreateChoiceList()) {
                list.HandleKey(Keys.Home);for(int step=0;step<i;step++)list.HandleKey(Keys.Down);list.HandleKey(Keys.Enter);
                Check(theme.SelectedIndex==i && box.Text=="wo" && wordTarget.Text=="100" && Get<int>(f,"hits")==1 && Get<int>(f,"attempts")==1 && Get<Stopwatch>(f,"watch").IsRunning && queue.SequenceEqual(Get<Queue<string>>(f,"words")),"theme dropdown preserves active Words test "+i);
            }
            now=0;Call(f,"ResetTest");
            for(int i=0;i<5;i++) {
                theme.SelectedIndex=i;
                RenderOpenList(f,theme,Path.Combine(langRenderRoot,"theme-open-"+i+".png"),false);
                RenderOpenList(f,lang,Path.Combine(langRenderRoot,"language-open-"+i+".png"),true);
            }
            theme.SelectedIndex=0;
            RenderOpenList(f,wordTarget,Path.Combine(langRenderRoot,"words-target-open.png"),false);
            f.ClientSize=new Size(940,800);f.LayoutSurfaceAtScale(1);MenuFits(f,"Words minimum");
            RenderOpenList(f,wordTarget,Path.Combine(langRenderRoot,"words-target-small.png"),false);
            f.ClientSize=new Size(1740,1260);f.LayoutSurfaceAtScale(1.5f);MenuFits(f,"Words 150 percent");
            RenderOpenList(f,lang,Path.Combine(langRenderRoot,"language-open-150.png"),false);
        }
        foreach(Rectangle area in new[]{new Rectangle(0,0,1280,720),new Rectangle(-1280,0,1280,1024),new Rectangle(0,-900,1440,900)}) {
            foreach(Rectangle anchor in new[]{new Rectangle(area.Left+10,area.Top+10,210,36),new Rectangle(area.Right-220,area.Bottom-44,210,36),new Rectangle(area.Left+area.Width/2,area.Top+area.Height/2,180,36)}) {
                Rectangle bounds=ModernSelect.PopupBounds(anchor,new Size(360,600),area);
                Check(area.Contains(bounds) && bounds.Width>100 && bounds.Height>100,"selector popup stays within working area "+area+" / "+anchor);
            }
        }
        for(int language=0;language<languages.Length;language++) {
            now=0;
            using(var f=new ArchType(()=>now)) {
                Get<ModernSelect>(f,"lang").SelectedIndex=language;var box=Get<TextBox>(f,"box");var numbers=Get<PillButton>(f,"numbersButton");var function=Get<PillButton>(f,"functionButton");
                foreach(int mode in new[]{0,1})foreach(int options in new[]{0,1,2,3}) {
                    now=0;Select(f,"SelectMode",mode);
                    bool wantNumbers=(options&1)!=0,wantFunction=(options&2)!=0;
                    if(Get<bool>(f,"numbersEnabled")!=wantNumbers)Click(numbers);
                    if(Get<bool>(f,"functionEnabled")!=wantFunction)Click(function);
                    Call(f,"ResetTest");
                    string[] generated=Get<Queue<string>>(f,"words").ToArray();
                    int limit=Math.Min(generated.Length,Get<int>(f,"visibleWordLimit"));
                    Check(Enumerable.Range(0,generated.Length-limit+1).All(start=>generated.Skip(start).Take(limit).Select(Unpunctuated).Distinct(StringComparer.OrdinalIgnoreCase).Count()==limit),"all display-sized spans contain distinct words: "+languages[language].Name+" / "+mode+" / "+options);
                    Check(generated.Any(w=>w.Any(char.IsDigit))==wantNumbers && generated.Any(w=>w.Any(char.IsPunctuation))==wantFunction,"Numbers/Function generation "+languages[language].Name+" mode "+mode+" options "+options);
                    if(options==0)Check(generated.All(w=>languages[language].Words.Contains(w)),"both content switches off retain base words: "+languages[language].Name+" "+mode);
                    var sample=new List<string>(generated);
                    for(int i=0;i<24;i++)sample.Add((string)typeof(ArchType).GetMethod("Draw",flags).Invoke(f,null));
                    string token=sample.First(w=>(!wantNumbers||w.Any(char.IsDigit))&&(!wantFunction||w.Any(char.IsPunctuation)));
                    Queue(f,token,token);now=1;box.Text=token+" ";
                    Check(Get<int>(f,"hits")==1 && Get<int>(f,"attempts")==1 && Get<int>(f,"units")==LanguageData.Units(token)+1,"generated option token scores Unicode-correctly: "+languages[language].Name+" "+mode+" "+options);
                    box.Text="zzwrong ";Check(Get<int>(f,"hits")==1 && Get<int>(f,"attempts")==2,"option token wrong attempt counted: "+languages[language].Name+" "+mode+" "+options);
                }
                Select(f,"SelectMode",2);
                var timeTarget=Get<ModernSelect>(f,"timeTarget");
                Check(Get<bool>(f,"numbersEnabled") && Get<bool>(f,"functionEnabled") && !f.MenuItems.Contains(numbers) && !f.MenuItems.Contains(function) && f.MenuItems.Contains(timeTarget) && timeTarget.Items.Cast<string>().SequenceEqual(new[]{15,30,60,120}.Select(seconds=>seconds+" "+UiText.All[language].T("Seconds"))),"Beginner hides extras, retains preferences and localizes the duration dropdown: "+languages[language].Name);
                for(int i=0;i<100;i++)if(!LanguageData.IsLetterPractice((string)typeof(ArchType).GetMethod("Draw",flags).Invoke(f,null)))throw new Exception("Beginner leaked extras: "+languages[language].Name);
                Check(Get<Queue<string>>(f,"words").All(LanguageData.IsLetterPractice),"Beginner stays letter-only with both preferences on: "+languages[language].Name);
                Click(numbers);Click(function);Check(Get<bool>(f,"numbersEnabled") && Get<bool>(f,"functionEnabled"),"hidden Beginner switches do not mutate preferences: "+languages[language].Name);
                Select(f,"SelectMode",0);Check(numbers.Selected && function.Selected,"Time restores content preferences: "+languages[language].Name);
            }
        }
        now=0;
        using(var f=new ArchType(()=>now)) {
            var time=Get<ModernSelect>(f,"timeTarget");var numbers=Get<PillButton>(f,"numbersButton");var function=Get<PillButton>(f,"functionButton");var box=Get<TextBox>(f,"box");var theme=Get<ModernSelect>(f,"theme");
            Check(time.Items.Select(v=>v.ToString()).SequenceEqual(new[]{"15 sn","30 sn","60 sn","120 sn"}) && time.AccessibleName==UiText.All[15].T("Duration"),"Time dropdown has explicit second units");
            Check(f.MenuItems.Skip(4).Select(c=>c.Text).SequenceEqual(new[]{"Türkçe",UiText.All[15].T("Numbers"),UiText.All[15].T("Function")}),"content switches sit immediately beside language selector");
            RenderOpenList(f,time,Path.Combine(langRenderRoot,"time-target-open.png"),false);
            Click(numbers);Click(function);Render(f,Path.Combine(langRenderRoot,"extras-both-on.png"));
            Queue(f,"hello","world");box.Text="hello ";box.Text="wo";now=8;
            string[] queue=Get<Queue<string>>(f,"words").ToArray();
            using(var choices=time.CreateChoiceList()) { choices.HandleKey(Keys.End);choices.HandleKey(Keys.Escape); }
            Check(time.Text=="30 sn" && box.Text=="wo" && Get<Stopwatch>(f,"watch").IsRunning,"Time list Escape preserves active test");
            for(int i=0;i<5;i++) {
                theme.SelectedIndex=i;
                Check(numbers.Selected && function.Selected && box.Text=="wo" && time.Text=="30 sn" && Get<int>(f,"hits")==1 && Get<Stopwatch>(f,"watch").IsRunning && queue.SequenceEqual(Get<Queue<string>>(f,"words")),"theme preserves active Time test and extras "+i);
            }
            using(var choices=time.CreateChoiceList()) { choices.HandleKey(Keys.Home);choices.HandleKey(Keys.Enter); }
            Check(time.Text=="15 sn" && box.Text=="" && Get<int>(f,"attempts")==0 && !Get<Stopwatch>(f,"watch").IsRunning && numbers.Selected && function.Selected,"time selection resets test while retaining content choices");
            theme.SelectedIndex=0;f.ClientSize=new Size(940,800);f.LayoutSurfaceAtScale(1);MenuFits(f,"Time extras minimum");RenderOpenList(f,time,Path.Combine(langRenderRoot,"time-target-small.png"),false);
            f.ClientSize=new Size(1740,1260);f.LayoutSurfaceAtScale(1.5f);MenuFits(f,"Time extras 150 percent");RenderOpenList(f,time,Path.Combine(langRenderRoot,"time-target-150.png"),false);
            Select(f,"SelectMode",2);
            f.ClientSize=new Size(940,800);f.LayoutSurfaceAtScale(1);MenuFits(f,"Beginner duration minimum");
            f.ClientSize=new Size(1160,840);f.LayoutSurfaceAtScale(1);MenuFits(f,"Beginner duration normal");
            RenderOpenList(f,time,Path.Combine(langRenderRoot,"beginner-duration-open.png"),false);
        }
        CheckLocalizationAndLessons(languages,langRenderRoot);
        CheckCenteredPractice(languages,langRenderRoot);
        CheckSixAndWindow(langRenderRoot);
        CheckVideoFlow(langRenderRoot);
        CheckAllInlineLanguages(langRenderRoot);
        CheckKeyboardAndFocus(langRenderRoot);
        CheckPracticeSettings(langRenderRoot);
        CheckMistakeReview(langRenderRoot);
        CheckRunResults(langRenderRoot);
        string assetRoot=Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),icoPath=Path.Combine(assetRoot,"ArchType.ico");
        Dictionary<int,byte[]> iconFrames=ReadIco(icoPath);
        Check(iconFrames.Keys.OrderBy(v=>v).SequenceEqual(new[]{16,20,24,32,40,48,64,128,256}),"nine native icon resolutions");
        foreach(int size in iconFrames.Keys) {
            if(size==256)using(var stream=new MemoryStream(iconFrames[size]))using(var bitmap=new Bitmap(stream)) {
                Check(bitmap.Width==256 && bitmap.Height==256 && bitmap.GetPixel(0,0).A==0 && bitmap.GetPixel(255,255).A==0 && bitmap.GetPixel(128,128).A>240,"rounded transparent 256px PNG in ICO/native resource");
            }
            else using(var stream=File.OpenRead(icoPath))using(var icon=new Icon(stream,size,size))using(var bitmap=icon.ToBitmap()) {
                Check(bitmap.Width==size && bitmap.GetPixel(0,0).A==0 && bitmap.GetPixel(size-1,size-1).A==0 && bitmap.GetPixel(size/2,size/2).A>240,"rounded transparent icon frame "+size);
            }
        }
        CheckNativeIcons(Path.Combine(assetRoot,"ArchType.exe"),iconFrames);CheckNativeIcons(Path.Combine(assetRoot,"ArchType-Setup.exe"),iconFrames);
        using(Stream resource=typeof(ArchType).Assembly.GetManifestResourceStream("archtype.ico"))using(var bytes=new MemoryStream()) { resource.CopyTo(bytes);Check(bytes.ToArray().SequenceEqual(File.ReadAllBytes(icoPath)),"Form and tray share exact embedded multi-size ICO source"); }
        using(var f=new ArchType(()=>0)) {
            foreach(string field in new[]{"ownedIcon","ownedTrayIcon"})using(var stream=File.OpenRead(icoPath))using(var expected=new Icon(stream,Get<Icon>(f,field).Size))using(var a=expected.ToBitmap())using(var b=Get<Icon>(f,field).ToBitmap())Check(SameBitmap(a,b),"bound icon pixels match appropriate source frame: "+field);
            using(var source=new Bitmap(Path.Combine(assetRoot,"branding-source.png")))Check(source.Width==1254 && source.Height==1254,"genuine high-resolution source retained");
            using(var image=new Bitmap(Path.Combine(assetRoot,"archfire.png")))Check(image.Width==512 && image.Height==512 && image.GetPixel(0,0).A==0,"high-resolution transparent rounded header asset");
            CheckHeader(f,"normal");RenderHeader(f,Path.Combine(langRenderRoot,"header-normal.png"));
            f.ClientSize=new Size(940,800);f.LayoutSurfaceAtScale(1);CheckHeader(f,"minimum");RenderHeader(f,Path.Combine(langRenderRoot,"header-small.png"));
            f.ClientSize=new Size(1740,1260);f.LayoutSurfaceAtScale(1.5f);CheckHeader(f,"150 percent");RenderHeader(f,Path.Combine(langRenderRoot,"header-150.png"));
        }
        using(var sheet=new Bitmap(920,350))using(Graphics g=Graphics.FromImage(sheet))using(var font=new Font("Segoe UI",10)) {
            g.Clear(Color.FromArgb(236,239,242));TextRenderer.DrawText(g,"ICO kaynak kareleri — Windows kabuk ekran görüntüsü değildir",font,new Point(20,10),Color.FromArgb(30,36,42));int x=20;
            foreach(int size in iconFrames.Keys.OrderBy(v=>v))using(var frame=new Bitmap(Path.Combine(assetRoot,"branding-frames",size+".png"))) { g.DrawImageUnscaled(frame,x,45+(256-size)/2);TextRenderer.DrawText(g,size.ToString(),font,new Rectangle(x-8,310,size+16,28),Color.FromArgb(30,36,42),TextFormatFlags.HorizontalCenter);x+=size+24; }
            sheet.Save(Path.Combine(langRenderRoot,"icon-sizes.png"));
        }
        string root=Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),"isolated-install");
        var installer=Assembly.LoadFile(Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),"ArchType-Setup.exe"));
        string shortcut=Path.Combine(root,"ArchType.lnk"); Directory.CreateDirectory(root);
        var install=installer.GetType("Installer").GetMethod("InstallTo",BindingFlags.Static|BindingFlags.NonPublic);
        string destination=(string)install.Invoke(null,new object[]{root,shortcut});
        Check(File.ReadAllBytes(destination).SequenceEqual(File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(root),"ArchType.exe"))),"installer extracts exact application payload");
        install.Invoke(null,new object[]{root,shortcut}); Check(File.Exists(shortcut),"repeat installation succeeds");
        object shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic s=shell; object link=s.CreateShortcut(shortcut); dynamic l=link;
        Check(string.Equals((string)l.TargetPath,destination,StringComparison.OrdinalIgnoreCase) && ((string)l.IconLocation).StartsWith(destination,StringComparison.OrdinalIgnoreCase),"shortcut points to application and logo");
        Marshal.FinalReleaseComObject(link); Marshal.FinalReleaseComObject(shell);
        Check(AssemblyName.GetAssemblyName(destination).Name=="ArchType","installed file is application, not installer");
        Console.WriteLine("ALL " + checks + " CHECKS PASSED");
    }
}
