using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

sealed class ModernSelect : Control {
    internal readonly List<object> Items=new List<object>();
    internal UiText Ui=UiText.All[15];
    internal Color Accent=Color.Gold;
    int selected=-1;
    ToolStripDropDown popup;
    ChoiceList list;
    bool keyboardFocus;
    internal event EventHandler SelectedIndexChanged;
    internal int PreferredHeight { get { return Math.Max(34,Font.Height+16); } }
    internal int SelectedIndex {
        get { return selected; }
        set {
            if(value< -1 || value>=Items.Count)throw new ArgumentOutOfRangeException("value");
            if(value==selected)return;
            selected=value;Invalidate();
            if(IsHandleCreated)AccessibilityNotifyClients(AccessibleEvents.ValueChange,-1);
            if(SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);
        }
    }
    public override string Text { get { return selected>=0 && selected<Items.Count?Items[selected].ToString():base.Text; } set { base.Text=value; } }
    internal ModernSelect() {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
        TabStop=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.ComboBox;Size=new Size(210,36);
    }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.Clear(Parent==null?BackColor:Parent.BackColor);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using(GraphicsPath path=Shapes.Round(new Rectangle(1,1,Width-3,Height-3),Math.Min(14,Height/2))) {
            using(Brush brush=new SolidBrush(BackColor))e.Graphics.FillPath(brush,path);
            using(Pen pen=new Pen(keyboardFocus&&Focused?Accent:Color.FromArgb(90,ForeColor),keyboardFocus&&Focused?1.8f:1))e.Graphics.DrawPath(pen,path);
        }
        TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(14,2,Math.Max(1,Width-48),Height-4),ForeColor,(RightToLeft==RightToLeft.Yes?TextFormatFlags.Right|TextFormatFlags.RightToLeft:TextFormatFlags.Left)|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding);
        using(Pen pen=new Pen(ForeColor,1.5f)) { int x=Width-22,y=Height/2-2;e.Graphics.DrawLines(pen,new[]{new Point(x-4,y),new Point(x,y+4),new Point(x+4,y)}); }
    }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e);keyboardFocus=true;Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e);Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;Focus();keyboardFocus=false;Invalidate();OpenPopup(); }
    protected override bool IsInputKey(Keys keyData) { return (keyData&Keys.KeyCode)==Keys.Up || (keyData&Keys.KeyCode)==Keys.Down || base.IsInputKey(keyData); }
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData) {
        Keys key=keyData&Keys.KeyCode;
        if(key==Keys.F4 || key==Keys.Space || key==Keys.Enter || key==Keys.Down || key==Keys.Up) { keyboardFocus=true;OpenPopup();return true; }
        return base.ProcessCmdKey(ref msg,keyData);
    }
    internal ChoiceList CreateChoiceList() {
        var result=new ChoiceList(Items.Select(v=>v.ToString()).ToArray(),selected);
        result.Ui=Ui;result.RightToLeft=RightToLeft;result.Font=Font;result.BackColor=BackColor;result.ForeColor=ForeColor;result.Accent=Accent;
        result.AccessibleName=AccessibleName+" "+Ui.T("Options");
        result.CommitRequested+=index=> { ClosePopup();SelectedIndex=index; };
        result.CancelRequested+=()=> { ClosePopup();Focus();keyboardFocus=true;Invalidate(); };
        return result;
    }
    internal void RefreshPopupPalette() { Invalidate();if(list!=null) { list.BackColor=BackColor;list.ForeColor=ForeColor;list.Accent=Accent;list.Invalidate(); } }
    internal static Rectangle PopupBounds(Rectangle anchor,Size desired,Rectangle workArea) {
        int pad=8,width=Math.Min(desired.Width,Math.Max(1,workArea.Width-pad*2));
        int below=workArea.Bottom-pad-anchor.Bottom,above=anchor.Top-workArea.Top-pad;
        int height=Math.Min(desired.Height,Math.Max(1,Math.Max(below,above)));
        bool useBelow=below>=desired.Height || below>=above;
        int x=Math.Max(workArea.Left+pad,Math.Min(anchor.Left,workArea.Right-pad-width));
        int y=useBelow?anchor.Bottom+3:anchor.Top-height-3;
        y=Math.Max(workArea.Top+pad,Math.Min(y,workArea.Bottom-pad-height));
        return new Rectangle(x,y,width,height);
    }
    void OpenPopup() {
        if(Items.Count==0)return;
        if(popup!=null && popup.Visible) { ClosePopup();return; }
        ClosePopup();list=CreateChoiceList();
        Rectangle anchor=RectangleToScreen(ClientRectangle),area=Screen.FromControl(this).WorkingArea;
        int width=Math.Max(Width,Items.Max(v=>TextRenderer.MeasureText(v.ToString(),Font).Width)+58);
        Rectangle bounds=PopupBounds(anchor,new Size(width,list.RowHeight*Math.Min(8,Items.Count)+16),area);
        list.Size=bounds.Size;list.EnsureCursorVisible();
        var host=new ToolStripControlHost(list) { AutoSize=false,Size=bounds.Size,Margin=Padding.Empty,Padding=Padding.Empty };
        popup=new ToolStripDropDown { AutoSize=false,Size=bounds.Size,Padding=Padding.Empty,Margin=Padding.Empty,DropShadowEnabled=true,AutoClose=true,BackColor=BackColor };
        popup.Items.Add(host);
        using(GraphicsPath path=Shapes.Round(new Rectangle(0,0,bounds.Width,bounds.Height),14))popup.Region=new Region(path);
        popup.Closed+=(s,e)=>Invalidate();
        popup.Show(bounds.Location);list.Focus();
    }
    void ClosePopup() { if(popup==null)return;ToolStripDropDown old=popup;popup=null;list=null;old.Close();old.Dispose(); }
    protected override AccessibleObject CreateAccessibilityInstance() { return new SelectAccessible(this); }
    sealed class SelectAccessible : ControlAccessibleObject {
        readonly ModernSelect owner;
        internal SelectAccessible(ModernSelect value):base(value) { owner=value; }
        public override string Value { get { return owner.Text; } set { } }
        public override string DefaultAction { get { return owner.Ui.T("Open"); } }
        public override AccessibleStates State { get { return base.State|AccessibleStates.Focusable|AccessibleStates.HasPopup|(owner.popup!=null&&owner.popup.Visible?AccessibleStates.Expanded:AccessibleStates.Collapsed); } }
        public override void DoDefaultAction() { owner.OpenPopup(); }
    }
    protected override void Dispose(bool disposing) { if(disposing)ClosePopup();base.Dispose(disposing); }
}

sealed class ChoiceList : Control {
    internal readonly string[] Items;
    internal UiText Ui=UiText.All[15];
    internal Color Accent=Color.Gold;
    internal int SelectedIndex,CursorIndex,TopIndex;
    int hovered=-1;bool dragging;
    internal event Action<int> CommitRequested;
    internal event Action CancelRequested;
    internal int RowHeight { get { return Math.Max(32,Font.Height+16); } }
    internal int VisibleRows { get { return Math.Max(1,(Height-16)/RowHeight); } }
    internal ChoiceList(string[] items,int selected) {
        Items=items;SelectedIndex=selected;CursorIndex=Math.Max(0,selected);
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
        TabStop=true;AccessibleRole=AccessibleRole.List;Size=new Size(240,Math.Min(8,items.Length)*RowHeight+16);EnsureCursorVisible();
    }
    static Color Blend(Color a,Color b,float amount) { return Color.FromArgb((int)(a.R*(1-amount)+b.R*amount),(int)(a.G*(1-amount)+b.G*amount),(int)(a.B*(1-amount)+b.B*amount)); }
    internal Rectangle ItemBounds(int index) { return new Rectangle(7,8+(index-TopIndex)*RowHeight,Width-(Items.Length>VisibleRows?24:14),RowHeight-3); }
    internal void EnsureCursorVisible() {
        if(Items==null)return;
        if(CursorIndex<TopIndex)TopIndex=CursorIndex;
        if(CursorIndex>=TopIndex+VisibleRows)TopIndex=CursorIndex-VisibleRows+1;
        TopIndex=Math.Max(0,Math.Min(TopIndex,Math.Max(0,Items.Length-VisibleRows)));Invalidate();
    }
    internal bool HandleKey(Keys key) {
        switch(key&Keys.KeyCode) {
            case Keys.Up:CursorIndex=Math.Max(0,CursorIndex-1);break;
            case Keys.Down:CursorIndex=Math.Min(Items.Length-1,CursorIndex+1);break;
            case Keys.Home:CursorIndex=0;break;
            case Keys.End:CursorIndex=Items.Length-1;break;
            case Keys.PageUp:CursorIndex=Math.Max(0,CursorIndex-VisibleRows);break;
            case Keys.PageDown:CursorIndex=Math.Min(Items.Length-1,CursorIndex+VisibleRows);break;
            case Keys.Enter:case Keys.Space:Commit(CursorIndex);return true;
            case Keys.Escape:case Keys.Tab:if(CancelRequested!=null)CancelRequested();return true;
            default:return false;
        }
        EnsureCursorVisible();return true;
    }
    internal void Commit(int index) { if(index>=0 && index<Items.Length && CommitRequested!=null)CommitRequested(index); }
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData) { return HandleKey(keyData)||base.ProcessCmdKey(ref msg,keyData); }
    protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e);EnsureCursorVisible(); }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e);if(dragging) { ScrollTo(e.Y);return; }hovered=(e.Y-8)/RowHeight+TopIndex;if(e.Y<8 || hovered>=Items.Length)hovered=-1;Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e);hovered=-1;Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
        if(Items.Length>VisibleRows && e.X>=Width-18) { dragging=true;Capture=true;ScrollTo(e.Y);return; }
        int index=(e.Y-8)/RowHeight+TopIndex;if(e.Y>=8 && index<TopIndex+VisibleRows)Commit(index);
    }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e);dragging=false;Capture=false; }
    protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e);TopIndex=Math.Max(0,Math.Min(Math.Max(0,Items.Length-VisibleRows),TopIndex-(e.Delta>0?3:-3)));Invalidate(); }
    void ScrollTo(int y) { TopIndex=Math.Max(0,Math.Min(Items.Length-VisibleRows,(int)((Items.Length-VisibleRows)*Math.Max(0,Math.Min(1,(y-8)/(double)Math.Max(1,Height-16))))));Invalidate(); }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.Clear(BackColor);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using(GraphicsPath outer=Shapes.Round(new Rectangle(1,1,Width-3,Height-3),13))using(Pen pen=new Pen(Blend(BackColor,ForeColor,.3f)))e.Graphics.DrawPath(pen,outer);
        for(int index=TopIndex;index<Math.Min(Items.Length,TopIndex+VisibleRows);index++) {
            Rectangle rect=ItemBounds(index);bool chosen=index==SelectedIndex,cursor=index==CursorIndex;
            if(chosen||cursor||index==hovered)using(GraphicsPath row=Shapes.Round(rect,9)) {
                using(Brush fill=new SolidBrush(Blend(BackColor,Accent,chosen?.14f:.07f)))e.Graphics.FillPath(fill,row);
                if(cursor)using(Pen pen=new Pen(Accent,1.2f))e.Graphics.DrawPath(pen,row);
            }
            TextRenderer.DrawText(e.Graphics,Items[index],Font,new Rectangle(rect.X+12,rect.Y,rect.Width-38,rect.Height),chosen?Accent:ForeColor,(RightToLeft==RightToLeft.Yes?TextFormatFlags.Right|TextFormatFlags.RightToLeft:TextFormatFlags.Left)|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
            if(chosen)TextRenderer.DrawText(e.Graphics,"✓",Font,new Rectangle(rect.Right-26,rect.Y,22,rect.Height),Accent,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
        if(Items.Length>VisibleRows) {
            int height=Math.Max(22,(Height-20)*VisibleRows/Items.Length),y=10+(Height-20-height)*TopIndex/Math.Max(1,Items.Length-VisibleRows);
            using(GraphicsPath thumb=Shapes.Round(new Rectangle(Width-12,y,4,height),2))using(Brush brush=new SolidBrush(Blend(BackColor,ForeColor,.45f)))e.Graphics.FillPath(brush,thumb);
        }
    }
    protected override AccessibleObject CreateAccessibilityInstance() { return new ListAccessible(this); }
    sealed class ListAccessible : ControlAccessibleObject {
        readonly ChoiceList owner;
        internal ListAccessible(ChoiceList value):base(value) { owner=value; }
        public override int GetChildCount() { return owner.Items.Length; }
        public override AccessibleObject GetChild(int index) { return index>=0 && index<owner.Items.Length?new ItemAccessible(owner,index):null; }
    }
    sealed class ItemAccessible : AccessibleObject {
        readonly ChoiceList owner;readonly int index;
        internal ItemAccessible(ChoiceList value,int item) { owner=value;index=item; }
        public override string Name { get { return owner.Items[index]; } set { } }
        public override AccessibleRole Role { get { return AccessibleRole.ListItem; } }
        public override AccessibleStates State { get { return AccessibleStates.Selectable|(index==owner.SelectedIndex?AccessibleStates.Selected:AccessibleStates.None)|(index<owner.TopIndex || index>=owner.TopIndex+owner.VisibleRows?AccessibleStates.Offscreen:AccessibleStates.None); } }
        public override Rectangle Bounds { get { return owner.RectangleToScreen(owner.ItemBounds(index)); } }
        public override string DefaultAction { get { return owner.Ui.T("Select"); } }
        public override void DoDefaultAction() { owner.Commit(index); }
    }
}
