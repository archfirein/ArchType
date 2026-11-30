using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;

// Deterministic packaging of the supplied Archfire artwork, not a redrawn logo.
static class PrepareBranding {
    static GraphicsPath Rounded(RectangleF r,float radius) {
        float d=radius*2;var p=new GraphicsPath();p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
    }
    static Bitmap Resize(Image source,int size) {
        var result=new Bitmap(size,size,PixelFormat.Format32bppArgb);
        using(Graphics g=Graphics.FromImage(result)) { g.CompositingMode=CompositingMode.SourceCopy;g.CompositingQuality=CompositingQuality.HighQuality;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;using(var attr=new ImageAttributes()) { attr.SetWrapMode(WrapMode.TileFlipXY);g.DrawImage(source,new Rectangle(0,0,size,size),0,0,source.Width,source.Height,GraphicsUnit.Pixel,attr); } }
        return result;
    }
    static byte[] IconFrame(Bitmap frame,int size) {
        using(var memory=new MemoryStream()) {
            // Conventional Windows ICO layout: 256 px PNG, smaller ARGB DIBs.
            // This avoids the Framework's PNG-compressed 128 px decoding bug.
            if(size==256)frame.Save(memory,ImageFormat.Png);
            else using(var writer=new BinaryWriter(memory,System.Text.Encoding.UTF8,true)) {
                int stride=((size+31)/32)*4;
                writer.Write(40);writer.Write(size);writer.Write(size*2);writer.Write((short)1);writer.Write((short)32);writer.Write(0);writer.Write(size*size*4);writer.Write(0);writer.Write(0);writer.Write(0);writer.Write(0);
                for(int y=size-1;y>=0;y--)for(int x=0;x<size;x++) { Color c=frame.GetPixel(x,y);writer.Write(c.B);writer.Write(c.G);writer.Write(c.R);writer.Write(c.A); }
                for(int y=size-1;y>=0;y--) { byte[] mask=new byte[stride];for(int x=0;x<size;x++)if(frame.GetPixel(x,y).A==0)mask[x/8]|=(byte)(128>>(x%8));writer.Write(mask); }
            }
            return memory.ToArray();
        }
    }
    static void Main(string[] args) {
        string root=args.Length>0?args[0]:AppDomain.CurrentDomain.BaseDirectory;
        using(var source=new Bitmap(Path.Combine(root,"branding-source.png")))using(var oldSource=new Bitmap(Path.Combine(root,"branding-mini-source.png")))using(var cutout=new Bitmap(source.Width,source.Height,PixelFormat.Format32bppArgb)) {
            int left=source.Width,top=source.Height,right=0,bottom=0;
            for(int y=0;y<source.Height;y++)for(int x=0;x<source.Width;x++) {
                Color c=source.GetPixel(x,y);int min=Math.Min(c.R,Math.Min(c.G,c.B)),max=Math.Max(c.R,Math.Max(c.G,c.B));
                if(min>=210 && max-min<40)continue;
                cutout.SetPixel(x,y,c);left=Math.Min(left,x);top=Math.Min(top,y);right=Math.Max(right,x);bottom=Math.Max(bottom,y);
            }
            Rectangle crop=Rectangle.FromLTRB(left,top,right+1,bottom+1);
            using(var tile=new Bitmap(1024,1024,PixelFormat.Format32bppArgb)) {
                using(Graphics g=Graphics.FromImage(tile))using(GraphicsPath shape=Rounded(new RectangleF(2,2,1020,1020),245))using(var fill=new LinearGradientBrush(new Rectangle(0,0,1024,1024),oldSource.GetPixel(0,0),oldSource.GetPixel(oldSource.Width-1,oldSource.Height-1),90)) {
                    g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                    g.FillPath(fill,shape);g.SetClip(shape);
                    float width=1024*.89f,height=width*crop.Height/crop.Width;
                    g.DrawImage(cutout,new RectangleF((1024-width)/2,(1024-height)/2,width,height),crop,GraphicsUnit.Pixel);
                }
                using(var header=Resize(tile,512))header.Save(Path.Combine(root,"archfire.png"),ImageFormat.Png);
                int[] sizes={16,20,24,32,40,48,64,128,256};var frames=new List<byte[]>();
                Directory.CreateDirectory(Path.Combine(root,"branding-frames"));
                foreach(int size in sizes)using(var frame=Resize(tile,size)) { frame.Save(Path.Combine(root,"branding-frames",size+".png"),ImageFormat.Png);frames.Add(IconFrame(frame,size)); }
                using(var stream=File.Create(Path.Combine(root,"ArchType.ico")))using(var writer=new BinaryWriter(stream)) {
                    writer.Write((short)0);writer.Write((short)1);writer.Write((short)sizes.Length);int offset=6+16*sizes.Length;
                    for(int i=0;i<sizes.Length;i++) { int size=sizes[i];writer.Write((byte)(size==256?0:size));writer.Write((byte)(size==256?0:size));writer.Write((byte)0);writer.Write((byte)0);writer.Write((short)1);writer.Write((short)32);writer.Write(frames[i].Length);writer.Write(offset);offset+=frames[i].Length; }
                    foreach(byte[] frame in frames)writer.Write(frame);
                }
                Console.WriteLine("Source: "+source.Width+"x"+source.Height+"; emblem crop: "+crop+"; icon sizes: "+string.Join(",",sizes));
            }
        }
    }
}
