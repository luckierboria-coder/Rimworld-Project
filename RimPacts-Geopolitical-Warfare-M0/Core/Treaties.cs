namespace GeopoliticalWarfare;
public enum TreatyKind { Other, Friendly, Alliance, WorldWarBloc, Coercive }
public static class Treaties
{
    public static TreatyKind Classify(string defName) => defName switch
    {
        "Rpt_Treaty_Alliance" => TreatyKind.Alliance,
        "Rpt_WW_Treaty_Bloc" => TreatyKind.WorldWarBloc,
        "Rpt_Treaty_NonAggression" or "Rpt_Treaty_Trade" or "Rpt_Treaty_Passage" or "Rpt_Treaty_Defense" or "Rpt_PC_Treaty_Immigration" or "Rpt_Treaty_TradeProtection" or "Rpt_Treaty_VvReparation" => TreatyKind.Friendly,
        "Rpt_Treaty_Tribute" or "Rpt_Treaty_TributePay" => TreatyKind.Coercive,
        _ => TreatyKind.Other
    };
}
