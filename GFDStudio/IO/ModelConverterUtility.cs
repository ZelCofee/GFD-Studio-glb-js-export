using System.Linq;
using System.Windows.Forms;
using GFDLibrary;
using GFDLibrary.Conversion;
using GFDLibrary.Conversion.AssimpNet;
using GFDLibrary.Conversion.AssimpNet.Utilities;
using GFDLibrary.Materials;
using GFDLibrary.Models;
using GFDStudio.FormatModules;
using GFDStudio.GUI.Forms;

namespace GFDStudio.IO
{
    public static class ModelConverterUtility
    {
        public static ModelPack ConvertAssimpModel(ModelPack originalModel)
        {
            using ( var dialog = new OpenFileDialog() )
            {
                dialog.AutoUpgradeEnabled = true;
                dialog.CheckPathExists = true;
                dialog.CheckFileExists = true;
                dialog.Filter = ModuleFilterGenerator.GenerateFilter( FormatModuleUsageFlags.ImportForEditing, typeof( AssimpScene ) ).Filter;
                dialog.Multiselect = false;
                dialog.SupportMultiDottedExtensions = true;
                dialog.Title = "Select an Assimp model.";
                dialog.ValidateNames = true;

                if ( dialog.ShowDialog() != DialogResult.OK )
                {
                    return null;
                }

                return ConvertAssimpModel( dialog.FileName, originalModel );
            }
        }

        public static ModelPack ConvertAssimpModel( string path, ModelPack originalModel)
        {
            var scene = AssimpHelper.ImportScene( path );
            using ( var dialog = new ModelConversionOptionsDialog( scene, originalModel ) )
            {
                if ( dialog.ShowDialog() != DialogResult.OK )
                    return null;

                var options = dialog.GetModelConversionOptions();
                return AssimpNetModelPackConverter.ConvertFromAssimpScene( path, options );
            }
        }

        /// <summary>Imports a scene asset without displaying the interactive conversion dialog.</summary>
        public static (ModelPack ModelPack, Assimp.Scene AssimpScene) ConvertAssimpModelForScene(string path)
        {
            AppDiagnostics.SetStage($"Starting raw Assimp import for scene asset '{path}' (no post-processing)");
            var scene = AssimpHelper.ImportSceneForEditingScene(path);
            if (scene == null)
                throw new System.IO.InvalidDataException($"Assimp could not import scene asset '{path}'.");

            AppDiagnostics.Write("SCENE", $"Assimp imported '{path}' with {scene.MeshCount} meshes and {scene.MaterialCount} materials.");
            AppDiagnostics.SetStage($"Preparing default model conversion options for '{path}'");
            var viewModel = new ModelConverterOptionsViewModel();
            var options = viewModel.MapToModelConverterOptions();

            AppDiagnostics.SetStage($"Converting Assimp scene data for '{path}'");
            var pack = AssimpNetModelPackConverter.ConvertFromAssimpScene(scene, path, options);
            return (pack, scene);
        }
    }
}
