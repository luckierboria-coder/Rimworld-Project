using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Direction-aware, stuff-tinted MFSF lookout artwork.
    /// The Total Fog Build.png is the construction/UI icon; the in-world tower
    /// is built from cached meshes so material categories can change its finish
    /// and the four rotations can change the visible faces without rotating a
    /// flat top-down icon into a false elevation view.
    /// </summary>
    public sealed class Building_MSFLookout : Building
    {
        private const float PlatformHeight = 1.18f;
        private const float BaseHalf = 1.48f;
        private const float DeckHalf = 0.70f;
        private Mesh bodyMesh;
        private Mesh frontMesh;
        private Material material;
        private Rot4 cachedRotation = Rot4.Invalid;
        private ThingDef cachedStuff;
        private Color cachedColor;

        private bool IsStone => Stuff != null && Stuff.stuffProps.categories.Contains(StuffCategoryDefOf.Stony);
        private bool IsWood => Stuff != null && Stuff.stuffProps.categories.Contains(StuffCategoryDefOf.Woody);
        private Color StuffTint => Stuff != null ? DrawColor : Color.white;

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            LongEventHandler.ExecuteWhenFinished(() =>
            {
                if (Spawned) RebuildMeshes();
            });
        }

        private void EnsureMeshes()
        {
            if (bodyMesh == null || frontMesh == null || cachedRotation != Rotation ||
                cachedStuff != Stuff || cachedColor != StuffTint)
                RebuildMeshes();
        }

        private void RebuildMeshes()
        {
            DestroyMeshes();
            var drawing = new TowerDrawing(Rotation, StuffTint, IsStone, IsWood);
            (bodyMesh, frontMesh) = drawing.Build();
            material = MaterialPool.MatFrom(BaseContent.WhiteTex, ShaderDatabase.Cutout);
            cachedRotation = Rotation;
            cachedStuff = Stuff;
            cachedColor = StuffTint;
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            EnsureMeshes();
            if (bodyMesh == null || frontMesh == null || material == null) return;

            drawLoc.y = AltitudeLayer.BuildingOnTop.AltitudeFor();
            Graphics.DrawMesh(bodyMesh, drawLoc, Quaternion.identity, material, 0);
            drawLoc.y = AltitudeLayer.PawnState.AltitudeFor();
            Graphics.DrawMesh(frontMesh, drawLoc, Quaternion.identity, material, 0);
        }

        public override void Print(SectionLayer layer)
        {
            // The custom cached meshes are drawn in real time. Do not also print
            // the UI construction icon as a flat map sprite.
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            base.DeSpawn(mode);
            DestroyMeshes();
            cachedRotation = Rot4.Invalid;
        }

        private void DestroyMeshes()
        {
            if (bodyMesh != null) UnityEngine.Object.Destroy(bodyMesh);
            if (frontMesh != null) UnityEngine.Object.Destroy(frontMesh);
            bodyMesh = null;
            frontMesh = null;
        }

        private sealed class TowerDrawing
        {
            private readonly Rot4 rotation;
            private readonly Color stuff;
            private readonly bool stone;
            private readonly bool wood;
            private readonly Geometry body = new Geometry();
            private readonly Geometry front = new Geometry();
            private readonly Color outline = new Color(.105f, .085f, .068f, 1f);

            internal TowerDrawing(Rot4 rotation, Color stuff, bool stone, bool wood)
            {
                this.rotation = rotation;
                this.stuff = stuff;
                this.stone = stone;
                this.wood = wood;
            }

            internal (Mesh, Mesh) Build()
            {
                Supports();
                bool ladderBehind = Point(0f, -1f, 0f).z > 0f;
                if (ladderBehind) Ladder(body);
                Deck();
                Rails();
                if (!ladderBehind) Ladder(front);
                return (body.Build("MFSF lookout body"), front.Build("MFSF lookout foreground"));
            }

            // Keep map gravity fixed while changing the tower's facing.
            private Vector3 Point(float x, float z, float height)
            {
                Vector3 p;
                switch (rotation.AsInt)
                {
                    case 0: p = new Vector3(-x, 0f, -z); break; // North
                    case 1: p = new Vector3(-z, 0f, x); break;  // East
                    case 2: p = new Vector3(x, 0f, z); break;   // South
                    default: p = new Vector3(z, 0f, -x); break; // West
                }
                p.z += height * PlatformHeight;
                return p;
            }

            private Color Shade(float amount)
            {
                Color c = stuff;
                c.r = Mathf.Clamp01(c.r * amount);
                c.g = Mathf.Clamp01(c.g * amount);
                c.b = Mathf.Clamp01(c.b * amount);
                c.a = 1f;
                return c;
            }

            private Vector3 SidePoint(int side, float along, float height)
            {
                float extent = Mathf.Lerp(BaseHalf, DeckHalf, height);
                switch (side)
                {
                    case 0: return Point(along * extent, -extent, height);
                    case 1: return Point(extent, along * extent, height);
                    case 2: return Point(along * extent, extent, height);
                    default: return Point(-extent, along * extent, height);
                }
            }

            private void Supports()
            {
                // Back faces are submitted first; front faces are drawn above pawns.
                for (int pass = 0; pass < 3; pass++)
                for (int side = 0; side < 4; side++)
                {
                    float depth = SidePoint(side, 0f, 0f).z;
                    int facePass = depth > 0f ? 0 : depth < 0f ? 2 : 1;
                    if (facePass != pass) continue;
                    Geometry target = depth < 0f ? front : body;
                    Vector3 a = SidePoint(side, -1f, 0f);
                    Vector3 b = SidePoint(side, 1f, 0f);
                    Vector3 c = SidePoint(side, 1f, 1f);
                    Vector3 d = SidePoint(side, -1f, 1f);

                    float light = depth < 0f ? 1.03f : depth > 0f ? .76f :
                        (SidePoint(side, 0f, 0f).x < 0f ? .91f : .83f);
                    target.Polygon(outline, a, b, c, d);
                    target.Polygon(Shade(stone ? light * .86f : light * .74f),
                        SidePoint(side, -.94f, .04f), SidePoint(side, .94f, .04f),
                        SidePoint(side, .91f, .96f), SidePoint(side, -.91f, .96f));

                    if (stone)
                    {
                        // Two broad masonry courses and staggered vertical joints.
                        for (int row = 1; row <= 2; row++)
                        {
                            float h = row / 3f;
                            target.Line(SidePoint(side, -.94f, h), SidePoint(side, .94f, h),
                                .028f, Shade(light * .60f));
                        }
                        for (int row = 0; row < 3; row++)
                        {
                            float x = row == 1 ? .22f : -.22f;
                            target.Line(SidePoint(side, x, row / 3f + .04f),
                                SidePoint(side, x, (row + 1) / 3f - .04f),
                                .025f, Shade(light * .62f));
                        }
                    }
                    else
                    {
                        Beam(target, SidePoint(side, -.84f, .08f), SidePoint(side, .84f, .90f),
                            .105f, Shade(.78f));
                        Beam(target, SidePoint(side, .84f, .08f), SidePoint(side, -.84f, .90f),
                            .105f, Shade(.82f));
                        foreach (float corner in new[] { -.88f, .88f })
                            Beam(target, SidePoint(side, corner, .02f), SidePoint(side, corner, .98f),
                                .13f, Shade(.82f));
                    }
                }
            }

            private void Deck()
            {
                // Deck is lowered slightly toward the viewer, matching the
                // Total Fog watchtower's map-space projection.
                Vector3 p0 = Point(-DeckHalf, -DeckHalf, 1f);
                Vector3 p1 = Point(-DeckHalf, DeckHalf, 1f);
                Vector3 p2 = Point(DeckHalf, DeckHalf, 1f);
                Vector3 p3 = Point(DeckHalf, -DeckHalf, 1f);
                p0.z -= .16f; p1.z -= .16f; p2.z -= .16f; p3.z -= .16f;
                body.Polygon(outline, p0, p1, p2, p3);
                body.Polygon(Shade(1.06f),
                    Inset(p0, p1, p2, p3, .07f, 0),
                    Inset(p0, p1, p2, p3, 0, .07f),
                    Inset(p0, p1, p2, p3, -.07f, 0),
                    Inset(p0, p1, p2, p3, 0, -.07f));

                // A pair of planks/joints, with orientation transformed with the tower.
                for (int i = -1; i <= 1; i++)
                {
                    float x = i * .22f;
                    Vector3 a = Point(x, -DeckHalf + .08f, 1f);
                    Vector3 b = Point(x, DeckHalf - .08f, 1f);
                    a.z -= .16f; b.z -= .16f;
                    body.Line(a, b, .022f, Shade(.68f));
                }

                // Thick fascia beams around the platform. The ladder opening is
                // intentionally left on the local south side.
                for (int side = 0; side < 4; side++)
                {
                    if (side == 0)
                    {
                        Fascia(side, -.98f, -.36f);
                        Fascia(side, .36f, .98f);
                    }
                    else Fascia(side, -.98f, .98f);
                }
            }

            private Vector3 Inset(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float x, float z)
            {
                return new Vector3((a.x + b.x + c.x + d.x) * .25f + x,
                    0f, (a.z + b.z + c.z + d.z) * .25f + z);
            }

            private void Fascia(int side, float from, float to)
            {
                Vector3 a = SidePoint(side, from, 1f); a.z -= .16f;
                Vector3 b = SidePoint(side, to, 1f); b.z -= .16f;
                Beam(body, a, b, .105f, Shade(.88f));
            }

            private void Rails()
            {
                // Low timber parapet on three sides, open at the ladder approach.
                for (int side = 0; side < 4; side++)
                {
                    if (side == 0)
                    {
                        Rail(side, -.98f, -.36f);
                        Rail(side, .36f, .98f);
                    }
                    else Rail(side, -.98f, .98f);
                }
            }

            private void Rail(int side, float from, float to)
            {
                Geometry target = SidePoint(side, 0f, 0f).z < 0f ? front : body;
                Beam(target, RailPoint(side, from, 1.28f), RailPoint(side, to, 1.28f),
                    stone ? .11f : .09f, Shade(1.02f));
                Beam(target, RailPoint(side, from, 1.12f), RailPoint(side, to, 1.12f),
                    .06f, Shade(.86f));
                foreach (float x in new[] { from, to })
                    Beam(target, RailPoint(side, x, 1f), RailPoint(side, x, 1.30f),
                        stone ? .10f : .085f, Shade(1.04f));
            }

            private Vector3 RailPoint(int side, float along, float height)
            {
                Vector3 p = SidePoint(side, along, height);
                p.z -= .16f;
                return p;
            }

            private void Ladder(Geometry target)
            {
                Color rope = Shade(.78f);
                // Two rope strands curve slightly; rung positions and entry rotate with local south.
                for (int strand = -1; strand <= 1; strand += 2)
                {
                    Vector3 top = Point(strand * .27f, -DeckHalf + .02f, 1.02f);
                    Vector3 mid = Point(strand * .29f, -1.02f, .50f);
                    Vector3 bottom = Point(strand * .31f, -1.48f, .02f);
                    Beam(target, top, mid, .045f, rope);
                    Beam(target, mid, bottom, .045f, rope);
                }
                for (int rung = 0; rung < 6; rung++)
                {
                    float t = (rung + .5f) / 6f;
                    float z = Mathf.Lerp(-1.48f, -DeckHalf + .02f, t);
                    float h = Mathf.Lerp(.02f, 1.02f, t);
                    Beam(target, Point(-.31f, z, h), Point(.31f, z, h),
                        .065f, Shade(1.10f));
                }
            }

            private void Beam(Geometry target, Vector3 a, Vector3 b, float width, Color color)
            {
                Color edge = outline;
                target.Line(a, b, width + .055f, edge);
                target.Line(a, b, width, color);
                Vector3 delta = b - a;
                Vector3 light = new Vector3(-delta.z, 0f, delta.x).normalized * width * .20f;
                target.Line(a + light, b + light, width * .18f, Color.Lerp(color, Color.white, .12f));
            }
        }

        private sealed class Geometry
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Color> colors = new List<Color>();
            private readonly List<int> triangles = new List<int>();
            private float depth;

            internal void Polygon(Color color, params Vector3[] points)
            {
                int start = vertices.Count;
                depth += .00002f;
                foreach (Vector3 p in points)
                {
                    vertices.Add(new Vector3(p.x, depth, p.z));
                    colors.Add(color);
                }
                bool reverse = Vector3.Cross(points[1] - points[0], points[2] - points[0]).y < 0f;
                for (int i = 1; i < points.Length - 1; i++)
                {
                    triangles.Add(start);
                    triangles.Add(start + (reverse ? i + 1 : i));
                    triangles.Add(start + (reverse ? i : i + 1));
                }
            }

            internal void Line(Vector3 a, Vector3 b, float width, Color color)
            {
                Vector3 delta = b - a;
                Vector3 normal = new Vector3(-delta.z, 0f, delta.x).normalized * width * .5f;
                Polygon(color, a - normal, a + normal, b + normal, b - normal);
            }

            internal Mesh Build(string meshName)
            {
                Mesh mesh = new Mesh { name = meshName };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
