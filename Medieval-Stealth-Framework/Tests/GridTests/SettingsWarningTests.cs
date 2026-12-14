using MedievalStealth;

internal static class SettingsWarningTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        static SettingsWarning Eval(bool enabled=true,bool fog=false,bool conceal=false,
            bool extra=false,bool sneak=false,bool npc=false,bool combat=false,bool guard=false,
            bool scope=true,int interval=30,int gap=180,float rate=.22f,
            bool crow=false,bool food=true,float daily=.5f) =>
            SettingsWarningPolicy.Evaluate(enabled,fog,conceal,extra,sneak,npc,combat,guard,
                scope,interval,gap,rate,crow,food,daily);
        Check(Eval()==SettingsWarning.None,"Default settings consistent");
        Check(Eval(conceal:true)==SettingsWarning.FogRequired,"Concealment dependency");
        Check(Eval(extra:true)==(SettingsWarning.FogRequired|SettingsWarning.ConcealmentRequired),"Extra presentation dependencies");
        Check(Eval(fog:true,conceal:true,extra:true,sneak:true,npc:true,combat:true,guard:true)==SettingsWarning.None,"Valid feature dependencies");
        Check(Eval(npc:true,guard:true)==(SettingsWarning.SneakRequired|SettingsWarning.CombatRequired),"Independent dependencies");
        Check(Eval(scope:false,interval:180,gap:180,rate:0,crow:true,food:false,daily:0)==
            (SettingsWarning.NoMapScope|SettingsWarning.SampleGap|SettingsWarning.ZeroDetection|
             SettingsWarning.CrowFood|SettingsWarning.CrowConsumption),"Numerical and scope warnings");
        Check(Eval(interval:181,gap:180)==SettingsWarning.SampleGap && Eval(interval:179,gap:180)==SettingsWarning.None,"Gap boundary");
        Check(Eval(enabled:false,extra:true,scope:false,rate:0)==SettingsWarning.None,"Disabled does not demand dependencies");
        Console.WriteLine("MFSF advisory settings checks passed.");
    }
}
