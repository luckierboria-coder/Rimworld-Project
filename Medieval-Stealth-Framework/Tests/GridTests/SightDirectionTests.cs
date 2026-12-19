using MedievalStealth;

internal static class SightDirectionTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        // Eight 45-degree view directions mapped onto even registry sectors.
        Check(SightDirectionPolicy.Directions == 8, "Eight view directions");
        Check(SightDirectionPolicy.SectorFromAngle(0f) == 0, "North sector");
        Check(SightDirectionPolicy.SectorFromAngle(45f) == 2, "North-east sector");
        Check(SightDirectionPolicy.SectorFromAngle(90f) == 4, "East sector");
        Check(SightDirectionPolicy.SectorFromAngle(135f) == 6, "South-east sector");
        Check(SightDirectionPolicy.SectorFromAngle(180f) == 8, "South sector");
        Check(SightDirectionPolicy.SectorFromAngle(225f) == 10, "South-west sector");
        Check(SightDirectionPolicy.SectorFromAngle(270f) == 12, "West sector");
        Check(SightDirectionPolicy.SectorFromAngle(315f) == 14, "North-west sector");
        Check(SightDirectionPolicy.SectorFromAngle(360f) == 0, "Full turn wraps");
        Check(SightDirectionPolicy.SectorFromAngle(-45f) == 14, "Negative heading wraps");
        Check(SightDirectionPolicy.SectorFromAngle(22.4f) == 0 && SightDirectionPolicy.SectorFromAngle(22.6f) == 2,
            "Octant boundary at 22.5 degrees");
        Check(SightDirectionPolicy.SectorFromAngle(337.4f) == 14 && SightDirectionPolicy.SectorFromAngle(337.6f) == 0,
            "Wrap boundary at 337.5 degrees");
        Check(SightDirectionPolicy.SectorFromAngle(float.NaN) == 0, "Invalid heading is safe");
        // Offsets use the same convention as the registry cone math (dx, dz) = (sin, cos).
        Check(SightDirectionPolicy.SectorFromOffset(0, 1) == 0, "North offset");
        Check(SightDirectionPolicy.SectorFromOffset(1, 1) == 2, "Diagonal north-east offset");
        Check(SightDirectionPolicy.SectorFromOffset(1, 0) == 4, "East offset");
        Check(SightDirectionPolicy.SectorFromOffset(1, -1) == 6, "Diagonal south-east offset");
        Check(SightDirectionPolicy.SectorFromOffset(0, -1) == 8, "South offset");
        Check(SightDirectionPolicy.SectorFromOffset(-1, -1) == 10, "Diagonal south-west offset");
        Check(SightDirectionPolicy.SectorFromOffset(-1, 0) == 12, "West offset");
        Check(SightDirectionPolicy.SectorFromOffset(-1, 1) == 14, "Diagonal north-west offset");
        Check(SightDirectionPolicy.SectorFromOffset(0, 0) == 0, "Zero offset is safe");
        // Every sector is a valid even registry sector and every octant is reachable.
        var seen = new HashSet<int>();
        for (int octant = 0; octant < 8; octant++)
        {
            int sector = SightDirectionPolicy.SectorFromAngle(octant * 45f);
            Check(sector == octant * 2 && sector >= 0 && sector < 16, "Octant maps to even registry sector");
            seen.Add(sector);
        }
        Check(seen.Count == 8, "All eight directions are distinct");
        Console.WriteLine("MFSF sight direction: eight 45-degree view directions mapped to even registry sectors passed.");
    }
}
