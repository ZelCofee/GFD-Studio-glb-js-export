using GFDLibrary;
using GFDLibrary.Models;
var path = @"S:\Persona Navigator\Assets\Velvet Room\scenes\assets\asset-002.GMD";
var pack = Resource.Load<ModelPack>(path);
var meshes = pack.Model.Nodes.SelectMany(n => n.Meshes.Select(m => (Node:n, Mesh:m))).ToList();
Console.WriteLine($"nodes={pack.Model.Nodes.Count()} meshes={meshes.Count} materials={pack.Materials?.Count ?? 0}");
foreach (var x in meshes.Where(x => x.Mesh.ColorChannels.Any(c => c != null))) Console.WriteLine($"vertex color: node={x.Node.Name}; mesh={x.Mesh.Name}; channels={string.Join(',', x.Mesh.ColorChannels.Select((c,i)=>(c,i)).Where(t=>t.c!=null).Select(t=>$"{t.i}:{t.c!.Length}"))}; material={x.Mesh.MaterialName}");
foreach (var m in pack.Materials?.Values ?? Enumerable.Empty<GFDLibrary.Materials.Material>()) if (m.Flags.HasFlag(GFDLibrary.Materials.MaterialFlags.HasVertexColors)) Console.WriteLine($"material vertex color: {m.Name} flags={m.Flags}");
