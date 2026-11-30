using System;using System.Drawing;using System.Text;using System.Windows.Forms;using System.Runtime.InteropServices;
// A real native editor remains behind the word surface. No password field,
// off-screen focus sink or global keyboard hook is used.
sealed class ImeTextBox : TextBox {
    internal bool IsComposing {get;private set;}
    internal string CompositionText {get;private set;}
    internal Func<Rectangle> CompositionAnchor;
    internal event EventHandler CompositionCommitted,CompositionUpdated;
    int compositionVersion;
    [StructLayout(LayoutKind.Sequential)]struct NativeRect {public int Left,Top,Right,Bottom;}
    [StructLayout(LayoutKind.Sequential)]struct CompositionForm {public uint Style;public Point Position;public NativeRect Area;}
    [StructLayout(LayoutKind.Sequential)]struct CandidateForm {public uint Index,Style;public Point Position;public NativeRect Area;}
    [DllImport("imm32.dll")]static extern IntPtr ImmGetContext(IntPtr window);
    [DllImport("imm32.dll")]static extern bool ImmReleaseContext(IntPtr window,IntPtr context);
    [DllImport("imm32.dll",CharSet=CharSet.Unicode)]static extern int ImmGetCompositionStringW(IntPtr context,uint index,byte[] buffer,uint length);
    [DllImport("imm32.dll")]static extern bool ImmSetCompositionWindow(IntPtr context,ref CompositionForm form);
    [DllImport("imm32.dll")]static extern bool ImmSetCandidateWindow(IntPtr context,ref CandidateForm form);
    [DllImport("imm32.dll")]static extern bool ImmNotifyIME(IntPtr context,uint action,uint index,uint value);
    internal void CancelComposition() {
        compositionVersion++;
        if(IsComposing && IsHandleCreated) {
            IntPtr context=ImmGetContext(Handle);
            if(context!=IntPtr.Zero)try {ImmNotifyIME(context,0x15,4,0);}finally{ImmReleaseContext(Handle,context);}
        }
        IsComposing=false;compositionVersion++;SetCompositionPreview("");
    }
    internal void SetCompositionPreview(string text){CompositionText=text??"";if(CompositionUpdated!=null)CompositionUpdated(this,EventArgs.Empty);}
    void ReadCompositionAndAnchor() {
        IntPtr context=ImmGetContext(Handle);if(context==IntPtr.Zero)return;
        try {
            if(CompositionAnchor!=null) {
                Rectangle rect=CompositionAnchor();var native=new NativeRect{Left=rect.Left,Top=rect.Top,Right=rect.Right,Bottom=rect.Bottom};
                var composition=new CompositionForm{Style=2,Position=rect.Location,Area=native};ImmSetCompositionWindow(context,ref composition);
                var candidate=new CandidateForm{Index=0,Style=0x80,Position=rect.Location,Area=native};ImmSetCandidateWindow(context,ref candidate);
            }
            int length=ImmGetCompositionStringW(context,8,null,0);
            if(length>0 && length<=65536) {byte[] bytes=new byte[length];int read=ImmGetCompositionStringW(context,8,bytes,(uint)length);SetCompositionPreview(read>0?Encoding.Unicode.GetString(bytes,0,read):"");}
            else SetCompositionPreview("");
        } finally {ImmReleaseContext(Handle,context);}
    }
    protected override void WndProc(ref Message m) {
        if(m.Msg==0x010D){compositionVersion++;IsComposing=true;}
        if(m.Msg==0x010E) {
            bool wasComposing=IsComposing;
            base.WndProc(ref m);IsComposing=false;SetCompositionPreview("");
            int version=compositionVersion;
            if(wasComposing&&IsHandleCreated&&!IsDisposed)BeginInvoke((Action)(()=>{if(!IsDisposed&&!IsComposing&&version==compositionVersion&&CompositionCommitted!=null)CompositionCommitted(this,EventArgs.Empty);}));return;
        }
        base.WndProc(ref m);
        if((m.Msg==0x010D||m.Msg==0x010F)&&IsComposing)ReadCompositionAndAnchor();
    }
}
