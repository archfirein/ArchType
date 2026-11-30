using System;using System.Linq;using System.Drawing;using System.Drawing.Drawing2D;using System.Windows.Forms;using System.Diagnostics;
sealed class KeyboardView:Control {
 internal bool Turkish=true,GuideOnly,Beginner,HasError,Finished;internal new LayoutSpec Layout;internal UiText Ui=UiText.All[15];internal string GuideText="",Expected="";internal Color KeyColor,Accent,Error;
 string pressed="";long pressedAt;bool pressedCorrect;
 internal KeyboardView(){DoubleBuffered=true;TabStop=false;SetStyle(ControlStyles.ResizeRedraw,true);}
 internal void Flash(string value,bool correct){pressed=value;pressedCorrect=correct;pressedAt=Stopwatch.GetTimestamp();Invalidate();}
 internal void ClearFlash(){pressed="";pressedAt=0;pressedCorrect=true;Invalidate();}
 LayoutSpec Data {get{return Layout??KeyboardData.Layouts[Turkish?15:0];}}
 internal KeyMatch Match {get{return Data.Match(Expected);}}
 internal bool ShiftExpected {get{return Match!=null&&(Match.Layer==1||Match.Layer==3);}}
 internal string PhysicalExpected {get{return Match==null?"":Match.Key.Base;}}
 internal static readonly int[][] Scans={new[]{41}.Concat(Enumerable.Range(2,12)).Concat(new[]{14}).ToArray(),new[]{15}.Concat(Enumerable.Range(16,12)).Concat(new[]{43}).ToArray(),new[]{58}.Concat(Enumerable.Range(30,11)).Concat(new[]{28}).ToArray(),new[]{42,86}.Concat(Enumerable.Range(44,10)).Concat(new[]{54}).ToArray(),new[]{29,57,56}};
 int[] Row(int index){return Scans[index].Where(scan=>scan!=86 || new[]{3,4,7,11,15}.Contains(Ui.Language)).ToArray();}
 string KeyLabel(int scan){switch(scan){case 14:return Ui.T("Back");case 15:return Ui.T("Tab");case 58:return Ui.T("Caps");case 28:return Ui.T("Enter");case 42:case 54:return Ui.T("Shift");case 29:return Ui.T("Ctrl");case 56:return Ui.T("AltGr");case 57:return Ui.T("Space");default:return Data.At(scan);}}
 int HeadingHeight {get{return (Font.Height+8)*2+6;}}
 int HandsHeightLimit {get{return (int)(86*Font.Size/11f);}}
 int HandsHeight {get{return Beginner?Math.Min(HandsHeightLimit,Height/4):0;}}
 const int KeyAreaPadding=28;
 internal int KeyHeight {get{return Math.Max(12,(Height-HeadingHeight-HandsHeight-KeyAreaPadding)/5);}}
 internal int MinimumReadableHeight {
  get {
   int panel=HeadingHeight+5*Math.Max(12,Font.Height)+KeyAreaPadding;
   return Beginner?Math.Min(panel+HandsHeightLimit,(panel*4+2)/3):panel;
  }
 }
 internal string FingerCode {get{return Match==null?"":Match.Key.Finger;}}

 internal string[][] Rows {get{return Enumerable.Range(0,Scans.Length).Select(r=>Row(r).Select(scan=>KeyLabel(scan)).ToArray()).ToArray();}}
 internal string TargetDescription {get{var match=Match;return Finished?Ui.T("Finished"):HasError?Ui.T("FixInput"):match==null?Ui.T(Data.Ime?"ImeGuide":"Unavailable"):Ui.F("Next",Expected==" "?Ui.T("Space"):Expected)+" · "+Ui.F("Finger",Ui.T(match.Key.Finger))+(match.Layer==0?"":" + "+Ui.T(match.Layer==1?"Shift":"AltGr")+(match.Layer==3?" + "+Ui.T("Shift"):""));}}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(Parent==null?BackColor:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
 using(var path=Shapes.Round(new Rectangle(0,0,Width-1,Height-1),22))using(var b=new SolidBrush(BackColor))g.FillPath(b,path);
 int pad=16;TextRenderer.DrawText(g,Ui.F("Keyboard",Data.Name),Font,new Rectangle(pad,6,Width-pad*2,Font.Height+8),ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
 TextRenderer.DrawText(g,TargetDescription,Font,new Rectangle(pad,Font.Height+14,Width-pad*2,Font.Height+8),HasError?Error:Accent,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|(Ui.Language==5||Ui.Language==9||Ui.Language==14?TextFormatFlags.RightToLeft:0));
 int hands=HandsHeight,top=HeadingHeight,gap=4,kh=KeyHeight;bool flash=(Stopwatch.GetTimestamp()-pressedAt)/(double)Stopwatch.Frequency<.18;var match=Match;var down=Data.Match(pressed);
 for(int r=0;r<Scans.Length;r++){int[] row=Row(r);float total=row.Sum(scan=>scan==57?8f:new[]{14,15,58,28,42,54}.Contains(scan)?1.65f:1f);float unit=(Width-pad*2-gap*(row.Length-1))/total;float x=pad;
 foreach(int scan in row){float weight=scan==57?8f:new[]{14,15,58,28,42,54}.Contains(scan)?1.65f:1f;int kw=(int)(unit*weight);string label=KeyLabel(scan);bool expected=match!=null&&(match.Key.Scan==scan||((scan==42||scan==54)&&ShiftExpected)||(scan==56&&match.Layer>=2));bool isDown=flash&&down!=null&&down.Key.Scan==scan;
 DrawKey(g,new Rectangle((int)x,top+r*(kh+gap),kw,kh),label,expected,isDown);if(scan==33||scan==36)using(var pen=new Pen(expected?BackColor:ForeColor))g.DrawLine(pen,x+kw*.4f,top+r*(kh+gap)+kh-3,x+kw*.6f,top+r*(kh+gap)+kh-3);x+=kw+gap;}
 }
 if(Beginner)DrawHands(g,new Rectangle(pad,Height-hands,Width-pad*2,hands-3),match==null?"":match.Key.Finger);
 }
 void DrawKey(Graphics g,Rectangle rect,string label,bool expected,bool down){Color fill=expected?Accent:KeyColor;using(var path=Shapes.Round(rect,5)){using(var b=new SolidBrush(fill))g.FillPath(b,path);using(var pen=new Pen(down?(pressedCorrect?Accent:Error):Color.FromArgb(65,ForeColor),down?2f:1f))g.DrawPath(pen,path);}TextRenderer.DrawText(g,label,Font,rect,expected?BackColor:ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);}
 void DrawHands(Graphics g,Rectangle area,string finger){int palmWidth=Math.Min((int)(150*Font.Size/11f),area.Width/4),h=Math.Max(10,area.Height-Font.Height-6);for(int hand=0;hand<2;hand++){int x=area.X+area.Width/2+(hand==0?-palmWidth-30:30);string[] fs=hand==0?new[]{"LP","LR","LM","LI"}:new[]{"RI","RM","RR","RP"};using(var palm=Shapes.Round(new Rectangle(x+4,area.Y+h/2,palmWidth-8,h/2),12))using(var b=new SolidBrush(KeyColor)){g.FillPath(b,palm);using(var outline=new Pen(Color.FromArgb(65,ForeColor)))g.DrawPath(outline,palm);}for(int i=0;i<4;i++){int fh=(int)(h*(i==1||i==2?.75:.60));var rect=new Rectangle(x+i*palmWidth/4+3,area.Y+(h-fh)/2,palmWidth/4-6,fh);bool active=finger==fs[i];using(var path=Shapes.Round(rect,9))using(var b=new SolidBrush(active?Accent:KeyColor))g.FillPath(b,path);TextRenderer.DrawText(g,Data.At(hand==0?30+i:36+i),Font,rect,active?BackColor:ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}var thumb=new Rectangle(hand==0?x+palmWidth-8:x-22,area.Y+h*2/3,30,Math.Max(14,h/3));using(var path=Shapes.Round(thumb,9))using(var b=new SolidBrush(finger=="Thumb"?Accent:KeyColor))g.FillPath(b,path);}
 TextRenderer.DrawText(g,Ui.F("HomeHint",Data.At(33),Data.At(36)),Font,new Rectangle(area.X,area.Bottom-Font.Height-6,area.Width,Font.Height+6),ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);}
}
