using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using GFDLibrary.Animations;
using GFDLibrary.Conversion;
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
                                    float cameraFov, System.Numerics.Vector3 cameraPosition, System.Numerics.Vector3 cameraTarget)
        {
            var items = sourceItems?.Where(x => x?.ModelPack?.Model != null).ToList() ?? new List<VelvetRoomSceneSource>();
            if (items.Count == 0) throw new InvalidOperationException("Adicione pelo menos um modelo à cena.");

            Directory.CreateDirectory(outputDirectory);
            var assetsDirectory = Path.Combine(outputDirectory, "assets");
            Directory.CreateDirectory(assetsDirectory);
            var assets = new List<object>();
            var objects = new List<object>();

            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                string assetId = $"asset-{i + 1:000}";
                string objectId = $"object-{i + 1:000}";
                string glbName = assetId + ".glb";
                string glbPath = Path.Combine(assetsDirectory, glbName);
                GlbExporter.Export(item.ModelPack, item.Animations, glbPath, new GlbExportOptions
                {
                    MaxTextureSize = 2048,
                    IncludeBlendAnimations = true,
                    WriteJsModule = false,
                    KeepGlb = true
                });

                assets.Add(new { id = assetId, uri = "assets/" + glbName.Replace('\\', '/') });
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
                version = 1,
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
                    far = 100000f
                },
                lights = new object[] { new { id = "ambient", type = "ambient", color = ToHex(lighting?.AmbientColor ?? new System.Numerics.Vector3(0.86f, 0.90f, 1f)), intensity = lighting?.AmbientIntensity ?? 0.8f } }
                    .Concat((lighting?.Lights ?? new List<GFDStudio.GUI.Controls.SceneLightSettings>()).Select((light, index) => (object)new
                    {
                        id = "light-" + (index + 1).ToString("000"), name = light.Name, type = light.Type,
                        enabled = light.Enabled, color = ToHex(light.Color), intensity = light.Intensity,
                        position = new[] { light.Position.X, light.Position.Y, light.Position.Z },
                        target = new[] { light.Target.X, light.Target.Y, light.Target.Z },
                        range = light.Range, decay = light.Decay, spotAngle = light.SpotAngle, penumbra = light.Penumbra,
                        dynamic = light.Dynamic, pulseSpeed = light.PulseSpeed, pulseAmount = light.PulseAmount
                    })).ToArray(),
                background = "#101020"
            };

            string scenePath = Path.Combine(outputDirectory, "scene.json");
            File.WriteAllText(scenePath, JsonSerializer.Serialize(document, new JsonSerializerOptions { WriteIndented = true }));
            return scenePath;
        }

        private static string ToHex(System.Numerics.Vector3 color)
        {
            int r = (int)(Math.Clamp(color.X, 0, 1) * 255f), g = (int)(Math.Clamp(color.Y, 0, 1) * 255f), b = (int)(Math.Clamp(color.Z, 0, 1) * 255f);
            return $"#{r:X2}{g:X2}{b:X2}";
        }
    }
}
