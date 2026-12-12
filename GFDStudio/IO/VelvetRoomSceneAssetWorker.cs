using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using GFDLibrary.Animations;

namespace GFDStudio.IO
{
    /// <summary>Imports one GLB in a short-lived process so native Assimp failures cannot close the editor.</summary>
    internal static class VelvetRoomSceneAssetWorker
    {
        private sealed class AnimationNameMap
        {
            public string[] Names { get; set; } = Array.Empty<string>();
        }

        [DllImport("kernel32.dll")]
        private static extern uint SetErrorMode(uint mode);

        public static int Run(string modelPath, string outputModelPath, string animationMapPath)
        {
            // Suppress Windows crash dialogs in this helper process. Its parent records the exit code.
            try { SetErrorMode(0x0001 | 0x0002); } catch { }
            AppDiagnostics.SetStage($"Isolated scene importer started for '{modelPath}'");
            try
            {
                var imported = ModelConverterUtility.ConvertAssimpModelForScene(modelPath);
                var pack = imported.ModelPack;
                if (pack?.Model == null) throw new InvalidDataException("Assimp conversion did not produce a model.");

                AppDiagnostics.SetStage($"Converting animation clips for '{modelPath}' in isolated process");
                var animations = GFDLibrary.Conversion.AssimpNet.AssimpNetAnimationConverter.ConvertAllFromAssimpScene(
                    imported.AssimpScene, new GFDLibrary.Conversion.AnimationConverterOptions { Version = pack.Version });
                pack.AnimationPack = new AnimationPack(pack.Version)
                {
                    Animations = animations.Select(x => x.Animation).ToList(),
                    BlendAnimations = new System.Collections.Generic.List<Animation>()
                };
                imported.AssimpScene = null;

                AppDiagnostics.SetStage($"Writing temporary native model pack for '{modelPath}'");
                pack.Save(outputModelPath);
                File.WriteAllText(animationMapPath, JsonSerializer.Serialize(
                    new AnimationNameMap { Names = animations.Select(x => x.Name).ToArray() },
                    new JsonSerializerOptions { WriteIndented = true }));
                AppDiagnostics.Write("SCENE WORKER", $"Imported {animations.Count} clips and wrote the native pack for '{modelPath}'.");
                return 0;
            }
            catch (Exception ex)
            {
                AppDiagnostics.Write("SCENE WORKER ERROR", $"Isolated import failed for '{modelPath}'.", ex);
                return 1;
            }
        }
    }
}
