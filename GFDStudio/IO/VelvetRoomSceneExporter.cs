using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using GFDLibrary.Animations;
using GFDLibrary.Conversion;
using GFDLibrary.Materials;
using GFDLibrary;

namespace GFDStudio.IO
{
    public sealed class VelvetRoomSceneSource
    {
        public string Name { get; set; }
        public ModelPack ModelPack { get; set; }
        public System.Numerics.Vector3 Position { get; set; }
        public System.Numerics.Vector3 RotationDegrees { get; set; }
        public System.Numerics.Vector3 Scale { get; set; } = System.Numerics.Vector3.One;
        public bool Visible { get; set; } = true;
        public string AnimationName { get; set; }
        public bool AnimationLoop { get; set; } = true;
        public float AnimationSpeed { get; set; } = 1f;
        public List<GlbAnimationSource> Animations { get; } = new List<GlbAnimationSource>();
    }

    public static class VelvetRoomSceneExporter
    {
        public static string Export(string sceneName, IEnumerable<VelvetRoomSceneSource> sourceItems, string outputDirectory,
                                    GFDStudio.GUI.Controls.SceneLightingSettings lighting,
                                    float cameraFov, System.Numerics.Vector3 cameraPosition, System.Numerics.Vector3 cameraTarget,
                                    int viewportWidth = 0, int viewportHeight = 0)
        {
            var items = sourceItems?.Where(x => x?.ModelPack?.Model != null).ToList() ?? new List<VelvetRoomSceneSource>();
            if (items.Count == 0) throw new InvalidOperationException("Adicione pelo menos um modelo à cena.");

            Directory.CreateDirectory(outputDirectory);
            var assetsDirectory = Path.Combine(outputDirectory, "assets");
            Directory.CreateDirectory(assetsDirectory);
            var assets = new List<object>();
            var objects = new List<object>();
            var assetDiagnostics = new List<object>();
            var sceneAmbient = lighting?.AmbientColor ?? new System.Numerics.Vector3(0.86f, 0.90f, 1f);

            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                string assetId = $"asset-{i + 1:000}";
                string objectId = $"object-{i + 1:000}";
                string glbName = assetId + ".glb";
                string glbPath = Path.Combine(assetsDirectory, glbName);
                string nativeName = assetId + ".GMD";
                string nativePath = Path.Combine(assetsDirectory, nativeName);
                GlbExporter.Export(item.ModelPack, item.Animations, glbPath, new GlbExportOptions
                {
                    // The Velvet Room export is also the app's source of truth: preserve
                    // full texture resolution and encode losslessly instead of resizing/JPEG.
                    MaxTextureSize = 0,
                    KeepAlpha = true,
                    IncludeBlendAnimations = true,
                    WriteJsModule = false,
                    KeepGlb = true
                });
                string glbSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(glbPath)));

                var sourceMaterials = item.ModelPack.Materials == null
                    ? new List<Material>()
                    : item.ModelPack.Materials.Values.ToList();
                var materialDiagnostics = sourceMaterials
                    .Select((material, materialIndex) =>
                    {
                        var legacy = material.LegacyParameters;
                        return (object)new
                        {
                            index = materialIndex,
                            name = material.Name,
                            drawMethod = material.DrawMethod.ToString(),
                            flags = material.Flags.ToString(),
                            flags2 = material.Flags2.ToString(),
                            flags2Value = (int)material.Flags2,
                            alphaClip = (int)material.AlphaClip,
                            alphaClipMode = material.AlphaClipMode.ToString(),
                            ambient = legacy == null ? null : new[] { legacy.AmbientColor.X, legacy.AmbientColor.Y, legacy.AmbientColor.Z, legacy.AmbientColor.W },
                            diffuse = legacy == null ? null : new[] { legacy.DiffuseColor.X, legacy.DiffuseColor.Y, legacy.DiffuseColor.Z, legacy.DiffuseColor.W },
                            emissive = legacy == null ? null : new[] { legacy.EmissiveColor.X, legacy.EmissiveColor.Y, legacy.EmissiveColor.Z, legacy.EmissiveColor.W },
                            specular = legacy == null ? null : new[] { legacy.SpecularColor.X, legacy.SpecularColor.Y, legacy.SpecularColor.Z, legacy.SpecularColor.W },
                            maps = new
                            {
                                diffuse = material.DiffuseMap?.Name,
                                normal = material.NormalMap?.Name,
                                specular = material.SpecularMap?.Name,
                                reflection = material.ReflectionMap?.Name,
                                highlight = material.HighlightMap?.Name,
                                glow = material.GlowMap?.Name,
                                night = material.NightMap?.Name,
                                detail = material.DetailMap?.Name,
                                shadow = material.ShadowMap?.Name
                            }
                        };
                    }).ToArray();
                assetDiagnostics.Add(new
                {
                    id = assetId,
                    source = item.Name,
                    sha256 = glbSha256,
                    meshCount = item.ModelPack.Model.Nodes.Sum(node => node.Meshes?.Count() ?? 0),
                    materialCount = materialDiagnostics.Length,
                    materials = materialDiagnostics
                });

                var nativePack = new ModelPack(item.ModelPack.Version)
                {
                    Model = item.ModelPack.Model,
                    Materials = item.ModelPack.Materials,
                    Textures = item.ModelPack.Textures,
                    AnimationPack = new AnimationPack(item.ModelPack.Version)
                    {
                        Animations = item.Animations.Select(x => x.Animation).ToList(),
                        BlendAnimations = new List<Animation>()
                    },
                    ChunkType000100F8 = item.ModelPack.ChunkType000100F8,
                    ChunkType000100F9 = item.ModelPack.ChunkType000100F9
                };
                nativePack.Save(nativePath);

                assets.Add(new
                {
                    id = assetId,
                    uri = "assets/" + glbName.Replace('\\', '/'),
                    nativeUri = "assets/" + nativeName,
                    sha256 = glbSha256
                });
                var rotation = item.RotationDegrees * (MathF.PI / 180f);
                objects.Add(new
                {
                    id = objectId,
                    name = string.IsNullOrWhiteSpace(item.Name) ? objectId : item.Name,
                    asset = assetId,
                    position = new[] { item.Position.X, item.Position.Y, item.Position.Z },
                    rotation = new[] { rotation.X, rotation.Y, rotation.Z },
                    scale = new[] { item.Scale.X, item.Scale.Y, item.Scale.Z },
                    visible = item.Visible,
                    animation = string.IsNullOrWhiteSpace(item.AnimationName) ? null : new { clip = item.AnimationName, loop = item.AnimationLoop, speed = item.AnimationSpeed }
                });
            }

            var document = new
            {
                format = "gfd-velvet-scene",
                version = 2,
                name = string.IsNullOrWhiteSpace(sceneName) ? "Velvet Room" : sceneName,
                units = "gfd",
                assets,
                objects,
                camera = new
                {
                    type = "perspective",
                    position = new[] { cameraPosition.X, cameraPosition.Y, cameraPosition.Z },
                    target = new[] { cameraTarget.X, cameraTarget.Y, cameraTarget.Z },
                    fov = cameraFov,
                    near = 0.1f,
                    far = 100000f,
                    aspect = viewportWidth > 0 && viewportHeight > 0 ? viewportWidth / ( float )viewportHeight : 1f,
                    viewport = new { width = viewportWidth, height = viewportHeight }
                },
                lights = new object[] { new { id = "ambient", type = "ambient", color = ToHex(sceneAmbient), colorLinear = new[] { sceneAmbient.X, sceneAmbient.Y, sceneAmbient.Z }, intensity = lighting?.AmbientIntensity ?? 0.8f } }
                    .Concat((lighting?.Lights ?? new List<GFDStudio.GUI.Controls.SceneLightSettings>()).Select((light, index) => (object)new
                    {
                        id = "light-" + (index + 1).ToString("000"), name = light.Name, type = light.Type,
                        enabled = light.Enabled, color = ToHex(light.Color), colorLinear = new[] { light.Color.X, light.Color.Y, light.Color.Z }, intensity = light.Intensity,
                        position = new[] { light.Position.X, light.Position.Y, light.Position.Z },
                        target = new[] { light.Target.X, light.Target.Y, light.Target.Z },
                        range = light.Range, decay = light.Decay, spotAngle = light.SpotAngle, penumbra = light.Penumbra,
                        dynamic = light.Dynamic, pulseSpeed = light.PulseSpeed, pulseAmount = light.PulseAmount
                    })).ToArray(),
                environment = lighting?.EnvironmentSource == null ? null : new
                {
                    source = lighting.EnvironmentSource,
                    hasCharacterLighting = lighting.EnvironmentHasCharacterLighting,
                    characterAmbient = new[] { lighting.EnvironmentCharacterAmbient.X, lighting.EnvironmentCharacterAmbient.Y, lighting.EnvironmentCharacterAmbient.Z },
                    characterDiffuse = new[] { lighting.EnvironmentCharacterDiffuse.X, lighting.EnvironmentCharacterDiffuse.Y, lighting.EnvironmentCharacterDiffuse.Z },
                    characterLightDirection = new[] { lighting.EnvironmentCharacterLightDirection.X, lighting.EnvironmentCharacterLightDirection.Y, lighting.EnvironmentCharacterLightDirection.Z },
                    fogEnabled = lighting.EnvironmentFogEnabled,
                    ambientFogEnabled = lighting.EnvironmentAmbientFogEnabled,
                    fogStart = lighting.EnvironmentFogStart,
                    fogEnd = lighting.EnvironmentFogEnd,
                    fogColor = new[] { lighting.EnvironmentFogColor.X, lighting.EnvironmentFogColor.Y, lighting.EnvironmentFogColor.Z, lighting.EnvironmentFogColor.W },
                    fogOpacity = lighting.EnvironmentFogOpacity,
                    fogStrength = lighting.EnvironmentFogStrength,
                    floorFogEnabled = lighting.EnvironmentFloorFogEnabled,
                    floorFogStart = lighting.EnvironmentFloorFogStart,
                    floorFogEnd = lighting.EnvironmentFloorFogEnd,
                    floorFogColor = new[] { lighting.EnvironmentFloorFogColor.X, lighting.EnvironmentFloorFogColor.Y, lighting.EnvironmentFloorFogColor.Z, lighting.EnvironmentFloorFogColor.W },
                    floorFogStrength = lighting.EnvironmentFloorFogStrength,
                    customCornerFogEnabled = lighting.CustomCornerFogEnabled,
                    customCornerFogCenter = new[] { lighting.CustomCornerFogCenter.X, lighting.CustomCornerFogCenter.Y, lighting.CustomCornerFogCenter.Z },
                    customCornerFogRadius = lighting.CustomCornerFogRadius,
                    customCornerFogSpread = lighting.CustomCornerFogSpread,
                    customCornerFogHeight = lighting.CustomCornerFogHeight,
                    customCornerFogDensity = lighting.CustomCornerFogDensity,
                    customCornerFogColor = new[] { lighting.CustomCornerFogColor.X, lighting.CustomCornerFogColor.Y, lighting.CustomCornerFogColor.Z, lighting.CustomCornerFogColor.W },
                    customCornerFogVolume = lighting.CustomCornerFogVolume,
                    customCornerFogMotionEnabled = lighting.CustomCornerFogMotionEnabled,
                    customCornerFogMotionSpeed = lighting.CustomCornerFogMotionSpeed,
                    applyEnvironmentClearColor = lighting.ApplyEnvironmentClearColor,
                    bloomEnabled = lighting.EnvironmentBloomEnabled,
                    bloomAmount = lighting.EnvironmentBloomAmount,
                    colorCorrection = new[] { lighting.EnvironmentColorCorrection.X, lighting.EnvironmentColorCorrection.Y, lighting.EnvironmentColorCorrection.Z },
                    clearColor = new[] { lighting.EnvironmentClearColor.X, lighting.EnvironmentClearColor.Y, lighting.EnvironmentClearColor.Z, lighting.EnvironmentClearColor.W }
                },
                background = "#101020"
            };

            // The Navigator consumes a JS scene module and base64 asset modules directly.
            // Keep the GLB/GMD sidecars for round-tripping in GFD Studio, while the JS
            // bundle lets the app load the scene without a JSON-to-JS conversion step.
            var jsDirectory = Path.Combine(outputDirectory, "velvet");
            Directory.CreateDirectory(jsDirectory);
            string sceneJson = JsonSerializer.Serialize(document);
            sceneJson = sceneJson.Replace("\"uri\":\"assets/", "\"uri\":\"../assets/", StringComparison.Ordinal);
            sceneJson = sceneJson.Replace("\"nativeUri\":\"assets/", "\"nativeUri\":\"../assets/", StringComparison.Ordinal);
            string scenePath = Path.Combine(jsDirectory, "scene.js");
            File.WriteAllText(scenePath, "window.VELVET_SCENE=" + sceneJson + ";window.VELVET_DATA={};");
            for (int i = 0; i < items.Count; i++)
            {
                string assetId = $"asset-{i + 1:000}";
                string glbPath = Path.Combine(assetsDirectory, assetId + ".glb");
                string encoded = Convert.ToBase64String(File.ReadAllBytes(glbPath));
                File.WriteAllText(Path.Combine(jsDirectory, assetId + ".js"),
                    $"VELVET_DATA[\"{assetId}\"]=\"{encoded}\";");
            }

            string diagnosticsPath = Path.Combine(jsDirectory, "render_diagnostics.json");
            var renderDiagnostics = new
            {
                format = "gfd-velvet-render-diagnostics",
                version = 1,
                scene = string.IsNullOrWhiteSpace(sceneName) ? "Velvet Room" : sceneName,
                renderer = new { name = "GFD Studio OpenGL", viewport = new { width = viewportWidth, height = viewportHeight } },
                camera = document.camera,
                lights = document.lights,
                environment = document.environment,
                objects = document.objects,
                assets = assetDiagnostics
            };
            File.WriteAllText(diagnosticsPath, JsonSerializer.Serialize(renderDiagnostics, new JsonSerializerOptions { WriteIndented = true }));
            AppDiagnostics.Write("VELVET EXPORT", $"Render comparison report written to '{diagnosticsPath}'.");
            return scenePath;
        }

        private static string ToHex(System.Numerics.Vector3 color)
        {
            int r = (int)(Math.Clamp(color.X, 0, 1) * 255f), g = (int)(Math.Clamp(color.Y, 0, 1) * 255f), b = (int)(Math.Clamp(color.Z, 0, 1) * 255f);
            return $"#{r:X2}{g:X2}{b:X2}";
        }
    }
}
