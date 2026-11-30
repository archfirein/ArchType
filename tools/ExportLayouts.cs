using System;using System.IO;using System.Text;using System.Linq;using System.Collections.Generic;using System.Runtime.InteropServices;using System.Security.Cryptography;
// Read-only extraction of character tables from signed, local Windows keyboard DLLs.
// No LoadKeyboardLayout/ActivateKeyboardLayout, installation or input-setting API.
static class ExportLayouts {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr LoadLibraryEx(string file,IntPtr zero,uint flags);
 [DllImport("kernel32.dll")]static extern IntPtr GetProcAddress(IntPtr m,string name);
 [DllImport("kernel32.dll")]static extern bool FreeLibrary(IntPtr m);
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate IntPtr Descriptor();
 static string Hex(string s){return string.Join("-",s.Select(c=>((int)c).ToString("X4")));}
 static string CharAt(IntPtr chars,int row,int col,int stride){int v=(ushort)Marshal.ReadInt16(chars,row*stride+2+col*2);if(v==0xF001 && Marshal.ReadByte(chars,(row+1)*stride)==255)return "\uFFFF"+(char)(ushort)Marshal.ReadInt16(chars,(row+1)*stride+2+col*2);return v>=32&&v<0xF000?((char)v).ToString():"";}
 [StructLayout(LayoutKind.Sequential)]struct Tables {public IntPtr Mods,Wchars,Dead,Names,ExtNames,DeadNames,Scan;public byte MaxScan;public IntPtr E0,E1;public uint Flags;public byte MaxLigature,LigatureSize;public IntPtr Ligatures;}
 static string Ligature(Tables table,int vk,int mod){if(table.Ligatures==IntPtr.Zero||table.MaxLigature==0)return "";for(int i=0;i<256;i++){int start=i*table.LigatureSize,v=Marshal.ReadByte(table.Ligatures,start);if(v==0)break;if(v!=vk || (ushort)Marshal.ReadInt16(table.Ligatures,start+2)!=mod)continue;string value="";for(int c=0;c<table.MaxLigature;c++){int ch=(ushort)Marshal.ReadInt16(table.Ligatures,start+4+c*2);if(ch==0||ch==0xF000)break;value+=(char)ch;}return value;}return "";}
 static void Main(string[] args){
  string root=AppDomain.CurrentDomain.BaseDirectory;var lines=new List<string>{"# Windows keyboard tables: id|scan|base|Shift|AltGr|ShiftAltGr (UTF-16 hex). Extracted without changing input settings."};var provenance=new List<string>();
  string[] specs={"00000409:kbdus.dll","0000041F:kbdtuq.dll","0000040C:kbdfr.dll","00000407:kbdgr.dll","0000040A:kbdsp.dll","00000816:kbdpo.dll","00000419:kbdru.dll","00000401:kbda1.dll","00000420:kbdurdu.dll","00000439:kbdindev.dll","00020445:kbdinbe2.dll","00000446:kbdinpun.dll","00000411:kbdjpn.dll"};
  foreach(string spec in specs){string[] a=spec.Split(':');string path=Path.Combine(Environment.SystemDirectory,a[1]);IntPtr module=LoadLibraryEx(path,IntPtr.Zero,1);if(module==IntPtr.Zero)throw new Exception(path);
   try{IntPtr export=GetProcAddress(module,"KbdLayerDescriptor");if(export==IntPtr.Zero)throw new Exception("No descriptor: "+path);IntPtr table=((Descriptor)Marshal.GetDelegateForFunctionPointer(export,typeof(Descriptor)))();
    Tables descriptor=(Tables)Marshal.PtrToStructure(table,typeof(Tables));IntPtr modifiers=Marshal.ReadIntPtr(table),tables=Marshal.ReadIntPtr(table,IntPtr.Size),scanTable=Marshal.ReadIntPtr(table,IntPtr.Size*6);int maxScan=Marshal.ReadByte(table,IntPtr.Size*7);int maxBits=(ushort)Marshal.ReadInt16(modifiers,IntPtr.Size);int[] bits={0,1,6,7};var map=new Dictionary<int,string[]>();
    for(int t=0;t<30;t++){IntPtr rowTable=Marshal.ReadIntPtr(tables,t*(IntPtr.Size==8?16:8));if(rowTable==IntPtr.Zero)break;int n=Marshal.ReadByte(tables,t*(IntPtr.Size==8?16:8)+IntPtr.Size),stride=Marshal.ReadByte(tables,t*(IntPtr.Size==8?16:8)+IntPtr.Size+1);if(stride<4||stride>64)throw new Exception("Bad table");
     for(int row=0;row<400;row++){int vk=Marshal.ReadByte(rowTable,row*stride);if(vk==0)break;if(vk==255)continue;string[] vals=new string[4];for(int state=0;state<4;state++){int mod=bits[state]<=maxBits?Marshal.ReadByte(modifiers,IntPtr.Size+2+bits[state]):255;vals[state]=mod<n?((ushort)Marshal.ReadInt16(rowTable,row*stride+2+mod*2)==0xF002?Ligature(descriptor,vk,mod):CharAt(rowTable,row,mod,stride)):"";}if(!map.ContainsKey(vk))map.Add(vk,vals);}
    }
    for(int scan=1;scan<maxScan;scan++){int vk=(ushort)Marshal.ReadInt16(scanTable,scan*2)&255;string[] vals;if(map.TryGetValue(vk,out vals))lines.Add(a[0]+"|"+scan.ToString("X2")+"|"+string.Join("|",vals.Select(Hex)));}
    using(var sha=SHA256.Create())provenance.Add(a[0]+" "+a[1]+" "+BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","")+" "+System.Diagnostics.FileVersionInfo.GetVersionInfo(path).FileVersion);
   }finally{FreeLibrary(module);}
  }
  File.WriteAllLines(Path.Combine(root,"keyboard-data.txt"),lines,Encoding.UTF8);File.WriteAllLines(Path.Combine(root,"keyboard-provenance.txt"),provenance,Encoding.UTF8);Console.WriteLine(lines.Count+" rows exported");
 }
}
