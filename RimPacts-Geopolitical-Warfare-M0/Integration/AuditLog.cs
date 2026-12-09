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
        0=>"Off / 关闭",1=>"Basic events / 基础事件",2=>"Military decision audit / 军事决策审计",3=>"Detailed search trace / 详细搜索追踪",_=>"Unknown / 未知"
    };

    internal static void Event(int minimumLevel,string eventName,string detail="")
        =>Write(minimumLevel,eventName,"-","-","-","-","-","-","-","-","-","-","-",detail);

    private static string ReasonName(AdmissionReason reason)=>reason switch
    {
        AdmissionReason.Allowed=>"Allowed / 允许",
        AdmissionReason.NoSource=>"NoSource / 没有可用进攻据点",
        AdmissionReason.NoRouteWithinLimit=>"NoRouteWithinLimit / 预算内无合法路线",
        AdmissionReason.EnemyDepthBlocked=>"EnemyDepthBlocked / 最短路线被中间敌方据点阻断",
        _=>reason.ToString()
    };

    internal static void Decision(string entryPoint,string action,Faction attacker,Faction? defender,
        int targetTile,AdmissionResult result,decimal budget,int originCount,bool worldWar)
        =>Write(2,"route-decision / 路线判定",entryPoint,action,Name(attacker),Name(defender),
            targetTile.ToString(CultureInfo.InvariantCulture),result.Allowed?"true / 允许":"false / 拒绝",ReasonName(result.Reason),
            result.MinimumCost?.ToString(CultureInfo.InvariantCulture)??"none",
            budget.ToString(CultureInfo.InvariantCulture),originCount.ToString(CultureInfo.InvariantCulture),
            worldWar?"true":"false","");

    internal static void SearchSummary(string entryPoint,Faction attacker,Faction defender,int targetTile,decimal budget,string summary)
        =>Write(3,"search-summary / 搜索摘要",entryPoint,"native-search / 原生寻路",Name(attacker),Name(defender),
            targetTile.ToString(CultureInfo.InvariantCulture),"-","-","-",budget.ToString(CultureInfo.InvariantCulture),"-","-",summary);

    internal static void TraceSearch(Faction attacker,Faction defender,string detail)
        =>Write(3,"search-trace / 搜索追踪","native-search / 原生寻路","edge-and-tile-evaluation / 边与地块评估",Name(attacker),Name(defender),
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
                DateTime.UtcNow.ToString("O",CultureInfo.InvariantCulture),"-1","1","records-dropped / 日志记录丢弃","-","-","-","-","-","-","-","-","-","-","-",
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
            if(fresh)
            {
                writer.WriteLine("# RimPacts GWP audit schema v2 / GWP 审计日志格式 v2; tab-separated / 制表符分隔; UTC timestamps / UTC 时间");
                writer.WriteLine("# Columns / 字段: utc/UTC时间, tick/游戏刻, level/级别, event/事件, entryPoint/入口方法, action/操作, attacker/进攻方, defender/防守方, targetTile/目标地块, allowed/是否允许, reason/原因, minimumCost/最低成本, budget/预算, originCount/进攻据点数, worldWar/世界大战, detail/详情");
            }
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
        throw new IOException("GWP audit daily file rotation limit reached / GWP 审计日志每日分卷数量已达上限。");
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
