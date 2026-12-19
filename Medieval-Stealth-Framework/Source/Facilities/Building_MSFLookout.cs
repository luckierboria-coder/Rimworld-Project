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
    /// All upright parts are drawn on vertical faces (no tapering, no leaning
    /// struts, no bent ladder) so the silhouette stays square under the
    /// top-down oblique projection used by RimWorld.
    /// </summary>
    public sealed class Building_MSFLookout : Building
    {
        private const float PlatformHeight = 1.65f;
        private const float WallHalf = 1.08f;
        private const float DeckHalf = 1.28f;
        private const float RailTop = 1.29f;
        private const float RailMid = 1.14f;
        private const float RailPostTop = 1.33f;
        private const float LadderGap = 0.34f;
        private Mesh bodyMesh;
        private Mesh frontMesh;
        private Material material;
        private Rot4 cachedRotation;
        private ThingDef cachedStuff;
        private Color cachedColor;

        private bool IsStone => Stuff?.stuffProps?.categories?.Any(category => category.defName == "Stony") == true;
        private bool IsWood => Stuff?.stuffProps?.categories?.Any(category => category.defName == "Woody") == true;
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
            material = MaterialPool.MatFrom(new MaterialRequest(BaseContent.WhiteTex, ShaderDatabase.Cutout));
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
                int frontSide = -1;
                for (int side = 0; side < 4; side++)
                {
                    if (!IsVisibleFace(side)) continue;
                    frontSide = side;
                    Wall(body, side);
                }
                if (frontSide >= 0) WallDetails(body, frontSide);

                // The ladder sits on local south (side 0). It is part of the
                // foreground mesh when that face is visible; otherwise it is
                // hidden behind the deck or shows as a clean edge-on strip.
                Ladder(frontSide == 0 ? front : body);

                Deck();

                for (int side = 0; side < 4; side++)
                {
                    float width, depth;
                    SideInfo(side, out width, out depth);
                    Geometry target = side == 0 ? front : body;
                    if (width <= .1f)
                    {
                        EdgeRail(target, side);
                    }
                    else if (side == 0)
                    {
                        Rail(target, side, -1f, -LadderGap);
                        Rail(target, side, LadderGap, 1f);
                    }
                    else
                    {
                        Rail(target, side, -1f, 1f);
                    }
                }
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

            // Point on a vertical face. Unlike the old tapered side point the
            // extent is fixed, so walls, rails and the ladder stay plumb.
            private Vector3 FacePoint(int side, float along, float height, float extent)
            {
                switch (side)
                {
                    case 0: return Point(along * extent, -extent, height);
                    case 1: return Point(extent, along * extent, height);
                    case 2: return Point(along * extent, extent, height);
                    default: return Point(-extent, along * extent, height);
                }
            }

            private Vector3 DeckEdge(int side, float along, float height)
            {
                return FacePoint(side, along, height, DeckHalf);
            }

            private void SideInfo(int side, out float width, out float depth)
            {
                Vector3 a = FacePoint(side, -1f, 0f, WallHalf);
                Vector3 b = FacePoint(side, 1f, 0f, WallHalf);
                width = Mathf.Abs(b.x - a.x);
                depth = (a.z + b.z) * .5f;
            }

            private bool IsVisibleFace(int side)
            {
                float width, depth;
                SideInfo(side, out width, out depth);
                return width > .1f && depth < -.01f;
            }

            private void Wall(Geometry target, int side)
            {
                target.Polygon(outline,
                    FacePoint(side, -1f, 0f, WallHalf), FacePoint(side, 1f, 0f, WallHalf),
                    FacePoint(side, 1f, 1f, WallHalf), FacePoint(side, -1f, 1f, WallHalf));
                target.Polygon(Shade(stone ? .84f : .80f),
                    FacePoint(side, -.95f, .025f, WallHalf), FacePoint(side, .95f, .025f, WallHalf),
                    FacePoint(side, .95f, .975f, WallHalf), FacePoint(side, -.95f, .975f, WallHalf));
            }

            private void WallDetails(Geometry target, int side)
            {
                if (stone)
                {
                    // Clean masonry courses with symmetric staggered joints.
                    foreach (float h in new[] { .30f, .58f })
                        target.Line(FacePoint(side, -.95f, h, WallHalf), FacePoint(side, .95f, h, WallHalf),
                            .035f, Shade(.62f));
                    float[] rows = { .04f, .30f, .58f };
                    for (int row = 0; row < 3; row++)
                    {
                        float h0 = rows[row];
                        float h1 = row < 2 ? rows[row + 1] : .86f;
                        float[] xs = row % 2 == 0 ? new[] { -.42f, .42f } : new[] { -.72f, 0f, .72f };
                        foreach (float x in xs)
                            target.Line(FacePoint(side, x, h0 + .025f, WallHalf),
                                FacePoint(side, x, h1 - .025f, WallHalf),
                                .03f, Shade(.64f));
                    }
                }
                else
                {
                    // Symmetric crossed braces.
                    Beam(target, FacePoint(side, -.82f, .10f, WallHalf), FacePoint(side, .82f, .74f, WallHalf),
                        .09f, Shade(.92f));
                    Beam(target, FacePoint(side, .82f, .10f, WallHalf), FacePoint(side, -.82f, .74f, WallHalf),
                        .09f, Shade(.92f));
                }

                // Straight corner posts, sill and top band.
                foreach (float along in new[] { -.96f, .96f })
                    Beam(target, FacePoint(side, along, .02f, WallHalf), FacePoint(side, along, .88f, WallHalf),
                        .14f, Shade(.74f));
                Beam(target, FacePoint(side, -.96f, .055f, WallHalf), FacePoint(side, .96f, .055f, WallHalf),
                    .12f, Shade(.72f));
                Beam(target, FacePoint(side, -.96f, .815f, WallHalf), FacePoint(side, .96f, .815f, WallHalf),
                    .11f, Shade(.76f));
            }

            private void Deck()
            {
                // Front fascia sits just under the deck lip and overlaps it, so
                // no background gap can show between platform and wall.
                for (int side = 0; side < 4; side++)
                {
                    float width, depth;
                    SideInfo(side, out width, out depth);
                    if (width <= .1f || depth >= -.01f) continue;
                    Beam(body, DeckEdge(side, -1f, .975f), DeckEdge(side, 1f, .975f), .12f, Shade(.66f));
                }

                Vector3 p0 = Point(-DeckHalf, -DeckHalf, 1f);
                Vector3 p1 = Point(-DeckHalf, DeckHalf, 1f);
                Vector3 p2 = Point(DeckHalf, DeckHalf, 1f);
                Vector3 p3 = Point(DeckHalf, -DeckHalf, 1f);
                body.Polygon(outline, p0, p1, p2, p3);
                const float inset = .07f;
                Vector3 q0 = Point(-DeckHalf + inset, -DeckHalf + inset, 1f);
                Vector3 q1 = Point(-DeckHalf + inset, DeckHalf - inset, 1f);
                Vector3 q2 = Point(DeckHalf - inset, DeckHalf - inset, 1f);
                Vector3 q3 = Point(DeckHalf - inset, -DeckHalf + inset, 1f);
                body.Polygon(Shade(1.07f), q0, q1, q2, q3);

                // Even plank joints running along the local X axis.
                const float step = .26f;
                for (int i = -4; i <= 4; i++)
                {
                    float z = i * step;
                    if (Mathf.Abs(z) > DeckHalf - inset - .06f) continue;
                    Vector3 a = Point(-DeckHalf + inset + .04f, z, 1f);
                    Vector3 b = Point(DeckHalf - inset - .04f, z, 1f);
                    body.Line(a, b, .028f, Shade(.78f));
                }
            }

            private void EdgeRail(Geometry target, int side)
            {
                // Face seen edge-on: one continuous vertical bar, no ladder gap.
                Beam(target, DeckEdge(side, -1f, RailTop), DeckEdge(side, 1f, RailTop),
                    .07f, Shade(1.0f));
            }

            private void Rail(Geometry target, int side, float from, float to)
            {
                // Posts first so the rails read as one continuous bar.
                var posts = new List<float> { from, to };
                if (from <= -.99f && to >= .99f) posts.Add(0f);
                foreach (float along in posts)
                    Beam(target, DeckEdge(side, along, 1f), DeckEdge(side, along, RailPostTop),
                        stone ? .10f : .085f, Shade(1.05f));
                Beam(target, DeckEdge(side, from, RailMid), DeckEdge(side, to, RailMid),
                    .055f, Shade(.88f));
                Beam(target, DeckEdge(side, from, RailTop), DeckEdge(side, to, RailTop),
                    stone ? .095f : .085f, Shade(1.03f));
            }

            private void Ladder(Geometry target)
            {
                // Straight ladder on the local south face; rungs stay level.
                float z = -DeckHalf - .045f;
                foreach (float x in new[] { -.24f, .24f })
                    Beam(target, Point(x, z, .02f), Point(x, z, 1.02f), .055f, Shade(.90f));
                for (int rung = 0; rung < 6; rung++)
                {
                    float h = .14f + rung * .155f;
                    Beam(target, Point(-.24f, z, h), Point(.24f, z, h), .055f, Shade(1.04f));
                }
            }

            private void Beam(Geometry target, Vector3 a, Vector3 b, float width, Color color)
            {
                target.Line(a, b, width + .05f, outline);
                target.Line(a, b, width, color);
                Vector3 delta = b - a;
                Vector3 light = new Vector3(-delta.z, 0f, delta.x).normalized * width * .18f;
                target.Line(a + light, b + light, width * .16f, Color.Lerp(color, Color.white, .14f));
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
