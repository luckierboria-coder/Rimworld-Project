using RimWorld;
using UnityEngine;
using Verse;

namespace ChildApparelFilter
{
    public class Dialog_ChildApparelFilter : Window
    {
        private readonly ChildApparelFilterSettings settings;
        private readonly ThingFilterUI.UIState uiState = new ThingFilterUI.UIState();

        public override Vector2 InitialSize
        {
            get { return new Vector2(Mathf.Min(900f, UI.screenWidth - 40f), Mathf.Min(760f, UI.screenHeight - 40f)); }
        }

        public Dialog_ChildApparelFilter(ChildApparelFilterSettings settings)
        {
            this.settings = settings;
            settings.EnsureFilterInitialized();
            doCloseX = true;
            doCloseButton = false;
            draggable = true;
            resizeable = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            forcePause = false;
        }

        public override void DoWindowContents(Rect inRect)
        {
            settings.EnsureFilterInitialized();

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 120f, 32f), "儿童允许穿的衣物筛选");
            Text.Font = GameFont.Small;

            Rect helpRect = new Rect(inRect.x, inRect.y + 34f, inRect.width, 48f);
            Widgets.Label(helpRect, "勾选的是「允许穿」的衣物。默认全选：取消勾选某件或某类即禁止。若只想让小孩穿少数几件，可先点「全部禁止」再勾选允许的。修改即时生效，关闭窗口自动保存。");

            Rect btnRow = new Rect(inRect.x, helpRect.yMax + 6f, inRect.width, 32f);
            if (Widgets.ButtonText(new Rect(btnRow.x, btnRow.y, 130f, btnRow.height), "全部允许"))
            {
                settings.ResetToAllowAll();
            }
            if (Widgets.ButtonText(new Rect(btnRow.x + 140f, btnRow.y, 130f, btnRow.height), "全部禁止（清空）"))
            {
                settings.allowedApparel.SetDisallowAll(null, null);
            }
            if (Widgets.ButtonText(new Rect(btnRow.xMax - 150f, btnRow.y, 150f, btnRow.height), "完成并关闭"))
            {
                Close(true);
                return;
            }

            Rect filterRect = new Rect(inRect.x, btnRow.yMax + 8f, inRect.width, inRect.yMax - (btnRow.yMax + 8f));
            ThingFilterUI.DoThingFilterConfigWindow(
                filterRect,
                uiState,
                settings.allowedApparel,
                null,
                0,
                null,
                null,
                true,
                true,
                false,
                null,
                null);
        }

        public override void Close(bool doCloseSound = true)
        {
            base.Close(doCloseSound);
            if (ChildApparelFilterMod.Instance != null)
            {
                ChildApparelFilterMod.Instance.WriteSettings();
            }
        }
    }
}
