using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using RimWorld;
using Verse;

namespace GeopoliticalWarfare.Integration;

// Dedicated, bounded, asynchronous audit sink. Logging must never change a GWP decision.
internal static class AuditLog
{
    private const int MaxQueuedRecords=16384;
    private const int MaxFileBytes=5*1024*1024;
    private const int MaxFiles=14;
    private const long MaxTotalBytes=100L*1024*1024;
    private static readonly ConcurrentQueue<string> Queue=new();
    private static readonly SemaphoreSlim Signal=new(0);
    private static int queued,dropped;

    static AuditLog(){_ = Task.Run(WriterLoop);}

    internal static string DirectoryPath
    {
        get
        {
            try{return Path.Combine(GenFilePaths.ConfigFolderPath,"RimPactsGWP","Logs");}
            catch{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RimWorld","RimPactsGWP","Logs");}
        }
    }

    internal static string LevelName(int level)=>level switch
    {
        0=>"Off",1=>"Basic events",2=>"Military decision audit",3=>"Detailed search trace",_=>"Unknown"
    };

    internal static void Event(int minimumLevel,string eventName,string detail="")
        =>Write(minimumLevel,eventName,"-","-","-","-","-","-","-","-","-","-","-",detail);

    internal static void Decision(string entryPoint,string action,Faction attacker,Faction? defender,
        int targetTile,AdmissionResult result,decimal budget,int originCount,bool worldWar)
        =>Write(2,"route-decision",entryPoint,action,Name(attacker),Name(defender),
            targetTile.ToString(CultureInfo.InvariantCulture),result.Allowed?"true":"false",result.Reason.ToString(),
            result.MinimumCost?.ToString(CultureInfo.InvariantCulture)??"none",
            budget.ToString(CultureInfo.InvariantCulture),originCount.ToString(CultureInfo.InvariantCulture),
            worldWar?"true":"false","");

    internal static void SearchSummary(string entryPoint,Faction attacker,Faction defender,int targetTile,decimal budget,string summary)
        =>Write(3,"search-summary",entryPoint,"native-search",Name(attacker),Name(defender),
            targetTile.ToString(CultureInfo.InvariantCulture),"-","-","-",budget.ToString(CultureInfo.InvariantCulture),"-","-",summary);

    internal static void TraceSearch(Faction attacker,Faction defender,string detail)
        =>Write(3,"search-trace","native-search","edge-and-tile-evaluation",Name(attacker),Name(defender),
            "-","-","-","-","-","-","-",detail);

    private static string Name(Faction? faction)=>faction?.Name??"<none>";
    private static string Escape(string? value)=>(value??"").Replace("\\","\\\\").Replace("\t","\\t").Replace("\r","\\r").Replace("\n","\\n");
    private static int CurrentTick{get{try{return Find.TickManager.TicksGame;}catch{return -1;}}}

    private static void Write(int minimumLevel,string eventName,string entryPoint,string action,string attacker,
        string defender,string targetTile,string allowed,string reason,string minimumCost,string budget,
        string originCount,string worldWar,string detail)
    {
        if(GwpSettings.CurrentAuditLevel<minimumLevel)return;
        string line=string.Join("\t",new[]{
            DateTime.UtcNow.ToString("O",CultureInfo.InvariantCulture),CurrentTick.ToString(CultureInfo.InvariantCulture),
            minimumLevel.ToString(CultureInfo.InvariantCulture),Escape(eventName),Escape(entryPoint),Escape(action),
            Escape(attacker),Escape(defender),Escape(targetTile),Escape(allowed),Escape(reason),Escape(minimumCost),
            Escape(budget),Escape(originCount),Escape(worldWar),Escape(detail)
        });
        if(Interlocked.Increment(ref queued)>MaxQueuedRecords)
        {
            Interlocked.Decrement(ref queued);Interlocked.Increment(ref dropped);return;
        }
        Queue.Enqueue(line);
        try{Signal.Release();}catch{}
    }

    private static async Task WriterLoop()
    {
        while(true)
        {
            try{await Signal.WaitAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);}catch{}
            var batch=new List<string>(256);
            while(batch.Count<256&&Queue.TryDequeue(out string? line))
            {
                Interlocked.Decrement(ref queued);
                if(line!=null)batch.Add(line);
            }
            int lost=Interlocked.Exchange(ref dropped,0);
            if(lost>0)batch.Add(string.Join("\t",new[]{
                DateTime.UtcNow.ToString("O",CultureInfo.InvariantCulture),"-1","1","records-dropped","-","-","-","-","-","-","-","-","-","-","-",
                lost.ToString(CultureInfo.InvariantCulture)
            }));
            if(batch.Count==0)continue;
            try{AppendBatch(batch);}catch(Exception ex){System.Diagnostics.Trace.WriteLine("[RimPacts GWP audit] "+ex);}
        }
    }

    private static void AppendBatch(List<string> batch)
    {
        string directory=DirectoryPath;Directory.CreateDirectory(directory);
        string date=DateTime.UtcNow.ToString("yyyyMMdd",CultureInfo.InvariantCulture);
        long bytes=batch.Sum(line=>(long)Encoding.UTF8.GetByteCount(line)+1);
        string path=FindWritablePath(directory,date,bytes);
        bool fresh=!File.Exists(path);
        using(var writer=new StreamWriter(path,true,new UTF8Encoding(false)))
        {
            if(fresh)writer.WriteLine("# RimPacts GWP audit schema v1; tab-separated; UTC timestamps");
            foreach(string line in batch)writer.WriteLine(line);
        }
        if(fresh)Prune(directory);
    }

    private static string FindWritablePath(string directory,string date,long incomingBytes)
    {
        for(int part=1;part<=99;part++)
        {
            string suffix=part==1?"":"-"+part.ToString("00",CultureInfo.InvariantCulture);
            string path=Path.Combine(directory,"gwp-audit-"+date+suffix+".log");
            if(!File.Exists(path)||new FileInfo(path).Length+incomingBytes<=MaxFileBytes)return path;
        }
        throw new IOException("GWP audit daily file rotation limit reached.");
    }

    private static void Prune(string directory)
    {
        var files=Directory.GetFiles(directory,"gwp-audit-*.log").Select(path=>new FileInfo(path))
            .OrderByDescending(info=>info.LastWriteTimeUtc).ToList();
        long total=0;
        for(int i=0;i<files.Count;i++)
        {
            total+=files[i].Length;
            if(i>=MaxFiles||total>MaxTotalBytes){try{files[i].Delete();}catch{}}
        }
    }
}
