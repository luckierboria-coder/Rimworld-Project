using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using TrueLevels;
namespace TLPerf;
internal static class Display {
    static Options C=>Extension.cfg;
    internal static string frames,memory;
    static int[] last=Array.Empty<int>();
    static int checkedAt;
    static bool failed;
    static long reuse,total,released,bytes;
    internal static string Counts=>$"下层画面复用 {reuse}/{total}   已释放快照 {released} 张（累计估算 {bytes/1048576d:F1} MiB）";
    internal static void Reset(){reuse=total=released=bytes=0;}
    internal static void Rearm(){last=Array.Empty<int>();checkedAt=0;}
    static HarmonyMethod H(string name)=>new HarmonyMethod(typeof(Display),name);
    internal static void Install(){
        var t=typeof(LowerLevelView);
        frames=Extension.Install("redraw",h=>h.Patch(AccessTools.DeclaredMethod(t,"KeepThePicture"),
            transpiler:H(nameof(Modify)),postfix:H(nameof(Count))));
        memory=Extension.Install("snapshots",h=>{
            if(AccessTools.Field(t,"snapshots")?.FieldType!=typeof(List<RenderTexture>))
                throw new InvalidOperationException("Unexpected snapshot storage");
            h.Patch(AccessTools.DeclaredMethod(t,"Disable",new[]{typeof(int)}),postfix:H(nameof(Trim)));
        });
    }
    public static IEnumerable<CodeInstruction> Modify(IEnumerable<CodeInstruction> instructions){
        var code=instructions.ToList();
        int idx=code.FindIndex(x=>x.opcode==OpCodes.Ldfld && x.operand is System.Reflection.FieldInfo f &&
            f.Name=="belowRedrawEvery" && f.FieldType==typeof(int));
        if(idx<0)throw new InvalidOperationException("Unknown redraw interval");
        code.Insert(idx+1,new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(Display),nameof(Adjust))));
        return code;
    }
    public static int Adjust(int original)=>FrameRules.Interval(original,C.enabled&&C.redraw,C.frames);
    public static void Count(bool __result){
        if(!C.stats)return;
        total++;if(__result)reuse++;
        if((total&255)==0)Meter.Flush();
    }
    // Disable(n) runs before active snapshots 1..n-1 are bound. On cached frames
    // n=0. Active snapshots are refreshed at least every 12 frames by default.
    public static void Trim(int __0,List<RenderTexture> ___snapshots){
        if(failed||!C.enabled||!C.trim||___snapshots==null||___snapshots.Count<2)return;
        try{
            int now=Time.frameCount;
            if(last.Length<___snapshots.Count){
                int previous=last.Length;
                Array.Resize(ref last,___snapshots.Count);
                for(int j=previous;j<last.Length;j++)last[j]=now;
            }
            for(int j=1;j<__0 && j<last.Length;j++)last[j]=now;
            if(unchecked((uint)(now-checkedAt))<60u)return;
            checkedAt=now;
            for(int i=Math.Max(1,__0);i<___snapshots.Count;i++){
                var tex=___snapshots[i];
                if(tex==null || !FrameRules.Unused(i,__0,now,last[i],tex==RenderTexture.active))continue;
                long size=FrameRules.Pixels(tex.width,tex.height);
                ___snapshots[i]=null;
                tex.Release();
                UnityEngine.Object.Destroy(tex);
                if(C.stats){released++;bytes+=size;}
            }
        }catch(Exception e){
            failed=true;memory="回收停用 "+e.GetType().Name;
            if(C.logs)Verse.Log.Warning("[TLPerf] "+memory);
        }
    }
}
