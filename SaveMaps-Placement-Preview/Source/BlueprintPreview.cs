using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Verse;

namespace SaveMapsPlacement;

/// <summary>
/// 直接解析 Save Maps 写出的蓝图 XML（不调用 Scribe，避免加载出一堆真实 Pawn/Thing），
/// 提取占地、建筑、物品、殖民者、地板、屋顶等格子和包围盒，用于落点预览与越界校验。
/// 解析失败时只影响预览显示，不影响实际导入。
/// </summary>
public sealed class BlueprintPreview
{
    private static readonly Regex VecRegex = new Regex(
        @"\(\s*(-?\d+)\s*,\s*(-?\d+)\s*,\s*(-?\d+)\s*\)",
        RegexOptions.Compiled);

    public string FileName = "";
    public string ParseError;

    public bool HasMapSize;
    public IntVec3 SavedMapSize;

    // 各类格子（均为蓝图保存时的原始坐标）
    public readonly HashSet<IntVec3> Tiles = new HashSet<IntVec3>();          // tilesToSpawnPawnsOnThem（居住区/活动区格）
    public readonly HashSet<IntVec3> Terrain = new HashSet<IntVec3>();        // Terrains（可移除地板层）
    public readonly HashSet<IntVec3> Roofs = new HashSet<IntVec3>();          // Roofs（人造屋顶）
    public readonly HashSet<IntVec3> BuildingCells = new HashSet<IntVec3>();  // 建筑实际占地（按 def.size + rot 展开）
    public readonly List<IntVec3> BuildingOrigins = new List<IntVec3>();      // 建筑原点（用于复刻 Save Maps 的中心点算法）
    public readonly HashSet<IntVec3> Pawns = new HashSet<IntVec3>();
    public readonly HashSet<IntVec3> Things = new HashSet<IntVec3>();
    public readonly HashSet<IntVec3> Plants = new HashSet<IntVec3>();
    public readonly HashSet<IntVec3> Corpses = new HashSet<IntVec3>();        // Corpses + PawnCorpses
    public readonly HashSet<IntVec3> Filths = new HashSet<IntVec3>();
    public readonly HashSet<IntVec3> AllCells = new HashSet<IntVec3>();       // 以上所有格子的并集

    public int BuildingCount;
    public int PawnCount;
    public int ThingCount;
    public int PlantCount;
    public int TerrainCount;
    public int RoofCount;

    public bool HasBounds;
    public int MinX, MaxX, MinZ, MaxZ;

    /// <summary>
    /// 与 Save Maps 的 getCellCenterFor 一致的“中心格”：
    /// 对 tilesToSpawnPawnsOnThem 与所有建筑原点分别取 x、z 的中位数。
    /// 鼠标落点锚定到这个格子上。
    /// </summary>
    public IntVec3 CenterCell;

    public int Width => HasBounds ? MaxX - MinX + 1 : 0;
    public int Height => HasBounds ? MaxZ - MinZ + 1 : 0;

    public static BlueprintPreview Load(string path)
    {
        BlueprintPreview preview = new BlueprintPreview();
        try
        {
            preview.FileName = Path.GetFileNameWithoutExtension(path);
            preview.Parse(path);
        }
        catch (Exception e)
        {
            preview.ParseError = e.Message;
            Log.Warning("[SaveMaps Placement] 解析蓝图预览失败（不影响导入，仅无预览）: " + e);
        }

        preview.Finish();
        return preview;
    }

    private void Parse(string path)
    {
        XDocument doc = XDocument.Load(path);
        XElement root = doc.Root;
        if (root == null)
        {
            return;
        }

        foreach (XElement node in root.Elements())
        {
            switch (node.Name.LocalName)
            {
                case "Pawns":
                    ParsePointList(node, Pawns, ref PawnCount);
                    break;
                case "Things":
                    ParsePointList(node, Things, ref ThingCount);
                    break;
                case "Plants":
                    ParsePointList(node, Plants, ref PlantCount);
                    break;
                case "Corpses":
                case "PawnCorpses":
                    ParsePointList(node, Corpses);
                    break;
                case "Filths":
                    ParsePointList(node, Filths);
                    break;
                case "Buildings":
                    ParseBuildings(node);
                    break;
                case "Terrains":
                    TerrainCount = AddVecMatches(node.ToString(), Terrain);
                    break;
                case "Roofs":
                    RoofCount = AddVecMatches(node.ToString(), Roofs);
                    break;
                case "tilesToSpawnPawnsOnThem":
                    ParseTiles(node);
                    break;
                case "mapSize":
                    {
                        IntVec3? size = TryParseVec(node.Value);
                        if (size.HasValue && size.Value.x > 0 && size.Value.z > 0)
                        {
                            HasMapSize = true;
                            SavedMapSize = new IntVec3(size.Value.x, 0, size.Value.z);
                        }

                        break;
                    }
            }
        }
    }

    private static void ParsePointList(XElement node, HashSet<IntVec3> set, ref int count)
    {
        foreach (XElement li in node.Elements("li"))
        {
            count++;
            IntVec3? pos = ReadPos(li);
            if (pos.HasValue)
            {
                set.Add(pos.Value);
            }
        }
    }

    private static void ParsePointList(XElement node, HashSet<IntVec3> set)
    {
        foreach (XElement li in node.Elements("li"))
        {
            IntVec3? pos = ReadPos(li);
            if (pos.HasValue)
            {
                set.Add(pos.Value);
            }
        }
    }

    private void ParseTiles(XElement node)
    {
        foreach (XElement li in node.Elements("li"))
        {
            IntVec3? pos = TryParseVec(li.Value);
            if (pos.HasValue)
            {
                Tiles.Add(pos.Value);
            }
        }

        if (Tiles.Count == 0)
        {
            AddVecMatches(node.ToString(), Tiles);
        }
    }

    private void ParseBuildings(XElement node)
    {
        foreach (XElement li in node.Elements("li"))
        {
            IntVec3? posOpt = ReadPos(li);
            if (!posOpt.HasValue)
            {
                continue;
            }

            IntVec3 pos = posOpt.Value;
            BuildingCount++;
            BuildingOrigins.Add(pos);

            // 读取 def 与朝向，按 ThingDef.size 展开实际占地
            int sizeX = 1;
            int sizeZ = 1;
            XElement defEl = li.Element("def") ?? li.Descendants("def").FirstOrDefault();
            string defName = defEl != null ? defEl.Value.Trim() : null;
            if (!string.IsNullOrEmpty(defName))
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
                if (def != null && def.size.x > 0 && def.size.z > 0)
                {
                    sizeX = def.size.x;
                    sizeZ = def.size.z;
                }
            }

            int rot = 0;
            XElement rotEl = li.Element("rot") ?? li.Element("rotation");
            if (rotEl != null)
            {
                int.TryParse(rotEl.Value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out rot);
            }

            // Rot4：0 北、1 东、2 南、3 西；奇数朝向时宽高互换
            if ((rot & 1) == 1)
            {
                int tmp = sizeX;
                sizeX = sizeZ;
                sizeZ = tmp;
            }

            for (int dx = 0; dx < sizeX; dx++)
            {
                for (int dz = 0; dz < sizeZ; dz++)
                {
                    BuildingCells.Add(new IntVec3(pos.x + dx, 0, pos.z + dz));
                }
            }
        }
    }

    private static IntVec3? ReadPos(XElement li)
    {
        XElement posEl = li.Element("pos") ?? li.Element("position");
        if (posEl == null)
        {
            posEl = li.Descendants("pos").FirstOrDefault() ?? li.Descendants("position").FirstOrDefault();
        }

        if (posEl != null)
        {
            IntVec3? pos = TryParseVec(posEl.Value);
            if (pos.HasValue)
            {
                return pos;
            }
        }

        // 兜底：在整段 XML 文本里找 (x, y, z)
        Match m = VecRegex.Match(li.ToString());
        return m.Success ? VecFromMatch(m) : (IntVec3?)null;
    }

    private static IntVec3? TryParseVec(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        Match m = VecRegex.Match(text);
        return m.Success ? VecFromMatch(m) : (IntVec3?)null;
    }

    private static IntVec3 VecFromMatch(Match m)
    {
        int x = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        int z = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
        return new IntVec3(x, 0, z); // 地图格 y 恒为 0
    }

    /// <summary>在文本中找出所有 (x, y, z) 并加入集合，返回新增数量。兼容字典节点的多种 XML 写法。</summary>
    private static int AddVecMatches(string text, HashSet<IntVec3> set)
    {
        int added = 0;
        foreach (Match m in VecRegex.Matches(text))
        {
            if (set.Add(VecFromMatch(m)))
            {
                added++;
            }
        }

        return added;
    }

    private void Finish()
    {
        AllCells.Clear();
        UnionWith(AllCells, Tiles);
        UnionWith(AllCells, Terrain);
        UnionWith(AllCells, Roofs);
        UnionWith(AllCells, BuildingCells);
        UnionWith(AllCells, Pawns);
        UnionWith(AllCells, Things);
        UnionWith(AllCells, Plants);
        UnionWith(AllCells, Corpses);
        UnionWith(AllCells, Filths);

        if (AllCells.Count > 0)
        {
            int minX = int.MaxValue;
            int maxX = int.MinValue;
            int minZ = int.MaxValue;
            int maxZ = int.MinValue;
            foreach (IntVec3 c in AllCells)
            {
                if (c.x < minX) minX = c.x;
                if (c.x > maxX) maxX = c.x;
                if (c.z < minZ) minZ = c.z;
                if (c.z > maxZ) maxZ = c.z;
            }

            HasBounds = true;
            MinX = minX;
            MaxX = maxX;
            MinZ = minZ;
            MaxZ = maxZ;
        }

        // 复刻 Save Maps 的 getCellCenterFor：cells = tiles + 建筑原点，取 x、z 各自中位数
        List<int> xs = new List<int>();
        List<int> zs = new List<int>();
        foreach (IntVec3 c in Tiles)
        {
            xs.Add(c.x);
            zs.Add(c.z);
        }

        foreach (IntVec3 c in BuildingOrigins)
        {
            xs.Add(c.x);
            zs.Add(c.z);
        }

        if (xs.Count > 0)
        {
            xs.Sort();
            zs.Sort();
            CenterCell = new IntVec3(xs[xs.Count / 2], 0, zs[zs.Count / 2]);
        }
        else if (HasBounds)
        {
            CenterCell = new IntVec3((MinX + MaxX) / 2, 0, (MinZ + MaxZ) / 2);
        }
        else
        {
            CenterCell = IntVec3.Zero;
        }
    }

    private static void UnionWith(HashSet<IntVec3> target, HashSet<IntVec3> source)
    {
        foreach (IntVec3 c in source)
        {
            target.Add(c);
        }
    }
}
