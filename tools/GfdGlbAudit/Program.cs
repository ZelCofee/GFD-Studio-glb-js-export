using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using GFDLibrary;
using GFDLibrary.Animations;
using GFDLibrary.Conversion;
using GFDLibrary.Graphics;
using GFDLibrary.Materials;
using GFDLibrary.Models;

// Compare a GFD ModelPack (.GMD) with the GLB generated from that same pack.
// The report emphasizes data presence/representation so this can be rerun after
// exporter changes without depending on a renderer or external packages.
var inputDir = args.Length > 0 ? args[0] : @"S:\vv\room\scene\assets";
var outputPath = args.Length > 1 ? args[1] : Path.Combine("artifacts", "gfd-glb-audit", "report.md");
var reexport = args.Skip(2).Any(arg => string.Equals(arg, "--reexport", StringComparison.OrdinalIgnoreCase));
var sourceGmds = Directory.EnumerateFiles(inputDir, "*.GMD")
    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
    .ToList();
string? roundTripDirectory = null;
var reexportReports = new Dictionary<string, GlbExportReport>(StringComparer.OrdinalIgnoreCase);
if (reexport)
{
    roundTripDirectory = Path.Combine(Path.GetTempPath(), "GfdGlbAuditRoundtrip", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(roundTripDirectory);
    foreach (var gmd in sourceGmds)
    {
        var pack = Resource.Load<ModelPack>(gmd) ?? throw new InvalidDataException($"GMD did not load as ModelPack: {gmd}");
        var animations = (pack.AnimationPack?.Animations ?? new List<Animation>())
            .Select((animation, index) => new GlbAnimationSource { Name = $"clip-{index + 1:000}", Animation = animation })
            .ToList();
        var glbPath = Path.Combine(roundTripDirectory, Path.GetFileNameWithoutExtension(gmd) + ".glb");
        var exportReport = GlbExporter.Export(pack, animations, glbPath, new GlbExportOptions
        {
            KeepAlpha = true,
            MaxTextureSize = 0,
            IncludeBlendAnimations = true,
            RemoveDuplicateAnimations = false,
            WriteJsModule = false,
            KeepGlb = true,
        });
        reexportReports[gmd] = exportReport;
    }
}
var pairs = sourceGmds
    .Select(gmd => (Gmd: gmd, Glb: reexport ? Path.Combine(roundTripDirectory!, Path.GetFileNameWithoutExtension(gmd) + ".glb") : Path.ChangeExtension(gmd, ".glb")))
    .Where(pair => File.Exists(pair.Glb))
    .OrderBy(pair => pair.Gmd, StringComparer.OrdinalIgnoreCase)
    .ToList();

if (pairs.Count == 0)
{
    Console.Error.WriteLine($"No matching .GMD/.glb pairs found in: {inputDir}");
    return 2;
}

var report = new StringBuilder();
report.AppendLine("# GMD–GLB audit");
report.AppendLine();
report.AppendLine($"Generated: {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}");
report.AppendLine($"Input: `{inputDir}`");
report.AppendLine();
report.AppendLine(reexport
    ? "The GLBs in this report were regenerated from the paired GMDs in a temporary directory using the current exporter. The mesh pairing follows source traversal order and the exporter's per-node mesh order. This checks export preservation without overwriting the user's existing GLBs."
    : "The mesh pairing follows source traversal order and the exporter's per-node mesh order. Attributes and metadata are compared by their presence, counts, and values where the formats permit it. This is a data audit; it does not infer visual lighting behavior.");
report.AppendLine();

foreach (var pair in pairs)
{
    try
    {
    AuditPair(pair.Gmd, pair.Glb, report, reexport);
    if (reexportReports.TryGetValue(pair.Gmd, out var exportReport) && exportReport.Warnings.Count > 0)
    {
        report.AppendLine("### Exporter warnings");
        report.AppendLine();
        foreach (var warning in exportReport.Warnings)
            report.AppendLine($"- {warning}");
        report.AppendLine();
    }
    }
    catch (Exception ex)
    {
        report.AppendLine($"## {Path.GetFileNameWithoutExtension(pair.Gmd)} — audit error");
        report.AppendLine();
        report.AppendLine($"Could not finish this pair: `{ex.GetType().Name}: {ex.Message}`");
        report.AppendLine();
    }
}

if (roundTripDirectory != null && Directory.Exists(roundTripDirectory))
    Directory.Delete(roundTripDirectory, recursive: true);

Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
File.WriteAllText(outputPath, report.ToString(), new UTF8Encoding(false));
Console.WriteLine(Path.GetFullPath(outputPath));
return 0;

static void AuditPair(string gmdPath, string glbPath, StringBuilder report, bool temporaryGlb = false)
{
    var pack = Resource.Load<ModelPack>(gmdPath) ?? throw new InvalidDataException("GMD did not load as ModelPack.");
    var model = pack.Model ?? throw new InvalidDataException("GMD has no model.");
    using var glb = GlbDocument.Open(glbPath);
    var sourceMeshes = model.Nodes.SelectMany(node =>
    {
        var valid = node.Meshes.Where(mesh => mesh.Vertices is { Length: > 0 } && mesh.Triangles is { Length: > 0 }).ToList();
        return valid.Select((mesh, ordinal) => new SourceMesh(node, mesh, ordinal));
    }).ToList();
    var gltfMeshes = glb.GetArray("meshes").EnumerateArray().ToList();
    var sourceMaterials = pack.Materials?.Values.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList() ?? new List<Material>();
    var gltfMaterials = glb.GetArray("materials").EnumerateArray().ToList();
    var gltfMaterialsByName = gltfMaterials
        .Where(m => m.TryGetProperty("name", out _))
        .GroupBy(m => m.GetProperty("name").GetString() ?? "", StringComparer.OrdinalIgnoreCase)
        .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

    report.AppendLine($"## {Path.GetFileNameWithoutExtension(gmdPath)}");
    report.AppendLine();
    report.AppendLine($"- GMD: `{gmdPath}` ({new FileInfo(gmdPath).Length:N0} bytes)");
    report.AppendLine(temporaryGlb
        ? $"- GLB: exportação temporária atual ({new FileInfo(glbPath).Length:N0} bytes; removida após a auditoria)"
        : $"- GLB: `{glbPath}` ({new FileInfo(glbPath).Length:N0} bytes)");
    report.AppendLine($"- Meshes: GMD {sourceMeshes.Count}, GLB {gltfMeshes.Count}; nodes: GMD {model.Nodes.Count()}, GLB {glb.GetArray("nodes").GetArrayLength()}");
    report.AppendLine($"- Materials: GMD {sourceMaterials.Count}, GLB {gltfMaterials.Count}; embedded images: {glb.ArrayOrEmpty("images").GetArrayLength()}, textures: {glb.ArrayOrEmpty("textures").GetArrayLength()}");
    report.AppendLine($"- Skeleton: GMD bones {model.Bones?.Count ?? 0}, GLB skins {glb.ArrayOrEmpty("skins").GetArrayLength()}" +
        (glb.ArrayOrEmpty("skins").GetArrayLength() > 0 ? $", joints {glb.GetArray("skins")[0].GetProperty("joints").GetArrayLength()}" : ""));
    var sourceAnimations = pack.AnimationPack?.Animations?.Count ?? 0;
    var sourceBlendAnimations = pack.AnimationPack?.BlendAnimations?.Count ?? 0;
    var sourceAnimationsWithControllers = pack.AnimationPack?.Animations?.Count(animation => animation.Controllers?.Count > 0) ?? 0;
    var sourceAnimationsWithoutControllers = sourceAnimations - sourceAnimationsWithControllers;
    report.AppendLine($"- Animations in this GMD pack: {sourceAnimations} regular ({sourceAnimationsWithControllers} with controllers, {sourceAnimationsWithoutControllers} without controllers), {sourceBlendAnimations} blend; GLB: {glb.ArrayOrEmpty("animations").GetArrayLength()} animations");
    report.AppendLine();

    var meshRows = new List<string>();
    var lostColors = 0;
    var lostUvs = 0;
    var colorValueMismatchCount = 0;
    var uvValueMismatchCount = 0;
    var weightMismatchCount = 0;
    var jointMismatchCount = 0;
    var meshesWithOverFourWeights = 0;
    var droppedWeightSum = 0.0;
    var meshCount = Math.Min(sourceMeshes.Count, gltfMeshes.Count);
    for (var i = 0; i < meshCount; i++)
    {
        var src = sourceMeshes[i];
        var primitive = gltfMeshes[i].GetProperty("primitives").EnumerateArray().FirstOrDefault();
        if (primitive.ValueKind != JsonValueKind.Object) continue;
        var attrs = primitive.TryGetProperty("attributes", out var a) ? a : default;
        var gmdColors = Enumerable.Range(0, 3).Where(ch => src.Mesh.ColorChannels[ch] is { Length: > 0 }).ToList();
        var glbColors = Enumerable.Range(0, 3).Where(ch => attrs.ValueKind == JsonValueKind.Object && attrs.TryGetProperty($"COLOR_{ch}", out _)).ToList();
        var gmdUvs = Enumerable.Range(0, 3).Where(ch => src.Mesh.TexCoordChannels[ch] is { Length: > 0 }).ToList();
        var glbUvs = Enumerable.Range(0, 3).Where(ch => attrs.ValueKind == JsonValueKind.Object && attrs.TryGetProperty($"TEXCOORD_{ch}", out _)).ToList();
        var missingColors = gmdColors.Except(glbColors).ToList();
        var missingUvs = gmdUvs.Except(glbUvs).ToList();
        if (missingColors.Count > 0) lostColors++;
        if (missingUvs.Count > 0) lostUvs++;

        var colorStatus = CompareVertexChannels(src.Mesh.ColorChannels, glb, attrs, out var colorDiffs);
        var uvStatus = CompareUvChannels(src.Mesh.TexCoordChannels, glb, attrs, out var uvDiffs);
        colorValueMismatchCount += colorDiffs;
        uvValueMismatchCount += uvDiffs;

        var weightedVertices = 0;
        var overFourVertices = 0;
        var droppedForMesh = 0.0;
        var weightMismatches = 0;
        var jointMismatches = 0;
        var jointIndexByNode = (model.Bones ?? new()).Select((bone, index) => (bone, index))
            .GroupBy(x => x.bone.NodeIndex).Select((group, jointIndex) => (NodeIndex: group.Key, JointIndex: jointIndex))
            .ToDictionary(x => x.NodeIndex, x => x.JointIndex);
        var weightAccessor = attrs.ValueKind == JsonValueKind.Object && attrs.TryGetProperty("WEIGHTS_0", out var wa) ? wa.GetInt32() : -1;
        var jointAccessor = attrs.ValueKind == JsonValueKind.Object && attrs.TryGetProperty("JOINTS_0", out var ja) ? ja.GetInt32() : -1;
        if (src.Mesh.VertexWeights != null)
        {
            for (var vertexIndex = 0; vertexIndex < src.Mesh.VertexWeights.Length; vertexIndex++)
            {
                var weight = src.Mesh.VertexWeights[vertexIndex];
                var rawWeights = weight.Weights ?? Array.Empty<float>();
                var rawIndices = weight.Indices ?? Array.Empty<ushort>();
                var usedIndices = Enumerable.Range(0, Math.Min(rawWeights.Length, rawIndices.Length)).Where(j => rawWeights[j] > 0).ToList();
                var used = usedIndices.Select(j => rawWeights[j]).ToArray();
                if (used.Length == 0) continue;
                weightedVertices++;
                if (used.Length > 4)
                {
                    overFourVertices++;
                    droppedForMesh += used.Skip(4).Sum();
                }

                if (weightAccessor >= 0 && jointAccessor >= 0 && vertexIndex < glb.Accessor(weightAccessor).Count && vertexIndex < glb.Accessor(jointAccessor).Count)
                {
                    var selected = usedIndices.Take(4).ToList();
                    var total = selected.Sum(j => rawWeights[j]);
                    for (var component = 0; component < 4; component++)
                    {
                        var expectedWeight = total > 0 && component < selected.Count ? rawWeights[selected[component]] / total : component == 0 && selected.Count == 0 ? 1f : 0f;
                        var actualWeight = glb.AccessorValue(weightAccessor, vertexIndex, component);
                        if (Math.Abs(actualWeight - expectedWeight) > 1e-5) weightMismatches++;
                        if (component < selected.Count)
                        {
                            var paletteIndex = rawIndices[selected[component]];
                            if (model.Bones == null || paletteIndex >= model.Bones.Count || !jointIndexByNode.TryGetValue(model.Bones[paletteIndex].NodeIndex, out var expectedJoint) || glb.AccessorValue(jointAccessor, vertexIndex, component) != expectedJoint)
                                jointMismatches++;
                        }
                    }
                }
            }
        }
        if (overFourVertices > 0) meshesWithOverFourWeights++;
        droppedWeightSum += droppedForMesh;
        weightMismatchCount += weightMismatches;
        jointMismatchCount += jointMismatches;
        var srcMaterial = src.Mesh.MaterialName ?? "(none)";
        var glbMaterial = "?";
        if (primitive.TryGetProperty("material", out var materialIndex) && materialIndex.GetInt32() >= 0 && materialIndex.GetInt32() < gltfMaterials.Count)
            glbMaterial = gltfMaterials[materialIndex.GetInt32()].TryGetProperty("name", out var mn) ? mn.GetString() ?? "(unnamed)" : "(unnamed)";

        meshRows.Add($"| {i} | `{Escape(src.Node.Name)}[{src.Ordinal}]` | {src.Mesh.VertexCount} / {AccessorCount(glb, attrs, "POSITION")} | {src.Mesh.TriangleCount} / {IndexCount(glb, primitive)} | {colorStatus} | {uvStatus} | {weightedVertices} | {overFourVertices} / {droppedForMesh:F4} | `{Escape(srcMaterial)}` → `{Escape(glbMaterial)}` |");
    }

    report.AppendLine("### Meshes (GMD → GLB)");
    report.AppendLine();
    report.AppendLine("Cores e UVs listam canal por canal; `OK` significa que os valores foram comparados vértice a vértice (tolerância 1/255 para cor e 1e-6 para UV). `ausente`/`diferente` indica perda ou alteração.");
    report.AppendLine();
    report.AppendLine("| # | GMD node / mesh | Vértices GMD / GLB | Triângulos GMD / GLB | Valores de cor | Valores UV | Vértices com peso | >4 influências / soma descartada | Material GMD → GLB |");
    report.AppendLine("|---:|---|---:|---:|---|---|---:|---:|---|");
    foreach (var row in meshRows) report.AppendLine(row);
    if (sourceMeshes.Count != gltfMeshes.Count)
        report.AppendLine($"\n**Contagem de malhas divergente:** {sourceMeshes.Count} no GMD contra {gltfMeshes.Count} no GLB; {Math.Abs(sourceMeshes.Count - gltfMeshes.Count)} malha(s) sem par por ordem.");
    report.AppendLine();
    report.AppendLine($"Resumo de atributos: {lostColors}/{meshCount} malhas perdem canal de cor; {lostUvs}/{meshCount} perdem canal UV; {colorValueMismatchCount} valores de cor e {uvValueMismatchCount} valores UV diferentes. {meshesWithOverFourWeights} malhas têm vértices com mais de quatro influências; soma dos pesos a partir da quinta entrada (a ordem original da paleta, sem normalizar) = {droppedWeightSum:F4}. Diferenças de pesos: {weightMismatchCount} componentes; diferenças de joint remapeado: {jointMismatchCount}.");
    report.AppendLine();

    report.AppendLine("### Materiais (GMD → GLB)");
    report.AppendLine();
    report.AppendLine("| Material | Cores GFD / extras | Mapas GFD → extras.gfd | Configuração GFD → glTF core/extras |");
    report.AppendLine("|---|---|---|---|");
    var missingGltfMaterials = 0;
    var missingExtrasMaps = 0;
    var materialColorMismatches = 0;
    var comparedMaterialColors = 0;
    var materialConfigMismatches = 0;
    var comparedMaterialConfigs = 0;
    foreach (var material in sourceMaterials)
    {
        if (!gltfMaterialsByName.TryGetValue(material.Name ?? "", out var gm))
        {
            missingGltfMaterials++;
            report.AppendLine($"| `{Escape(material.Name)}` | — | — | **material ausente no GLB** |");
            continue;
        }

        var extrasGfd = gm.TryGetProperty("extras", out var ex) && ex.TryGetProperty("gfd", out var gfd) ? gfd : default;
        var colorSummary = CompareColors(material, extrasGfd, out var comparedColors, out var mismatchedColors);
        comparedMaterialColors += comparedColors;
        materialColorMismatches += mismatchedColors;
        var sourceMaps = GetMaps(material);
        var mapsText = new List<string>();
        foreach (var map in sourceMaps)
        {
            JsonElement mapJson = default;
            var mapped = extrasGfd.ValueKind == JsonValueKind.Object && extrasGfd.TryGetProperty("maps", out var mapObj) && mapObj.TryGetProperty(map.Key, out mapJson);
            if (!mapped)
            {
                missingExtrasMaps++;
                mapsText.Add($"{map.Key}:{Escape(map.Value)} → **ausente**");
            }
            else
            {
                var exportedName = mapJson.TryGetProperty("name", out var n) ? n.GetString() : "?";
                var texIndex = mapJson.TryGetProperty("texture", out var t) ? t.ToString() : "?";
                var textureExists = int.TryParse(texIndex, out var ti) && ti >= 0 && ti < glb.ArrayOrEmpty("textures").GetArrayLength();
                mapsText.Add($"{map.Key}:{Escape(map.Value)} → {Escape(exportedName)} (texture {texIndex}{(textureExists ? "" : ", sem textura GLB")})");
            }
        }

        var configSummary = CompareMaterialConfig(material, extrasGfd, out var comparedConfig, out var mismatchedConfig);
        comparedMaterialConfigs += comparedConfig;
        materialConfigMismatches += mismatchedConfig;
        var sourceTexCount = sourceMaps.Count;
        var format = material.METAPHOR_UseMaterialParameterSet ? "Metaphor parameter set" : "legacy color set";
        var cfg = $"{material.DrawMethod}, alphaClip={material.AlphaClip}/{material.AlphaClipMode}, flags={material.Flags}; campos estáticos GFD {configSummary}; {sourceTexCount} mapas GFD";
        if (!HasCoreTexture(gm, "baseColorTexture") && material.DiffuseMap != null) cfg += "; diffuse não está em PBR core";
        if (!HasCoreTexture(gm, "normalTexture") && material.NormalMap != null) cfg += "; normal só extras";
        if (!HasCoreTexture(gm, "emissiveTexture") && (material.GlowMap != null || material.NightMap != null)) cfg += "; glow/night só extras";
        report.AppendLine($"| `{Escape(material.Name)}` | {format}; {colorSummary} | {string.Join("; ", mapsText)} | {Escape(cfg)} |");
    }
    report.AppendLine();
    report.AppendLine($"Resumo de materiais: {missingGltfMaterials} materiais fonte ausentes no GLB; {missingExtrasMaps} mapas fonte sem entrada em extras.gfd; cores com {materialColorMismatches}/{comparedMaterialColors} componentes diferentes; flags/configurações com {materialConfigMismatches}/{comparedMaterialConfigs} campos diferentes.");
    report.AppendLine();

    var textureSettings = sourceMaterials.SelectMany(GetMaps).Select(x => x.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    var srcTexDictCount = pack.Textures?.Count ?? 0;
    report.AppendLine("### Texturas, esqueleto e animações");
    report.AppendLine();
    report.AppendLine($"- Texturas nomeadas em materiais: {textureSettings.Count}; entradas no dicionário do GMD: {srcTexDictCount}; imagens incorporadas no GLB: {glb.ArrayOrEmpty("images").GetArrayLength()} ({string.Join(", ", glb.ArrayOrEmpty("images").EnumerateArray().GroupBy(image => image.TryGetProperty("mimeType", out var mime) ? mime.GetString() ?? "sem MIME" : "sem MIME").Select(group => $"{group.Key}: {group.Count()}"))}).");
    var (samplerMapCount, minFilterDiffs, magFilterDiffs, wrapUDiffs, wrapVDiffs, rawSamplerDiffs, samplerSamples) = CompareTextureSamplers(sourceMaterials, gltfMaterialsByName, glb);
    report.AppendLine($"- Samplers por mapa: comparados {samplerMapCount}; diferenças glTF em minificação {minFilterDiffs}, magnificação {magFilterDiffs}, wrap U {wrapUDiffs}, wrap V {wrapVDiffs}; parâmetros GFD originais ausentes/diferentes em extras {rawSamplerDiffs}.");
    if (samplerSamples.Count > 0) report.AppendLine("- Exemplos de diferenças de sampler: " + string.Join("; ", samplerSamples));
    else report.AppendLine("- Os parâmetros de sampler por mapa conferem com o GLB.");
    var glbSkin = glb.ArrayOrEmpty("skins").EnumerateArray().FirstOrDefault();
    var sourceBoneCount = model.Bones?.Count ?? 0;
    var glbJointArray = glbSkin.ValueKind == JsonValueKind.Object && glbSkin.TryGetProperty("joints", out var joints) ? joints : default;
    var exportedJoints = glbJointArray.ValueKind == JsonValueKind.Array ? glbJointArray.GetArrayLength() : 0;
    var hasInverseBinds = glbSkin.ValueKind == JsonValueKind.Object && glbSkin.TryGetProperty("inverseBindMatrices", out _);
    var sourceUniqueBoneNodes = model.Bones?.Select(b => b.NodeIndex).Distinct().Count() ?? 0;
    var duplicateBoneNodes = model.Bones?.GroupBy(b => b.NodeIndex).Where(g => g.Count() > 1).ToList() ?? new List<IGrouping<ushort, Bone>>();
    var conflictingInverseBindGroups = duplicateBoneNodes.Count(group => group.Skip(1).Any(bone => !MatrixNearlyEqual(group.First().InverseBindMatrix, bone.InverseBindMatrix)));
    var comparedInverseBindEntries = 0;
    var matchingInverseBindEntries = 0;
    if (hasInverseBinds && glbSkin.TryGetProperty("inverseBindMatrices", out var ibmAccessor))
    {
        var glbJoints = glbJointArray.EnumerateArray().Select(x => x.GetInt32()).ToList();
        var sourceNodeToJoint = glbJoints.Select((nodeIndex, jointIndex) => (nodeIndex, jointIndex)).ToDictionary(x => x.nodeIndex, x => x.jointIndex);
        var accessorIndex = ibmAccessor.GetInt32();
        foreach (var bone in model.Bones ?? new List<Bone>())
        {
            if (!sourceNodeToJoint.TryGetValue(bone.NodeIndex, out var jointIndex)) continue;
            comparedInverseBindEntries++;
            if (MatrixMatchesAccessor(bone.InverseBindMatrix, glb, accessorIndex, jointIndex)) matchingInverseBindEntries++;
        }
    }
    report.AppendLine($"- Esqueleto: {sourceBoneCount} entradas de paleta no GMD, {sourceUniqueBoneNodes} nós de osso únicos → {exportedJoints} joints GLB; inverseBindMatrices {(hasInverseBinds ? "presente" : "ausente")}; repetição de nó com matrizes diferentes: {conflictingInverseBindGroups} grupo(s); entradas GMD iguais à matriz GLB: {matchingInverseBindEntries}/{comparedInverseBindEntries}.");
    if (sourceBoneCount > 0)
        report.AppendLine("  A comparação acima é de valores armazenados. O exportador usa as matrizes de paleta GFD para assar a pose de repouso nos vértices (`Mesh.Transform`) e então grava a inversa do transform do nó como inverse bind GLB. Assim, igualdade numérica direta não é esperada; os grupos repetidos ainda pedem validação de deformação em animação.");
    report.AppendLine($"- Pesos GLB: até 4 influências por vértice. {meshesWithOverFourWeights} malhas fonte excedem esse limite; diferenças numéricas de peso: {weightMismatchCount} componentes; índices de joint remapeados diferentes: {jointMismatchCount}.");
    var sourceMatTracks = CountMaterialTracks(pack.AnimationPack);
    var exportedMatTracks = CountExportedMaterialTracks(glb.ArrayOrEmpty("animations"));
    var sourceNodeTracks = CountNodeTracks(pack.AnimationPack);
    var exportedNodeChannels = glb.ArrayOrEmpty("animations").EnumerateArray().Sum(a => a.TryGetProperty("channels", out var ch) ? ch.GetArrayLength() : 0);
    report.AppendLine($"- Tracks de nó no GMD pack: {sourceNodeTracks}, tracks de material {sourceMatTracks}; GLB: channels de nó {exportedNodeChannels}, tracks em extras.gfdMaterialTracks {exportedMatTracks}.");
    if (sourceAnimationsWithControllers != glb.ArrayOrEmpty("animations").GetArrayLength())
        report.AppendLine($"  Contagem de clips com controladores e GLB difere ({sourceAnimationsWithControllers} no GMD contra {glb.ArrayOrEmpty("animations").GetArrayLength()} no GLB); sem nomes de clip confiáveis no pack GMD, esta etapa não afirma uma correspondência individual.");
    else if (sourceAnimationsWithoutControllers > 0)
        report.AppendLine($"  As {sourceAnimationsWithoutControllers} entradas GMD sem controladores são placeholders vazios e não geram clips GLB.");
    var sourceUvAnimationMaterials = sourceMaterials.Count(m => m.Flags.HasFlag(MaterialFlags.HasUVAnimation));
    var exportedUvAnimationMaterials = sourceMaterials.Count(m => gltfMaterialsByName.TryGetValue(m.Name ?? "", out var gm) && gm.TryGetProperty("extras", out var ex) && ex.TryGetProperty("gfd", out var gfd) && gfd.TryGetProperty("hasUVAnimation", out var flag) && flag.ValueKind == JsonValueKind.True);
    report.AppendLine($"- Materiais com flag HasUVAnimation: GMD {sourceUvAnimationMaterials}, GLB extras.gfd {exportedUvAnimationMaterials}; tracks materiais enumerados no próprio GMD: {sourceMatTracks}, tracks no GLB: {exportedMatTracks}.");
    report.AppendLine("- Observação: esta contagem cobre apenas animações contidas no próprio GMD; clips vindos de GAP/GAPs ou de outros assets associados não podem ser pareados por este utilitário sem esses arquivos.");
    report.AppendLine();
}

static bool HasCoreTexture(JsonElement material, string key)
{
    if (key == "baseColorTexture")
        return material.TryGetProperty("pbrMetallicRoughness", out var pbr) && pbr.TryGetProperty(key, out var baseTexture) && baseTexture.ValueKind == JsonValueKind.Object;
    return material.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Object;
}

static string CompareColors(Material material, JsonElement extrasGfd, out int compared, out int mismatches)
{
    compared = 0; mismatches = 0;
    if (material.METAPHOR_UseMaterialParameterSet)
        return "cores em parameter set Metaphor (não serializado como LegacyParameters)";
    var parts = new List<string>();
    var fields = new[]
    {
        ("ambientColor", MaterialFlags.HasAmbientColor, (Vector4?)material.LegacyParameters?.AmbientColor),
        ("diffuseColor", MaterialFlags.HasDiffuseColor, (Vector4?)material.LegacyParameters?.DiffuseColor),
        ("emissiveColor", MaterialFlags.HasEmissiveColor, (Vector4?)material.LegacyParameters?.EmissiveColor),
        ("specularColor", MaterialFlags.HasSpecularColor, (Vector4?)material.LegacyParameters?.SpecularColor),
    };
    foreach (var (name, flag, value) in fields)
    {
        if (value == null) { parts.Add($"{ShortColorName(name)}=sem parâmetro fonte"); continue; }
        var rawKey = name.Replace("Color", "", StringComparison.Ordinal).ToLowerInvariant();
        compared += 4;
        var rawDiffs = CompareVector4(extrasGfd, "sourceColors", rawKey, value.Value);
        if (rawDiffs < 0)
        {
            mismatches += 4;
            parts.Add($"{ShortColorName(name)}=raw ausente");
        }
        else
        {
            mismatches += rawDiffs;
            parts.Add($"{ShortColorName(name)} raw={(rawDiffs == 0 ? "OK" : $"{rawDiffs} diferentes")}");
        }

        if (!material.Flags.HasFlag(flag)) { parts.Add($"{ShortColorName(name)} efetiva=sem flag"); continue; }
        compared += 4;
        var effectiveDiffs = CompareVector4(extrasGfd, null, name, value.Value);
        if (effectiveDiffs < 0)
        {
            mismatches += 4;
            parts.Add($"{ShortColorName(name)} efetiva=ausente");
        }
        else
        {
            mismatches += effectiveDiffs;
            parts.Add($"{ShortColorName(name)} efetiva={(effectiveDiffs == 0 ? "OK" : $"{effectiveDiffs} diferentes")}");
        }
    }
    return string.Join(", ", parts);
}

static int CompareVector4(JsonElement extrasGfd, string? parent, string key, Vector4 expected)
{
    if (extrasGfd.ValueKind != JsonValueKind.Object) return -1;
    var container = extrasGfd;
    if (parent != null && (!extrasGfd.TryGetProperty(parent, out container) || container.ValueKind != JsonValueKind.Object)) return -1;
    if (!container.TryGetProperty(key, out var values) || values.ValueKind != JsonValueKind.Array || values.GetArrayLength() != 4) return -1;
    var expectedValues = new[] { expected.X, expected.Y, expected.Z, expected.W };
    var diffs = 0;
    for (var component = 0; component < 4; component++)
        if (!values[component].TryGetSingle(out var actual) || Math.Abs(actual - expectedValues[component]) > 1e-6) diffs++;
    return diffs;
}

static string ShortColorName(string name) => name switch { "ambientColor" => "A", "diffuseColor" => "D", "emissiveColor" => "E", "specularColor" => "S", _ => name };

static string CompareMaterialConfig(Material material, JsonElement extrasGfd, out int compared, out int mismatches)
{
    compared = 0; mismatches = 0;
    var checks = new (string Key, string Expected, Func<JsonElement, bool> Match)[]
    {
        ("drawMethod", material.DrawMethod.ToString(), e => e.ValueKind == JsonValueKind.String && e.GetString() == material.DrawMethod.ToString()),
        ("alphaClip", material.AlphaClip.ToString(CultureInfo.InvariantCulture), e => e.TryGetInt32(out var n) && n == material.AlphaClip),
        ("alphaClipMode", material.AlphaClipMode.ToString(), e => e.ValueKind == JsonValueKind.String && e.GetString() == material.AlphaClipMode.ToString()),
        ("flags", material.Flags.ToString(), e => e.ValueKind == JsonValueKind.String && e.GetString() == material.Flags.ToString()),
        ("flags2Value", ((int)material.Flags2).ToString(CultureInfo.InvariantCulture), e => e.TryGetInt32(out var n) && n == (int)material.Flags2),
        ("texCoordFlags0", material.TexCoordFlags0.ToString(CultureInfo.InvariantCulture), e => e.TryGetUInt32(out var n) && n == material.TexCoordFlags0),
        ("texCoordFlags1", material.TexCoordFlags1.ToString(CultureInfo.InvariantCulture), e => e.TryGetUInt32(out var n) && n == material.TexCoordFlags1),
        ("highlightMapBlendMode", material.HighlightMapBlendMode.ToString(), e => e.ValueKind == JsonValueKind.String && e.GetString() == material.HighlightMapBlendMode.ToString()),
        ("hasUVAnimation", material.Flags.HasFlag(MaterialFlags.HasUVAnimation).ToString(), e => e.ValueKind is JsonValueKind.True or JsonValueKind.False && e.GetBoolean() == material.Flags.HasFlag(MaterialFlags.HasUVAnimation)),
        ("blendSourceColor", material.BlendSourceColor.ToString(CultureInfo.InvariantCulture), e => e.TryGetInt32(out var n) && n == material.BlendSourceColor),
        ("blendDestinationColor", material.BlendDestinationColor.ToString(CultureInfo.InvariantCulture), e => e.TryGetInt32(out var n) && n == material.BlendDestinationColor),
        ("sourceAlpha", material.SourceAlpha.ToString(CultureInfo.InvariantCulture), e => e.TryGetInt32(out var n) && n == material.SourceAlpha),
        ("destinationAlpha", material.DestinationAlpha.ToString(CultureInfo.InvariantCulture), e => e.TryGetInt32(out var n) && n == material.DestinationAlpha),
        ("disableBackfaceCulling", material.DisableBackfaceCulling.ToString(CultureInfo.InvariantCulture), e => e.TryGetInt32(out var n) && n == material.DisableBackfaceCulling),
        ("reflectivity", (material.LegacyParameters?.Reflectivity ?? 0).ToString("R", CultureInfo.InvariantCulture), e => e.TryGetSingle(out var n) && Math.Abs(n - (material.LegacyParameters?.Reflectivity ?? 0)) <= 1e-6),
        ("diffusivity", (material.LegacyParameters?.Diffusivity ?? 0).ToString("R", CultureInfo.InvariantCulture), e => e.TryGetSingle(out var n) && Math.Abs(n - (material.LegacyParameters?.Diffusivity ?? 0)) <= 1e-6),
    };
    var statuses = new List<string>();
    foreach (var (key, expected, matches) in checks)
    {
        compared++;
        if (extrasGfd.ValueKind == JsonValueKind.Object && extrasGfd.TryGetProperty(key, out var actual) && matches(actual)) statuses.Add($"{key}=OK");
        else { statuses.Add($"{key}=perdido/diferente (GMD {expected})"); mismatches++; }
    }
    var matched = compared - mismatches;
    return $"{matched}/{compared} OK" + (mismatches > 0 ? " [" + string.Join(", ", statuses.Where(s => !s.EndsWith("=OK", StringComparison.Ordinal))) + "]" : "");
}

static (int Maps, int MinDiffs, int MagDiffs, int UDiffs, int VDiffs, int RawDiffs, List<string> Samples) CompareTextureSamplers(
    IEnumerable<Material> sourceMaterials, IReadOnlyDictionary<string, JsonElement> gltfMaterialsByName, GlbDocument glb)
{
    var mapCount = 0; var minDiffs = 0; var magDiffs = 0; var uDiffs = 0; var vDiffs = 0; var rawDiffs = 0;
    var samples = new List<string>();
    var gltfTextures = glb.ArrayOrEmpty("textures").EnumerateArray().ToList();
    var gltfSamplers = glb.ArrayOrEmpty("samplers").EnumerateArray().ToList();
    foreach (var material in sourceMaterials)
    {
        if (!gltfMaterialsByName.TryGetValue(material.Name ?? "", out var gltfMaterial) ||
            !gltfMaterial.TryGetProperty("extras", out var extras) || !extras.TryGetProperty("gfd", out var gfd) ||
            !gfd.TryGetProperty("maps", out var maps)) continue;
        foreach (var map in GetMaps(material))
        {
            if (!maps.TryGetProperty(map.Key, out var mapJson) || !mapJson.TryGetProperty("texture", out var textureIndexJson) || !textureIndexJson.TryGetInt32(out var textureIndex) || textureIndex < 0 || textureIndex >= gltfTextures.Count)
                continue;
            var gltfTexture = gltfTextures[textureIndex];
            var samplerIndex = gltfTexture.TryGetProperty("sampler", out var samplerJson) ? samplerJson.GetInt32() : -1;
            var sampler = samplerIndex >= 0 && samplerIndex < gltfSamplers.Count ? gltfSamplers[samplerIndex] : default;
            var actualMin = sampler.ValueKind == JsonValueKind.Object && sampler.TryGetProperty("minFilter", out var minJson) ? minJson.GetInt32() : 9987;
            var actualMag = sampler.ValueKind == JsonValueKind.Object && sampler.TryGetProperty("magFilter", out var magJson) ? magJson.GetInt32() : 9729;
            var actualU = sampler.ValueKind == JsonValueKind.Object && sampler.TryGetProperty("wrapS", out var uJson) ? uJson.GetInt32() : 10497;
            var actualV = sampler.ValueKind == JsonValueKind.Object && sampler.TryGetProperty("wrapT", out var vJson) ? vJson.GetInt32() : 10497;
            var sourceMap = FindMap(material, map.Key)!;
            var rawMismatch = !RawMapSettingMatches(mapJson, "minificationFilterValue", (byte)sourceMap.MinificationFilter)
                || !RawMapSettingMatches(mapJson, "magnificationFilterValue", (byte)sourceMap.MagnificationFilter)
                || !RawMapSettingMatches(mapJson, "wrapModeUValue", (byte)sourceMap.WrapModeU)
                || !RawMapSettingMatches(mapJson, "wrapModeVValue", (byte)sourceMap.WrapModeV);
            var minDiff = GltfMinFilter(sourceMap.MinificationFilter) != actualMin;
            var magDiff = GltfMagFilter(sourceMap.MagnificationFilter) != actualMag;
            var uDiff = GltfWrap(sourceMap.WrapModeU) != actualU;
            var vDiff = GltfWrap(sourceMap.WrapModeV) != actualV;
            mapCount++;
            if (minDiff) minDiffs++;
            if (magDiff) magDiffs++;
            if (uDiff) uDiffs++;
            if (vDiff) vDiffs++;
            if (rawMismatch) rawDiffs++;
            if ((minDiff || magDiff || uDiff || vDiff || rawMismatch) && samples.Count < 10)
                samples.Add($"`{Escape(material.Name)}.{map.Key}` GMD {sourceMap.MinificationFilter}/{sourceMap.MagnificationFilter}, {sourceMap.WrapModeU}/{sourceMap.WrapModeV}; GLB min={actualMin}, mag={actualMag}, wrap={actualU}/{actualV}; raw extras {(rawMismatch ? "ausente/diferente" : "OK")}");
        }
    }
    return (mapCount, minDiffs, magDiffs, uDiffs, vDiffs, rawDiffs, samples);
}

static bool RawMapSettingMatches(JsonElement mapJson, string key, byte expected) =>
    mapJson.TryGetProperty(key, out var value) && value.TryGetInt32(out var actual) && actual == expected;

static int? GltfMinFilter(TextureFilteringMethod filter) => filter switch
{
    TextureFilteringMethod.Nearest => 9728,
    TextureFilteringMethod.Linear => 9729,
    TextureFilteringMethod.Nearest_Nearest => 9984,
    TextureFilteringMethod.Linear_Nearest => 9985,
    TextureFilteringMethod.Nearest_Linear => 9986,
    TextureFilteringMethod.Linear_Linear => 9987,
    TextureFilteringMethod.ConvolutionMin => 9987,
    TextureFilteringMethod.ConvolutionMag => 9987,
    _ => null,
};

static int? GltfMagFilter(TextureFilteringMethod filter) => filter switch
{
    TextureFilteringMethod.Nearest => 9728,
    TextureFilteringMethod.Linear => 9729,
    TextureFilteringMethod.Nearest_Nearest => 9728,
    TextureFilteringMethod.Linear_Nearest => 9728,
    TextureFilteringMethod.Nearest_Linear => 9729,
    TextureFilteringMethod.Linear_Linear => 9729,
    _ => null,
};

static int? GltfWrap(TextureWrapMethod wrap) => wrap switch
{
    TextureWrapMethod.Repeat => 10497,
    TextureWrapMethod.Mirror => 33648,
    TextureWrapMethod.Clamp or TextureWrapMethod.Border => 33071,
    _ => null,
};

static List<KeyValuePair<string, string>> GetMaps(Material material)
{
    var result = new List<KeyValuePair<string, string>>();
    Add("diffuse", material.DiffuseMap); Add("normal", material.NormalMap); Add("specular", material.SpecularMap);
    Add("reflection", material.ReflectionMap); Add("highlight", material.HighlightMap); Add("glow", material.GlowMap);
    Add("night", material.NightMap); Add("detail", material.DetailMap); Add("shadow", material.ShadowMap); Add("map10", material.TextureMap10);
    return result;
    void Add(string key, TextureMap? map) { if (map != null && !string.IsNullOrEmpty(map.Name)) result.Add(new(key, map.Name)); }
}

static TextureMap? FindMap(Material material, string key) => key switch
{
    "diffuse" => material.DiffuseMap, "normal" => material.NormalMap, "specular" => material.SpecularMap,
    "reflection" => material.ReflectionMap, "highlight" => material.HighlightMap, "glow" => material.GlowMap,
    "night" => material.NightMap, "detail" => material.DetailMap, "shadow" => material.ShadowMap, "map10" => material.TextureMap10,
    _ => null
};

static int CountMaterialTracks(AnimationPack? pack) => pack?.Animations?.SelectMany(a => a.Controllers ?? new())
    .Where(c => c.TargetKind == TargetKind.Material).Sum(c => c.Layers?.Count(l => l.Keys?.Count > 0) ?? 0) ?? 0;
static int CountNodeTracks(AnimationPack? pack) => pack?.Animations?.SelectMany(a => a.Controllers ?? new())
    .Where(c => c.TargetKind == TargetKind.Node).Sum(c => c.Layers?.Count(l => l.Keys?.Count > 0) ?? 0) ?? 0;
static int CountExportedMaterialTracks(JsonElement animations) => animations.EnumerateArray().Sum(a =>
    a.TryGetProperty("extras", out var ex) && ex.TryGetProperty("gfdMaterialTracks", out var tracks) ? tracks.GetArrayLength() : 0);

static bool MatrixNearlyEqual(Matrix4x4 a, Matrix4x4 b)
{
    var left = MatrixValues(a); var right = MatrixValues(b);
    return left.Zip(right).All(pair => Math.Abs(pair.First - pair.Second) <= 1e-5f);
}

static bool MatrixMatchesAccessor(Matrix4x4 matrix, GlbDocument glb, int accessorIndex, int row)
{
    var expected = MatrixValues(matrix);
    for (var component = 0; component < expected.Length; component++)
        if (Math.Abs(glb.AccessorValue(accessorIndex, row, component) - expected[component]) > 1e-5) return false;
    return true;
}

static float[] MatrixValues(Matrix4x4 m) => new[]
{
    m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24,
    m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44,
};

static string CompareVertexChannels(Color[][] sourceChannels, GlbDocument glb, JsonElement attrs, out int mismatches)
{
    mismatches = 0;
    var result = new List<string>();
    for (var channel = 0; channel < sourceChannels.Length; channel++)
    {
        var source = sourceChannels[channel];
        if (source == null || source.Length == 0) continue;
        if (attrs.ValueKind != JsonValueKind.Object || !attrs.TryGetProperty($"COLOR_{channel}", out var attribute))
        {
            result.Add($"{channel}=ausente"); mismatches += source.Length * 4; continue;
        }
        var accessorIndex = attribute.GetInt32(); var accessor = glb.Accessor(accessorIndex);
        if (accessor.Count != source.Length) { result.Add($"{channel}=contagem {source.Length}/{accessor.Count}"); mismatches++; continue; }
        var different = 0;
        for (var vertex = 0; vertex < source.Length; vertex++)
        {
            var values = new[] { source[vertex].R, source[vertex].G, source[vertex].B, source[vertex].A };
            for (var component = 0; component < Math.Min(4, accessor.Components); component++)
                if (Math.Abs(glb.AccessorValue(accessorIndex, vertex, component) - values[component] / 255.0) > 1.0 / 255.0) different++;
            if (accessor.Components < 4 && source[vertex].A != 255) different++;
        }
        mismatches += different;
        result.Add($"{channel}={(different == 0 ? "OK" : $"{different} diferentes")}");
    }
    return result.Count == 0 ? "—" : string.Join(", ", result);
}

static string CompareUvChannels(Vector2[][] sourceChannels, GlbDocument glb, JsonElement attrs, out int mismatches)
{
    mismatches = 0;
    var result = new List<string>();
    for (var channel = 0; channel < sourceChannels.Length; channel++)
    {
        var source = sourceChannels[channel];
        if (source == null || source.Length == 0) continue;
        if (attrs.ValueKind != JsonValueKind.Object || !attrs.TryGetProperty($"TEXCOORD_{channel}", out var attribute))
        {
            result.Add($"{channel}=ausente"); mismatches += source.Length * 2; continue;
        }
        var accessorIndex = attribute.GetInt32(); var accessor = glb.Accessor(accessorIndex);
        if (accessor.Count != source.Length) { result.Add($"{channel}=contagem {source.Length}/{accessor.Count}"); mismatches++; continue; }
        var different = 0;
        for (var vertex = 0; vertex < source.Length; vertex++)
        {
            if (Math.Abs(glb.AccessorValue(accessorIndex, vertex, 0) - source[vertex].X) > 1e-6) different++;
            if (Math.Abs(glb.AccessorValue(accessorIndex, vertex, 1) - source[vertex].Y) > 1e-6) different++;
        }
        mismatches += different;
        result.Add($"{channel}={(different == 0 ? "OK" : $"{different} diferentes")}");
    }
    return result.Count == 0 ? "—" : string.Join(", ", result);
}

static string SetText(IEnumerable<int> values) => values.Any() ? string.Join(",", values) : "—";
static string MissingText(IEnumerable<int> missing) { var list = missing.ToList(); return list.Count == 0 ? "" : $" (faltam {string.Join(",", list)})"; }
static string Escape(string? s) => (s ?? "").Replace("|", "\\|").Replace("`", "\\`");
static int AccessorCount(GlbDocument doc, JsonElement attrs, string name) => attrs.ValueKind == JsonValueKind.Object && attrs.TryGetProperty(name, out var acc) ? doc.Accessor(acc.GetInt32()).Count : 0;
static int IndexCount(GlbDocument doc, JsonElement primitive) => primitive.TryGetProperty("indices", out var idx) ? doc.Accessor(idx.GetInt32()).Count / 3 : 0;

sealed record SourceMesh(Node Node, Mesh Mesh, int Ordinal);

sealed class GlbDocument : IDisposable
{
    private readonly FileStream _stream;
    private readonly JsonDocument _json;
    private readonly byte[] _bin;
    private readonly JsonElement _root;
    private GlbDocument(string path)
    {
        _stream = File.OpenRead(path);
        using var br = new BinaryReader(_stream, Encoding.UTF8, leaveOpen: true);
        if (br.ReadUInt32() != 0x46546C67) throw new InvalidDataException("Invalid GLB magic.");
        var version = br.ReadUInt32();
        if (version != 2) throw new InvalidDataException($"Unsupported GLB version {version}.");
        var totalLength = br.ReadUInt32();
        if (totalLength > _stream.Length) throw new InvalidDataException("GLB length exceeds file size.");
        byte[]? jsonBytes = null;
        byte[] bin = Array.Empty<byte>();
        while (_stream.Position + 8 <= totalLength)
        {
            var length = br.ReadUInt32(); var type = br.ReadUInt32();
            if (length > totalLength - _stream.Position) throw new InvalidDataException("GLB chunk exceeds file bounds.");
            var data = br.ReadBytes((int)length);
            if (type == 0x4E4F534A) jsonBytes ??= data;
            else if (type == 0x004E4942) bin = data;
        }
        _json = JsonDocument.Parse(jsonBytes ?? throw new InvalidDataException("GLB has no JSON chunk."));
        _root = _json.RootElement;
        _bin = bin;
    }
    public static GlbDocument Open(string path) => new(path);
    public JsonElement GetArray(string key) => _root.GetProperty(key);
    public JsonElement ArrayOrEmpty(string key) => _root.TryGetProperty(key, out var e) ? e : EmptyArray;
    private static readonly JsonDocument EmptyArrayDocument = JsonDocument.Parse("[]");
    private static JsonElement EmptyArray => EmptyArrayDocument.RootElement;
    public AccessorInfo Accessor(int index)
    {
        var accessors = GetArray("accessors"); var accessor = accessors[index];
        var views = GetArray("bufferViews"); var view = views[accessor.GetProperty("bufferView").GetInt32()];
        var component = accessor.GetProperty("componentType").GetInt32();
        var count = accessor.GetProperty("count").GetInt32();
        var components = accessor.GetProperty("type").GetString() switch { "SCALAR" => 1, "VEC2" => 2, "VEC3" => 3, "VEC4" => 4, "MAT2" => 4, "MAT3" => 9, "MAT4" => 16, _ => 1 };
        var bytesPerComponent = component switch { 5120 or 5121 => 1, 5122 or 5123 => 2, 5125 or 5126 => 4, _ => throw new InvalidDataException($"Unknown accessor componentType {component}.") };
        var stride = view.TryGetProperty("byteStride", out var s) ? s.GetInt32() : components * bytesPerComponent;
        var viewOffset = view.TryGetProperty("byteOffset", out var vo) ? vo.GetInt32() : 0;
        var accessorOffset = accessor.TryGetProperty("byteOffset", out var ao) ? ao.GetInt32() : 0;
        var offset = viewOffset + accessorOffset;
        return new AccessorInfo(count, components, component, stride, offset, accessor.TryGetProperty("normalized", out var n) && n.GetBoolean());
    }
    public int ReadInt(int byteOffset, int componentType) => componentType switch
    {
        5121 => _bin[byteOffset], 5123 => BitConverter.ToUInt16(_bin, byteOffset), 5125 => checked((int)BitConverter.ToUInt32(_bin, byteOffset)),
        5120 => unchecked((sbyte)_bin[byteOffset]), 5122 => BitConverter.ToInt16(_bin, byteOffset), _ => checked((int)BitConverter.ToSingle(_bin, byteOffset))
    };
    public float ReadFloat(int byteOffset, int componentType, bool normalized)
    {
        if (componentType == 5126) return BitConverter.ToSingle(_bin, byteOffset);
        if (!normalized) return ReadInt(byteOffset, componentType);
        return componentType switch
        {
            5120 => Math.Max((sbyte)_bin[byteOffset] / 127f, -1f), 5121 => _bin[byteOffset] / 255f,
            5122 => Math.Max(BitConverter.ToInt16(_bin, byteOffset) / 32767f, -1f), 5123 => BitConverter.ToUInt16(_bin, byteOffset) / 65535f,
            5125 => BitConverter.ToUInt32(_bin, byteOffset) / 4294967295f, _ => ReadInt(byteOffset, componentType)
        };
    }
    public IEnumerable<int> AccessorValues(int index)
    {
        var accessor = Accessor(index);
        var size = accessor.ComponentType switch { 5120 or 5121 => 1, 5122 or 5123 => 2, _ => 4 };
        for (var row = 0; row < accessor.Count; row++)
            for (var col = 0; col < accessor.Components; col++)
                yield return ReadInt(accessor.Offset + row * accessor.Stride + col * size, accessor.ComponentType);
    }
    public double AccessorValue(int index, int row, int col)
    {
        var accessor = Accessor(index);
        var size = accessor.ComponentType switch { 5120 or 5121 => 1, 5122 or 5123 => 2, _ => 4 };
        return ReadFloat(accessor.Offset + row * accessor.Stride + col * size, accessor.ComponentType, accessor.Normalized);
    }
    public void Dispose() { _json.Dispose(); _stream.Dispose(); }
}

readonly record struct AccessorInfo(int Count, int Components, int ComponentType, int Stride, int Offset, bool Normalized);
