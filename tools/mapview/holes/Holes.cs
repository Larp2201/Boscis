using System; using System.IO; using System.Collections.Generic; using System.Threading.Tasks; using System.Globalization; using UnityEngine;
namespace Boscis { public static class Holes {
  static void Save(string name, List<CaveMesh.Part> parts) {
    using (var w = new BinaryWriter(File.Create(name))) foreach (var p in parts) for (int i = 0; i < p.Triangles.Count; i++) { var v = p.Points[p.Triangles[i]]; w.Write(v.x); w.Write(v.y); w.Write(v.z); }
    Console.WriteLine(name);
  }
  static void Pts(string name, CaveMesh c, Vector3 min, Vector3 max) { // air spots
    using (var w = new StreamWriter(name)) for (float x = min.x; x < max.x; x += 1.5f) for (float y = min.y; y < max.y; y += 1.5f) for (float z = min.z; z < max.z; z += 1.5f) if (c.Distance(new Vector3(x, y, z)) < -0.7f) w.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0} {1} {2}", x, y, z)); }
  public static void Main(string[] a) {
    string d = a[0]; var jobs = new List<Action>();
    jobs.Add(() => { var c = MineCave.Plan(); Save(d + "/mine.bin", c.Dig(MineCave.Min, MineCave.Max, MineCave.Cell)); Pts(d + "/mine.txt", c, MineCave.Min, MineCave.Max); });
    foreach (var z0 in CaveZone.All) { var z = z0; jobs.Add(() => { Save(d + "/zone" + z.Depth + ".bin", z.Plan.Dig(z.Min, z.Max, 0.9f)); Pts(d + "/zone" + z.Depth + ".txt", z.Plan, z.Min, z.Max); }); }
    jobs.Add(() => { var c = MineshaftMap.PlanX(); Save(d + "/shaft.bin", c.Dig(MineshaftMap.MinX, MineshaftMap.MaxX, MineshaftMap.CellX)); Pts(d + "/shaft.txt", c, MineshaftMap.MinX, MineshaftMap.MaxX); });
    Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = 3 }, j => j());
  } } }
