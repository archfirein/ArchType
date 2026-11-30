using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

sealed class PracticeSettings {
    internal static readonly int[] FontSizes = {20, 27, 31};
    internal int FontSize=27, Language=15, Theme;
    internal bool ShowKeyboard=true, ShowTimer=true, ShowSpeed=true, ShowAccuracy=true;

    internal static string DefaultPath {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ArchType","settings.txt"); }
    }

    internal PracticeSettings Copy() { return (PracticeSettings)MemberwiseClone(); }

    internal static PracticeSettings Load(string path) {
        var settings=new PracticeSettings();
        if(path==null)return settings;
        try {
            foreach(string line in File.ReadAllLines(path)) {
                int separator=line.IndexOf('=');
                int value;
                if(separator<0 || !int.TryParse(line.Substring(separator+1),NumberStyles.Integer,CultureInfo.InvariantCulture,out value))continue;
                switch(line.Substring(0,separator)) {
                    case "fontSize": if(Array.IndexOf(FontSizes,value)>=0)settings.FontSize=value; break;
                    case "language": if(value>=0 && value<UiText.Names.Length)settings.Language=value; break;
                    case "theme": if(value>=0 && value<5)settings.Theme=value; break;
                    case "keyboard": if(value==0 || value==1)settings.ShowKeyboard=value==1; break;
                    case "timer": if(value==0 || value==1)settings.ShowTimer=value==1; break;
                    case "speed": if(value==0 || value==1)settings.ShowSpeed=value==1; break;
                    case "accuracy": if(value==0 || value==1)settings.ShowAccuracy=value==1; break;
                }
            }
        } catch(IOException) { }
        catch(UnauthorizedAccessException) { }
        return settings;
    }

    internal bool Save(string path) {
        if(path==null)return true;
        string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllLines(temporary,new[]{
                "fontSize="+FontSize,"language="+Language,"theme="+Theme,
                "keyboard="+Convert.ToInt32(ShowKeyboard),"timer="+Convert.ToInt32(ShowTimer),
                "speed="+Convert.ToInt32(ShowSpeed),"accuracy="+Convert.ToInt32(ShowAccuracy)
            });
            if(File.Exists(path))File.Replace(temporary,path,null);
            else File.Move(temporary,path);
            return true;
        } catch(IOException) { return false; }
        catch(UnauthorizedAccessException) { return false; }
        finally {
            try { File.Delete(temporary); }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
        }
    }
}

sealed class PracticeSettingsDialog : Form {
    readonly ModernSelect textSize=new ModernSelect();
    readonly CheckBox keyboard=new CheckBox(), timer=new CheckBox(), speed=new CheckBox(), accuracy=new CheckBox();
    readonly PracticeSettings original;

    internal PracticeSettingsDialog(UiText ui,PracticeSettings current,Font font,Color background,Color foreground,Color surface,Color accent,bool rtl) {
        original=current;
        Text=ui.T("Preferences");Font=font;BackColor=background;ForeColor=foreground;
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        FormBorderStyle=FormBorderStyle.FixedDialog;ShowInTaskbar=false;MaximizeBox=false;MinimizeBox=false;
        StartPosition=FormStartPosition.CenterParent;ClientSize=new Size(430,350);
        RightToLeft=rtl?RightToLeft.Yes:RightToLeft.No;RightToLeftLayout=rtl;
        ContentAlignment labelAlign=rtl?ContentAlignment.MiddleRight:ContentAlignment.MiddleLeft;
        var sizeLabel=new Label { Text=ui.T("TextSize"), TextAlign=labelAlign };
        Put(sizeLabel,24,18,382,28);
        textSize.Ui=ui;textSize.Accent=accent;textSize.BackColor=surface;textSize.ForeColor=foreground;
        textSize.AccessibleName=sizeLabel.Text;
        textSize.Items.AddRange(new object[]{ui.T("TextSmall"),ui.T("TextStandard"),ui.T("TextLarge")});
        textSize.SelectedIndex=Array.IndexOf(PracticeSettings.FontSizes,current.FontSize);
        Put(textSize,24,50,382,36);
        AddToggle(keyboard,ui.T("ScreenKeyboard"),current.ShowKeyboard,104);
        var liveLabel=new Label { Text=ui.T("LiveStats"), TextAlign=labelAlign, ForeColor=accent };
        Put(liveLabel,24,140,382,20);
        AddToggle(timer,ui.T("Duration"),current.ShowTimer,164);
        AddToggle(speed,ui.T("Wpm"),current.ShowSpeed,200);
        AddToggle(accuracy,ui.T("Accuracy"),current.ShowAccuracy,236);
        var cancel=new RoundButton { Text=ui.T("Cancel"), DialogResult=DialogResult.Cancel, BackColor=surface };
        var save=new RoundButton { Text=ui.T("Save"), DialogResult=DialogResult.OK, BackColor=surface, ForeColor=accent };
        Put(cancel,156,292,116,38);Put(save,290,292,116,38);
        AcceptButton=save;CancelButton=cancel;
    }

    void Put(Control control,int x,int y,int width,int height) {
        control.SetBounds(x,y,width,height);Controls.Add(control);
    }

    void AddToggle(CheckBox control,string label,bool selected,int y) {
        control.Text=label;control.Checked=selected;control.FlatStyle=FlatStyle.Flat;
        control.Padding=new Padding(4,0,0,0);
        Put(control,24,y,382,32);
    }

    internal PracticeSettings Selection {
        get {
            var settings=original.Copy();
            settings.FontSize=PracticeSettings.FontSizes[textSize.SelectedIndex];
            settings.ShowKeyboard=keyboard.Checked;settings.ShowTimer=timer.Checked;
            settings.ShowSpeed=speed.Checked;settings.ShowAccuracy=accuracy.Checked;
            return settings;
        }
    }
}
