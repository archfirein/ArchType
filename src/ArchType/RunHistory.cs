using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

sealed class RunSample {
    internal readonly double Time, Net, Raw, Burst;
    internal readonly int Errors;
    internal RunSample(double time,double net,double raw,double burst,int errors) {
        Time=time;Net=net;Raw=raw;Burst=burst;Errors=errors;
    }
}

sealed class RunTimeline {
    readonly List<RunSample> samples=new List<RunSample>();
    double interval;
    int rawUnits,lastRawUnits,errors,pendingErrors;
    internal int Errors { get { return errors; } }
    internal double RawWpm(double duration) { return duration>0?rawUnits*12.0/duration:0; }

    internal void Reset() {
        samples.Clear();samples.Add(new RunSample(0,0,0,0,0));
        interval=1;rawUnits=lastRawUnits=errors=pendingErrors=0;
    }

    internal void RecordAttempt(string word,bool correct) {
        rawUnits+=LanguageData.Units(word)+1;
        if(!correct){errors++;pendingErrors++;}
    }

    internal void Sample(double time,int correctUnits,bool final=false) {
        time=Math.Max(0,time);
        RunSample previous=samples[samples.Count-1];
        if(!final && time-previous.Time<interval)return;
        double net=time>0?correctUnits*12.0/time:0;
        if(time<=previous.Time) {
            samples[samples.Count-1]=new RunSample(previous.Time,net,RawWpm(time),previous.Burst,previous.Errors+pendingErrors);
        } else {
            double burst=(rawUnits-lastRawUnits)*12.0/Math.Max(1,time-previous.Time);
            samples.Add(new RunSample(time,net,RawWpm(time),burst,pendingErrors));
        }
        lastRawUnits=rawUnits;pendingErrors=0;
        if(samples.Count>720) {
            // Keep the end of each pair and its total errors on very long rounds.
            for(int source=2,destination=1;source<samples.Count;source+=2,destination++) {
                RunSample latest=samples[source],older=samples[source-1];
                samples[destination]=new RunSample(latest.Time,latest.Net,latest.Raw,(latest.Burst+older.Burst)/2,latest.Errors+older.Errors);
            }
            samples.RemoveRange((samples.Count+1)/2,samples.Count-(samples.Count+1)/2);
            interval*=2;
        }
    }

    internal RunSample[] Snapshot() { return samples.ToArray(); }
}

sealed class RunResult {
    internal Guid Id;
    internal DateTime CompletedUtc;
    internal int Language, Mode, Goal, Level, HitCount, AttemptCount;
    internal bool Review, Numbers, Punctuation;
    internal double Duration, Net, Raw;
    internal double Accuracy { get { return AttemptCount>0?100.0*HitCount/AttemptCount:0; } }
    internal string RecordKey {
        get { return string.Join("/",Language,Mode,Goal,Level,Numbers,Punctuation); }
    }
    internal static string FormatDuration(double seconds) {
        TimeSpan t=TimeSpan.FromSeconds(Math.Max(0,seconds));
        return ((int)t.TotalMinutes).ToString("00",CultureInfo.InvariantCulture)+":"+t.Seconds.ToString("00",CultureInfo.InvariantCulture);
    }
    internal string DisplayMode(UiText ui) {
        if(Review)return ui.T("MistakePractice")+" · "+Goal;
        if(Mode==2)return ui.T("Beginner")+" "+(Level+1)+" · "+Goal+" "+ui.T("Seconds");
        string text=Mode==0?ui.T("Time")+" "+Goal+" "+ui.T("Seconds"):ui.T("Words")+" "+Goal;
        if(Numbers)text+=" + "+ui.T("Numbers");
        if(Punctuation)text+=" + "+ui.T("Function");
        return text;
    }
}

sealed class RunHistory {
    static readonly CultureInfo Invariant=CultureInfo.InvariantCulture;
    readonly string path;
    readonly List<RunResult> recent=new List<RunResult>();
    readonly Dictionary<string,RunResult> records=new Dictionary<string,RunResult>();
    internal IEnumerable<RunResult> Recent(bool review) { return recent.Where(item=>item.Review==review); }
    internal IEnumerable<RunResult> Records { get { return records.Values.OrderByDescending(item=>item.CompletedUtc); } }
    internal static string DefaultPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ArchType","history.tsv"); } }

    internal RunHistory(string historyFile) { path=historyFile;Read(); }

    void Merge(RunResult item,bool recentItem) {
        if(recentItem && !recent.Any(result=>result.Id==item.Id))recent.Add(item);
        if(item.Review || item.AttemptCount==0)return;
        RunResult old;
        if(!records.TryGetValue(item.RecordKey,out old) || item.Net>old.Net || item.Net==old.Net && item.Accuracy>old.Accuracy)
            records[item.RecordKey]=item;
    }

    void SortAndTrim() {
        RunResult[] ordered=recent.OrderByDescending(item=>item.CompletedUtc).GroupBy(item=>item.Review).SelectMany(group=>group.Take(10)).ToArray();
        recent.Clear();recent.AddRange(ordered);
    }

    internal bool Add(RunResult item) {
        Merge(item,true);SortAndTrim();
        if(path==null)return true;
        string mutexName;
        using(var sha=SHA256.Create())mutexName="Local\\ArchTypeHistory-"+Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(Path.GetFullPath(path).ToUpperInvariant()))).Replace('/','_');
        try {
            using(var mutex=new Mutex(false,mutexName)) {
                bool held;
                try { held=mutex.WaitOne(350); }
                catch(AbandonedMutexException) { held=true; }
                if(!held)return false;
                try { Read();Write(); }
                finally { mutex.ReleaseMutex(); }
            }
            return true;
        } catch(IOException) { return false; }
        catch(UnauthorizedAccessException) { return false; }
    }

    void Read() {
        if(path==null)return;
        try {
            foreach(string line in File.ReadLines(path)) {
                string[] fields=line.Split('\t');RunResult item;
                if(TryRead(fields,out item))Merge(item,fields[0]=="R");
            }
        } catch(IOException) { }
        catch(UnauthorizedAccessException) { }
        SortAndTrim();
    }

    void Write() {
        string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        try {
            File.WriteAllLines(temporary,recent.Select(item=>Serialize(item,"R")).Concat(records.Values.Select(item=>Serialize(item,"B"))));
            if(File.Exists(path))File.Replace(temporary,path,null);else File.Move(temporary,path);
        } finally { if(File.Exists(temporary))File.Delete(temporary); }
    }

    static string Serialize(RunResult item,string prefix) {
        return string.Join("\t",prefix,item.Id.ToString("N"),item.CompletedUtc.Ticks.ToString(Invariant),item.Language,item.Mode,item.Goal,item.Level,
            Convert.ToInt32(item.Review),Convert.ToInt32(item.Numbers),Convert.ToInt32(item.Punctuation),item.HitCount,item.AttemptCount,
            item.Duration.ToString("R",Invariant),item.Net.ToString("R",Invariant),item.Raw.ToString("R",Invariant));
    }

    static bool TryRead(string[] f,out RunResult item) {
        item=new RunResult();long ticks;int review,numbers,punctuation;
        if(f.Length!=15 || f[0]!="R" && f[0]!="B" || !Guid.TryParseExact(f[1],"N",out item.Id) || !long.TryParse(f[2],NumberStyles.None,Invariant,out ticks) || ticks<0 || ticks>DateTime.MaxValue.Ticks)return false;
        if(!ReadInt(f[3],0,UiText.Names.Length-1,out item.Language) || !ReadInt(f[4],0,2,out item.Mode) || !ReadInt(f[5],1,int.MaxValue,out item.Goal) || !ReadInt(f[6],0,6,out item.Level))return false;
        if(!ReadInt(f[7],0,1,out review) || !ReadInt(f[8],0,1,out numbers) || !ReadInt(f[9],0,1,out punctuation) || !ReadInt(f[11],0,int.MaxValue,out item.AttemptCount) || !ReadInt(f[10],0,item.AttemptCount,out item.HitCount))return false;
        if(!ReadNumber(f[12],out item.Duration) || item.Duration>int.MaxValue || !ReadNumber(f[13],out item.Net) || !ReadNumber(f[14],out item.Raw))return false;
        item.CompletedUtc=new DateTime(ticks,DateTimeKind.Utc);item.Review=review==1;item.Numbers=numbers==1;item.Punctuation=punctuation==1;
        return true;
    }

    static bool ReadInt(string text,int min,int max,out int result) {
        return int.TryParse(text,NumberStyles.None,Invariant,out result) && result>=min && result<=max;
    }

    static bool ReadNumber(string text,out double result) {
        return double.TryParse(text,NumberStyles.Float,Invariant,out result) && !double.IsInfinity(result) && result>=0;
    }
}
