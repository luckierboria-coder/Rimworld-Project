using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ChildApparelFilter
{
    public class ChildApparelFilterMod : Mod
    {
        public static ChildApparelFilterSettings Settings;
        public static ChildApparelFilterMod Instance;

        public ChildApparelFilterMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<ChildApparelFilterSettings>();
            Settings.EnsureFilterInitialized();
            var harmony = new Harmony("allen.childapparelfilter");
            harmony.PatchAll(typeof(ChildApparelFilterMod).Assembly);
        }

        public override string SettingsCategory()
        {
            return "儿童衣物过滤 (Child Apparel Filter)";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Settings.EnsureFilterInitialized();
            bool prevEnabled = Settings.enabled;
            bool prevOnlyColonists = Settings.onlyColonists;
            bool prevAutoStrip = Settings.autoStrip;
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.CheckboxLabeled("启用儿童衣物过滤（取消勾选则临时全部放开）", ref Settings.enabled);
            listing.CheckboxLabeled("只限制我方殖民者儿童（不限制 NPC / 敌人儿童）", ref Settings.onlyColonists);
            listing.CheckboxLabeled("自动脱下儿童已穿上的违禁衣物（每几秒检查一次，脱到脚边）", ref Settings.autoStrip);

            listing.Gap();
            if (listing.ButtonText("配置允许儿童穿的衣物（白名单/黑名单勾选）..."))
            {
                Find.WindowStack.Add(new Dialog_ChildApparelFilter(Settings));
            }

            listing.Label("当前筛选摘要：" + (Settings.allowedApparel.Summary ?? ""));

            listing.Gap();
            if (Current.Game != null)
            {
                if (listing.ButtonText("立即脱下所有地图上儿童身上的违禁衣物"))
                {
                    int count = ChildApparelFilterUtility.StripAllDisallowedChildrenOnMaps();
                    Messages.Message("儿童衣物过滤：已脱下 " + count + " 件违禁衣物。", MessageTypeDefOf.NeutralEvent, false);
                }
            }

            listing.Gap();
            listing.Label("说明：默认全部允许，打开上面的配置窗口取消勾选即禁止。规则对 AI 自动换装、手动/右键穿戴、强制穿戴、初始衣物生成与刷新统一生效，并放在 Children Wear Anything 之后加载使用。");

            listing.End();
            if (prevEnabled != Settings.enabled || prevOnlyColonists != Settings.onlyColonists || prevAutoStrip != Settings.autoStrip)
            {
                WriteSettings();
            }
        }
    }
}
