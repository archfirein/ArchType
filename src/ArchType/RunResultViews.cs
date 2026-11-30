using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

sealed class RunChart : Control {
    RunSample[] samples=new RunSample[0];
    RunResult result;
    int hover=-1;
    internal UiText Ui=UiText.All[15];
    internal Color Accent, Error;

    internal RunChart() {
        DoubleBuffered=true;TabStop=false;AccessibleRole=AccessibleRole.Chart;
        SetStyle(ControlStyles.ResizeRedraw,true);
    }

    internal void SetResult(RunResult value,RunSample[] timeline) {
        result=value;samples=timeline;hover=-1;
        AccessibleName=Ui.T("Finished")+" · "+Ui.T("Wpm")+" "+Number(result.Net)+" · "+Ui.T("Accuracy")+" "+Number(result.Accuracy)+"% · "+Ui.T("RawSpeed")+" "+Number(result.Raw);
        Invalidate();
    }

    string Number(double value) { return value.ToString("0.#",Ui.Culture); }
    Rectangle Plot {
        get {
            int left=Math.Min(194,ClientSize.Width/3)+24;
            return new Rectangle(left,25,Math.Max(1,ClientSize.Width-left-48),Math.Max(1,ClientSize.Height-90));
        }
    }

    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;g.Clear(Parent==null?BackColor:Parent.BackColor);
        if(result==null || samples.Length==0 || Width<300 || Height<170)return;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var card=Shapes.Round(new Rectangle(0,0,Width-1,Height-1),18))
        using(var surface=new SolidBrush(BackColor))g.FillPath(surface,card);

        Rectangle plot=Plot;
        DrawSummary(g,plot.Left-34);
        double seconds=Math.Max(1,result.Duration);
        double peak=Math.Max(20,samples.Max(p=>Math.Max(Math.Max(p.Net,p.Raw),p.Burst)));
        double step=Math.Pow(10,Math.Floor(Math.Log10(peak/4)));
        double speedLimit=Math.Ceiling(peak/(step*4))*step*4;
        int errorLimit=Math.Max(1,samples.Max(p=>p.Errors));
        Func<double,float> x=time=>plot.Left+(float)(time/seconds)*plot.Width;
        Func<double,float> y=speed=>plot.Bottom-(float)(speed/speedLimit)*plot.Height;

        using(var grid=new Pen(Color.FromArgb(38,ForeColor))) {
            for(int tick=0;tick<=4;tick++) {
                int gy=plot.Bottom-plot.Height*tick/4;
                g.DrawLine(grid,plot.Left,gy,plot.Right,gy);
                Draw(g,Number(speedLimit*tick/4),new Rectangle(plot.Left-49,gy-9,42,19),ForeColor,TextFormatFlags.Right);
            }
            for(int tick=0;tick<=4;tick++) {
                int gx=plot.Left+plot.Width*tick/4;
                g.DrawLine(grid,gx,plot.Top,gx,plot.Bottom);
                Draw(g,Number(seconds*tick/4),new Rectangle(gx-30,plot.Bottom+7,60,20),ForeColor,TextFormatFlags.HorizontalCenter);
            }
        }
        Draw(g,errorLimit.ToString(Ui.Culture),new Rectangle(plot.Right+8,plot.Top-9,34,19),Error);
        Draw(g,"0",new Rectangle(plot.Right+8,plot.Bottom-9,34,19),Error);
        using(var burstPen=new Pen(Color.FromArgb(108,ForeColor),1.4f))
        using(var rawPen=new Pen(Color.FromArgb(180,ForeColor),1.7f){DashStyle=DashStyle.Dash})
        using(var netPen=new Pen(Accent,2.5f))
        using(var errorPen=new Pen(Error,2)) {
            DrawLine(g,burstPen,samples.Select(p=>new PointF(x(p.Time),y(p.Burst))).ToArray());
            DrawLine(g,rawPen,samples.Select(p=>new PointF(x(p.Time),y(p.Raw))).ToArray());
            DrawLine(g,netPen,samples.Select(p=>new PointF(x(p.Time),y(p.Net))).ToArray());
            foreach(RunSample point in samples.Where(p=>p.Errors>0)) {
                float px=x(point.Time),py=plot.Bottom-(float)point.Errors/errorLimit*plot.Height;
                g.DrawLine(errorPen,px-3,py-3,px+3,py+3);g.DrawLine(errorPen,px+3,py-3,px-3,py+3);
            }
        }
        DrawLegend(g,plot);
        if(hover>=0)DrawHover(g,plot,samples[hover],x(samples[hover].Time));
    }

    void DrawSummary(Graphics g,int width) {
        int anchor=20;
        Draw(g,Ui.T("Wpm"),new Rectangle(anchor,24,width,22),ForeColor);
        Draw(g,Ui.T("Accuracy"),new Rectangle(anchor,95,width,22),ForeColor);
        using(var large=new Font(Font.FontFamily,Font.Size*2.7f,FontStyle.Bold)) {
            TextRenderer.DrawText(g,Number(result.Net),large,new Rectangle(anchor,44,width,48),Accent,TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g,Number(result.Accuracy)+"%",large,new Rectangle(anchor,115,width,48),Accent,TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
        }
        Draw(g,Ui.T("RawSpeed")+" "+Number(result.Raw),new Rectangle(anchor,176,width,20),ForeColor);
        Draw(g,Ui.T("Elapsed")+" "+RunResult.FormatDuration(result.Duration),new Rectangle(anchor,198,width,20),ForeColor);
    }

    void DrawLegend(Graphics g,Rectangle plot) {
        string[] labels={Ui.T("Wpm"),Ui.T("RawSpeed"),Ui.T("BurstSpeed"),Ui.T("Errors")};
        Color[] colors={Accent,ForeColor,Color.FromArgb(155,ForeColor),Error};
        int width=plot.Width/4;
        for(int i=0;i<labels.Length;i++) {
            int left=plot.Left+width*i;
            using(var brush=new SolidBrush(colors[i]))g.FillRectangle(brush,left,plot.Bottom+40,10,3);
            Draw(g,labels[i],new Rectangle(left+15,plot.Bottom+31,width-16,21),ForeColor);
        }
        Draw(g,Ui.T("Seconds"),new Rectangle(plot.Right+8,plot.Bottom+7,34,20),ForeColor);
    }

    void DrawHover(Graphics g,Rectangle plot,RunSample point,float cursorX) {
        using(var pen=new Pen(Color.FromArgb(150,ForeColor)))g.DrawLine(pen,cursorX,plot.Top,cursorX,plot.Bottom);
        string[] rows={Number(point.Time)+" "+Ui.T("Seconds"),Ui.T("Wpm")+" "+Number(point.Net),Ui.T("RawSpeed")+" "+Number(point.Raw),Ui.T("BurstSpeed")+" "+Number(point.Burst),Ui.T("Errors")+" "+point.Errors};
        int width=rows.Max(row=>TextRenderer.MeasureText(g,row,Font).Width)+22;
        int top=plot.Top+12,height=rows.Length*21+10;
        int left=(int)cursorX+10;if(left+width>plot.Right)left=Math.Max(plot.Left,(int)cursorX-width-10);
        using(var rect=Shapes.Round(new Rectangle(left,top,width,height),8))
        using(var fill=new SolidBrush(Parent.BackColor))
        using(var border=new Pen(Color.FromArgb(90,ForeColor))) {g.FillPath(fill,rect);g.DrawPath(border,rect);}
        for(int i=0;i<rows.Length;i++)Draw(g,rows[i],new Rectangle(left+9,top+4+i*21,width-16,21),i==0?Accent:ForeColor);
    }

    void Draw(Graphics g,string text,Rectangle bounds,Color color,TextFormatFlags side=TextFormatFlags.Left) {
        TextRenderer.DrawText(g,text,Font,bounds,color,side|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
    }

    static void DrawLine(Graphics g,Pen pen,PointF[] points) {
        if(points.Length>1)g.DrawLines(pen,points);
        else if(points.Length==1)g.DrawEllipse(pen,points[0].X-2,points[0].Y-2,4,4);
    }

    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e);
        Rectangle plot=Plot;int next=-1;
        if(plot.Contains(e.Location) && samples.Length>0) {
            double time=(double)(e.X-plot.Left)/plot.Width*Math.Max(1,result.Duration);
            double distance=double.MaxValue;
            for(int index=0;index<samples.Length;index++) {
                double delta=Math.Abs(samples[index].Time-time);
                if(delta<distance){distance=delta;next=index;}
            }
        }
        if(hover!=next){hover=next;Invalidate();}
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e);hover=-1;Invalidate(); }
}

sealed class RunHistoryDialog : Form {
    readonly ModernSelect section=new ModernSelect();
    readonly DataGridView table=new DataGridView();
    readonly Label empty=new Label { TextAlign=ContentAlignment.MiddleCenter };
    readonly RunHistory history;
    readonly UiText ui;

    internal RunHistoryDialog(UiText text,RunHistory results,Font font,Color background,Color foreground,Color surface,Color accent,bool rtl) {
        ui=text;history=results;
        Text=ui.T("History");Font=font;BackColor=background;ForeColor=foreground;
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        FormBorderStyle=FormBorderStyle.FixedDialog;StartPosition=FormStartPosition.CenterParent;
        ShowInTaskbar=false;MinimizeBox=MaximizeBox=false;ClientSize=new Size(752,421);
        RightToLeft=rtl?RightToLeft.Yes:RightToLeft.No;RightToLeftLayout=rtl;
        section.Ui=ui;section.Accent=accent;section.ForeColor=foreground;section.BackColor=surface;
        section.AccessibleName=ui.T("History");
        section.Items.AddRange(new object[]{ui.T("RecentRuns"),ui.T("Records"),ui.T("ReviewRuns")});
        section.SelectedIndex=0;section.SetBounds(20,18,320,36);Controls.Add(section);

        table.SetBounds(20,70,712,280);table.BackgroundColor=surface;table.BorderStyle=BorderStyle.None;
        table.EnableHeadersVisualStyles=false;table.RowHeadersVisible=false;table.ReadOnly=true;
        table.AllowUserToAddRows=table.AllowUserToDeleteRows=table.AllowUserToResizeRows=false;
        table.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;table.GridColor=background;
        table.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
        table.DefaultCellStyle=new DataGridViewCellStyle { BackColor=surface, ForeColor=foreground, SelectionBackColor=background, SelectionForeColor=accent };
        table.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle { BackColor=background, ForeColor=accent };
        table.RowTemplate.Height=25;
        AddColumn("Date",140);AddColumn("Language",96);AddColumn("TestType",180);AddColumn("Wpm",88);AddColumn("Accuracy",94);AddColumn("Elapsed",68);
        table.Columns[2].AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;
        Controls.Add(table);
        empty.Text=ui.T("NoResults");empty.Bounds=table.Bounds;Controls.Add(empty);

        var close=new RoundButton { Text=ui.T("Close"), DialogResult=DialogResult.Cancel, BackColor=surface };
        close.SetBounds(614,368,118,35);Controls.Add(close);CancelButton=close;
        section.SelectedIndexChanged+=(s,e)=>RefreshRows();RefreshRows();
    }

    void AddColumn(string key,int width) {
        table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText=ui.T(key), Width=width, SortMode=DataGridViewColumnSortMode.NotSortable });
    }

    void RefreshRows() {
        table.Rows.Clear();
        var items=section.SelectedIndex==1?history.Records:history.Recent(section.SelectedIndex==2);
        foreach(RunResult item in items) {
            table.Rows.Add(item.CompletedUtc.ToLocalTime().ToString("g",ui.Culture),UiText.Names[item.Language],item.DisplayMode(ui),item.Net.ToString("0.#",ui.Culture),item.Accuracy.ToString("0.#",ui.Culture)+"%",RunResult.FormatDuration(item.Duration));
        }
        table.ClearSelection();
        table.Visible=table.Rows.Count>0;empty.Visible=table.Rows.Count==0;
    }
}
