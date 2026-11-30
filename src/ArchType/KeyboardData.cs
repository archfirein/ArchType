using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Globalization;
sealed class KeySpec {
 internal int Scan;internal string[] Values;internal string Finger;
 internal string Base {get{return Values[0].Replace("\uFFFF","");}}
}
sealed class KeyMatch {internal KeySpec Key;internal int Layer;}
sealed class LayoutSpec {
 internal string Id,Name;internal bool Ime;internal readonly List<KeySpec> Keys=new List<KeySpec>();
 internal KeyMatch Match(string text){if(text==" ")return new KeyMatch{Key=new KeySpec{Scan=57,Finger="Thumb",Values=new[]{" ","","",""}}};if(Ime&&text.Any(c=>c>127))return null;foreach(var k in Keys)for(int i=0;i<4;i++)if(k.Values[i]==text && text.Length>0)return new KeyMatch{Key=k,Layer=i};return null;}
 internal string At(int scan){var k=Keys.FirstOrDefault(x=>x.Scan==scan);return k==null?"":k.Base;}
}
static class KeyboardData {
 internal static readonly LayoutSpec[] Layouts=Load();
 static string Decode(string hex){return hex.Length==0?"":new string(hex.Split('-').Select(x=>(char)Convert.ToInt32(x,16)).ToArray());}
 internal static string Finger(int scan){if(new[]{16,30,44,2,41,86}.Contains(scan))return "LP";if(new[]{17,31,45,3}.Contains(scan))return "LR";if(new[]{18,32,46,4}.Contains(scan))return "LM";if(new[]{19,20,33,34,47,48,5,6}.Contains(scan))return "LI";if(new[]{21,22,35,36,49,50,7,8}.Contains(scan))return "RI";if(new[]{23,37,51,9}.Contains(scan))return "RM";if(new[]{24,38,52,10}.Contains(scan))return "RR";return "RP";}
 static LayoutSpec[] Load(){var maps=new Dictionary<string,List<KeySpec>>();using(var s=typeof(KeyboardData).Assembly.GetManifestResourceStream("keyboard-data.txt"))using(var r=new StreamReader(s)){string line;while((line=r.ReadLine())!=null){if(line.StartsWith("#")||line.Length==0)continue;var a=line.Split('|');if(!maps.ContainsKey(a[0]))maps[a[0]]=new List<KeySpec>();int scan=Convert.ToInt32(a[1],16);maps[a[0]].Add(new KeySpec{Scan=scan,Finger=Finger(scan),Values=a.Skip(2).Select(Decode).ToArray()});}}
 string[] ids={"00000409","00000409","00000439","0000040A","0000040C","00000401","00020445","00000816","00000419","00000420","00000409","00000407","00000409","00000446","MBSindhi","0000041F"};
 string[] names={"US · QWERTY","Microsoft Pinyin · QWERTY","Devanagari INSCRIPT","Spanish · Spain","French · AZERTY (legacy)","Arabic 101","Bangla INSCRIPT · India","Portuguese · Portugal","Russian · JCUKEN","Windows Urdu","US · Indonesian","German · QWERTZ","Microsoft IME · Romaji / US","Punjabi · Gurmukhi INSCRIPT","Keyman MBSindhi","Turkish Q"};
 var sindhi=new List<KeySpec>();int[][] scans={Enumerable.Range(16,12).Concat(new[]{43}).ToArray(),Enumerable.Range(30,11).ToArray(),Enumerable.Range(44,10).ToArray()};string[][] b={"ق ص ي ر ت ٿ ع ڳ و پ ڇ چ ڍ".Split(' '),"ا س د ف گ ه ج ڪ ل ک ڱ".Split(' '),"ز خ ط ڀ ب ن م ، . ئ".Split(' ')};string[][] sh={"َ ض ِ ڙ ٽ ث غ ھ ُ ڦ ڃ ڄ ٺ".Split(' '),"آ ش ڊ ڦ گھ ح جھ ۡ : ؛ ـ".Split(' '),"ذ ّ ظ ء ٻ ڻ ۾ “ ” ؟".Split(' ')};for(int row=0;row<3;row++)for(int col=0;col<scans[row].Length;col++)sindhi.Add(new KeySpec{Scan=scans[row][col],Finger=Finger(scans[row][col]),Values=new[]{b[row][col],sh[row][col],"",""}});int[] topScans=new[]{41}.Concat(Enumerable.Range(2,12)).ToArray();string[] topBase="’ 1 2 3 4 5 6 7 8 9 0 ڏ ڌ".Split(' '),topShift="‘ ! ٰ ءِ ءَ ءُ ءٌ ۽ * ) ( _ +".Split(' ');for(int c=0;c<topScans.Length;c++)sindhi.Add(new KeySpec{Scan=topScans[c],Finger=Finger(topScans[c]),Values=new[]{topBase[c],topShift[c],"",""}});maps["MBSindhi"]=sindhi;
 return ids.Select((id,i)=>new LayoutSpec{Id=id,Name=names[i],Ime=i==1||i==12}).Select((l,i)=>{l.Keys.AddRange(maps[ids[i]]);return l;}).ToArray();}
 internal static string[] Lesson(int language,int level,LanguageSpec spec){var layout=Layouts[language];if(level==6)return spec.Words;
 if(language==1)return new[]{"f j fj jf","a o e i u ü","b p m f bo po mo fo","d t n l de te ne le","g k h j q x ge ke he ji qi xi","zh ch sh r z c s zhi chi shi ri zi ci si"}[level].Split(' ');
 if(language==12)return new[]{"f j fj jf","a i u e o","ka ki ku ke ko","sa shi su se so","ta chi tsu te to","na ni nu ne no ha hi fu he ho"}[level].Split(' ');
 int[][] stages={new[]{33,36},new[]{30,31,32,33},new[]{36,37,38,39,40},Enumerable.Range(30,11).ToArray(),Enumerable.Range(16,12).ToArray(),Enumerable.Range(44,10).Concat(new[]{86}).ToArray()};
 var letters=new List<string>();foreach(int scan in stages[level]){var k=layout.Keys.FirstOrDefault(x=>x.Scan==scan);if(k==null)continue;string v=k.Values.FirstOrDefault(x=>x.Length>0 && !x.Contains('\uFFFF') && char.IsLetter(x,0) && LanguageData.IsLetterPractice(x));if(v!=null)letters.Add(v);}if(letters.Count==0)letters.AddRange(spec.Beginner.Split(' '));return letters.Concat(letters.Select((x,i)=>x+letters[(i+1)%letters.Count])).Distinct().ToArray();}
}
