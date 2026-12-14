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
                var importedNodes = pack.Model.Nodes.ToArray();
                int importedMeshes = importedNodes.Sum(node => node.Attachments?.Count(attachment => attachment.Type == GFDLibrary.Models.NodeAttachmentType.Mesh) ?? 0);
                int importedVertices = importedNodes
                    .SelectMany(node => node.Meshes)
                    .Sum(mesh => mesh.Vertices?.Length ?? 0);
                AppDiagnostics.Write("SCENE WORKER", $"Converted model structure: nodes={importedNodes.Length}, meshAttachments={importedMeshes}, vertices={importedVertices}.");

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
                var reloaded = GFDLibrary.Resource.Load<GFDLibrary.ModelPack>(outputModelPath);
                int savedMeshes = reloaded.Model?.Nodes.Sum(node => node.Attachments?.Count(attachment => attachment.Type == GFDLibrary.Models.NodeAttachmentType.Mesh) ?? 0) ?? 0;
                AppDiagnostics.Write("SCENE WORKER", $"Saved model structure: nodes={reloaded.Model?.Nodes.Count() ?? 0}, meshAttachments={savedMeshes}.");
                File.WriteAllText(animationMapPath, JsonSerializer.Serialize(
                    animations.Select(x => x.Name).ToArray(),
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
