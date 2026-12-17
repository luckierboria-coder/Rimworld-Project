using RimWorld;
using UnityEngine;
using Verse;

namespace SaveMapsPlacement;

/// <summary>
/// 全屏落点选择窗口：
/// - 鼠标移动时蓝图预览跟随鼠标（以蓝图中心格为锚点）；
/// - 左键 / 回车确认，右键 / Esc 取消，“回到原坐标”把偏移清零；
/// - 越界格子标红并禁止确认；
/// - 相机仍可用滚轮缩放、WASD/中键拖动平移（preventCameraMotion = false）。
/// </summary>
public sealed class Dialog_BlueprintPlacement : Window
{
    private readonly PlacementSession session;
    private Rect panelRect;
    private bool resolved;
    private bool valid;
    private int outOfBoundsCount;
    private IntVec3 effectiveSize;

    public Dialog_BlueprintPlacement(PlacementSession session)
    {
        this.session = session;

        absorbInputAroundWindow = true;
        forcePause = true;
        preventCameraMotion = false;
        doWindowBackground = false;
        drawShadow = false;
        doCloseX = false;
        doCloseButton = false;
        closeOnClickedOutside = false;
        closeOnCancel = false;
        closeOnAccept = false;
        onlyOneOfTypeAllowed = true;
        draggable = false;
    }

    public override Vector2 InitialSize
    {
        get { return new Vector2(UI.screenWidth, UI.screenHeight); }
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (session == null)
        {
            Close(true);
            return;
        }

        Event evt = Event.current;
        if (evt == null)
        {
            return;
        }

        panelRect = new Rect(16f, inRect.height - 252f, 680f, 236f);
        bool overPanel = panelRect.Contains(evt.mousePosition);

        UpdateAnchor(overPanel);
        UpdateValidity();

        if (evt.type == EventType.KeyDown)
        {
            if (evt.keyCode == KeyCode.Escape)
            {
                evt.Use();
                Cancel();
                return;
            }

            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
            {
                evt.Use();
                if (valid)
                {
                    Confirm();
                    return;
                }
            }
        }
        else if (evt.type == EventType.MouseDown && !overPanel)
        {
            if (evt.button == 0)
            {
                if (valid)
                {
                    evt.Use();
                    Confirm();
                    return;
                }
            }
            else if (evt.button == 1)
            {
                evt.Use();
                Cancel();
                return;
            }
        }

        if (evt.type == EventType.Repaint)
        {
            DrawOverlay();
        }

        DrawPanel();
    }

    private void UpdateAnchor(bool overPanel)
    {
        if (overPanel || resolved)
        {
            return;
        }

        BlueprintPreview preview = session.Preview;
        if (!preview.HasBounds)
        {
            return;
        }

        IntVec3 mouseCell = UI.MouseCell();
        if (!GenGrid.InBounds(mouseCell, session.Map))
        {
            return;
        }

        mouseCell.y = 0;
        session.Offset = mouseCell - preview.CenterCell;
    }

    private void UpdateValidity()
    {
        BlueprintPreview preview = session.Preview;
        effectiveSize = preview.HasMapSize ? preview.SavedMapSize : session.Map.Size;

        outOfBoundsCount = 0;
        if (!preview.HasBounds)
        {
            valid = true;
            return;
        }

        IntVec3 off = session.Offset;
        int minX = preview.MinX + off.x;
        int maxX = preview.MaxX + off.x;
        int minZ = preview.MinZ + off.z;
        int maxZ = preview.MaxZ + off.z;

        // 包围盒整体在地图内时必然全部有效，避免整图蓝图（6 万多格）每帧全量遍历
        if (minX >= 0 && minZ >= 0 && maxX < effectiveSize.x && maxZ < effectiveSize.z)
        {
            valid = true;
            return;
        }

        foreach (IntVec3 c in preview.AllCells)
        {
            int x = c.x + off.x;
            int z = c.z + off.z;
            if (x < 0 || z < 0 || x >= effectiveSize.x || z >= effectiveSize.z)
            {
                outOfBoundsCount++;
            }
        }

        valid = outOfBoundsCount == 0;
    }

    private void DrawOverlay()
    {
        BlueprintPreview preview = session.Preview;
        if (!preview.HasBounds)
        {
            return;
        }

        float cellSize = UI.CurUICellSize();
        if (cellSize <= 0.01f)
        {
            return;
        }

        CellRect view = Find.CameraDriver.CurrentViewRect;
        if (view.maxX < view.minX || view.maxZ < view.minZ)
        {
            return;
        }

        IntVec3 off = session.Offset;
        int minX = Mathf.Max(view.minX - 1, preview.MinX + off.x);
        int maxX = Mathf.Min(view.maxX + 1, preview.MaxX + off.x);
        int minZ = Mathf.Max(view.minZ - 1, preview.MinZ + off.z);
        int maxZ = Mathf.Min(view.maxZ + 1, preview.MaxZ + off.z);
        if (minX > maxX || minZ > maxZ)
        {
            return;
        }

        float half = cellSize * 0.5f;
        for (int z = minZ; z <= maxZ; z++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                IntVec3 orig = new IntVec3(x - off.x, 0, z - off.z);
                if (!preview.AllCells.Contains(orig))
                {
                    continue;
                }

                Vector2 ui = UI.MapToUIPosition(new IntVec3(x, 0, z).ToVector3Shifted());
                GUI.color = CellColor(preview, orig, x, z);
                GUI.DrawTexture(new Rect(ui.x - half, ui.y - half, cellSize, cellSize), BaseContent.WhiteTex);
            }
        }

        // 蓝图中心锚点：白色小方块
        IntVec3 center = preview.CenterCell + off;
        if (center.x >= view.minX && center.x <= view.maxX && center.z >= view.minZ && center.z <= view.maxZ)
        {
            Vector2 ui = UI.MapToUIPosition(center.ToVector3Shifted());
            GUI.color = new Color(1f, 1f, 1f, 0.6f);
            GUI.DrawTexture(new Rect(ui.x - half * 0.35f, ui.y - half * 0.35f, half * 0.7f, half * 0.7f), BaseContent.WhiteTex);
        }

        GUI.color = Color.white;
    }

    private Color CellColor(BlueprintPreview p, IntVec3 c, int x, int z)
    {
        if (x < 0 || z < 0 || x >= effectiveSize.x || z >= effectiveSize.z)
        {
            return new Color(1f, 0.15f, 0.15f, 0.6f); // 越界：红
        }

        if (p.Pawns.Contains(c))
        {
            return new Color(0.2f, 0.95f, 1f, 0.9f); // 殖民者/Pawn：青
        }

        if (p.BuildingCells.Contains(c))
        {
            return new Color(0.35f, 0.95f, 0.5f, 0.62f); // 建筑：绿
        }

        if (p.Things.Contains(c))
        {
            return new Color(1f, 0.65f, 0.15f, 0.68f); // 物品：橙
        }

        if (p.Plants.Contains(c))
        {
            return new Color(0.35f, 0.85f, 0.3f, 0.5f); // 作物：草绿
        }

        if (p.Corpses.Contains(c) || p.Filths.Contains(c))
        {
            return new Color(0.65f, 0.65f, 0.65f, 0.55f); // 尸体/污物：灰
        }

        if (p.Terrain.Contains(c))
        {
            return new Color(0.3f, 0.62f, 1f, 0.45f); // 地板层：蓝
        }

        if (p.Roofs.Contains(c))
        {
            return new Color(0.8f, 0.55f, 1f, 0.22f); // 屋顶：淡紫
        }

        if (p.Tiles.Contains(c))
        {
            return new Color(0.3f, 0.62f, 1f, 0.16f); // 居住区占地：淡蓝
        }

        return new Color(0.7f, 0.7f, 0.7f, 0.3f);
    }

    private void DrawPanel()
    {
        BlueprintPreview preview = session.Preview;
        bool repaint = Event.current.type == EventType.Repaint;

        if (repaint)
        {
            Widgets.DrawBoxSolid(panelRect, new Color(0.05f, 0.06f, 0.08f, 0.9f));
            Widgets.DrawBoxSolid(new Rect(panelRect.x, panelRect.y, panelRect.width, 2f), new Color(0.4f, 0.72f, 1f, 0.95f));
        }

        float x = panelRect.x + 14f;
        float y = panelRect.y + 8f;
        float w = panelRect.width - 28f;

        Text.WordWrap = false;
        Text.Anchor = TextAnchor.UpperLeft;

        Text.Font = GameFont.Medium;
        GUI.color = Color.white;
        Widgets.Label(new Rect(x, y, w, 28f), "Save Maps · 蓝图导入落点选择");
        y += 30f;

        Text.Font = GameFont.Small;
        GUI.color = new Color(0.86f, 0.9f, 0.94f);
        Widgets.Label(new Rect(x, y, w, 22f), "蓝图：" + preview.FileName + (preview.HasMapSize ? "（整图蓝图）" : "（居住区蓝图）"));
        y += 20f;

        string sizeText = preview.HasBounds
            ? "占地 " + preview.Width + "×" + preview.Height + " 格"
            : "未解析到预览数据（仍可按原坐标导入）";
        if (preview.HasMapSize)
        {
            sizeText += " · 导入时地图尺寸将调整为 " + preview.SavedMapSize.x + "×" + preview.SavedMapSize.z;
        }

        Widgets.Label(new Rect(x, y, w, 22f), sizeText);
        y += 20f;

        Widgets.Label(new Rect(x, y, w, 22f),
            "建筑 " + preview.BuildingCount + " · 物品 " + preview.ThingCount + " · 殖民者 " + preview.PawnCount + " · 地板 " + preview.TerrainCount + " 格");
        y += 22f;

        if (valid)
        {
            IntVec3 center = preview.CenterCell + session.Offset;
            GUI.color = new Color(0.5f, 1f, 0.6f);
            Widgets.Label(new Rect(x, y, w, 22f), "落点有效：蓝图中心位于 (" + center.x + ", " + center.z + ")");
        }
        else
        {
            GUI.color = new Color(1f, 0.45f, 0.4f);
            Widgets.Label(new Rect(x, y, w, 22f), "落点无效：" + outOfBoundsCount + " 格超出地图边界（红色格子），请移动鼠标调整");
        }

        y += 22f;

        GUI.color = new Color(1f, 0.8f, 0.35f);
        if (session.DestroyEverything)
        {
            Widgets.Label(new Rect(x, y, w, 22f), session.ExcludeColonists
                ? "注意：确认后会清除新地图上的物品与建筑（保留当前殖民者），再放置蓝图。"
                : "注意：确认后会清除新地图上的所有东西（包括当前殖民者），再放置蓝图。");
        }
        else
        {
            Widgets.Label(new Rect(x, y, w, 22f), "注意：不会清除新地图原有东西，蓝图建筑可能与树木、岩石等重叠。");
        }

        y += 22f;

        GUI.color = new Color(0.68f, 0.74f, 0.8f);
        Widgets.Label(new Rect(x, y, w, 22f), "移动鼠标选择落点 · 左键 / 回车确认 · 右键 / Esc 取消 · 滚轮缩放、WASD 平移视角");

        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;

        float bh = 32f;
        float bw = 128f;
        float by = panelRect.yMax - bh - 10f;
        Rect cancelRect = new Rect(panelRect.xMax - 14f - bw, by, bw, bh);
        Rect resetRect = new Rect(cancelRect.x - 8f - bw, by, bw, bh);
        Rect confirmRect = new Rect(resetRect.x - 8f - bw, by, bw, bh);

        if (Widgets.ButtonText(cancelRect, "取消"))
        {
            Cancel();
            return;
        }

        if (Widgets.ButtonText(resetRect, "回到原坐标"))
        {
            session.Offset = IntVec3.Zero;
            UpdateValidity();
        }

        if (valid)
        {
            if (Widgets.ButtonText(confirmRect, "确认导入"))
            {
                Confirm();
            }
        }
        else
        {
            if (repaint)
            {
                Widgets.DrawBoxSolid(confirmRect, new Color(0.25f, 0.26f, 0.28f, 0.9f));
            }

            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = new Color(0.58f, 0.6f, 0.62f);
            Widgets.Label(confirmRect, "确认导入");
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
        }
    }

    private void Confirm()
    {
        if (resolved)
        {
            return;
        }

        resolved = true;
        Close(true);
        session.Confirm();
    }

    private void Cancel()
    {
        if (resolved)
        {
            return;
        }

        resolved = true;
        Close(true);
        session.Cancel();
    }

    public override void OnCancelKeyPressed()
    {
        Cancel();
    }

    public override void OnAcceptKeyPressed()
    {
        if (valid)
        {
            Confirm();
        }
    }

    public override void PostClose()
    {
        base.PostClose();
        if (!resolved && session != null)
        {
            session.Cancel();
        }
    }
}
