using System.IO;
using GFDLibrary;
using GFDLibrary.Conversion.AssimpNet;

namespace GFDStudio.FormatModules
{
    public static class ModelPackExportHelper
    {
        public static void ExportFile( ModelPack modelPack, string path )
        {
            // FBX SDK removido do build: todos os formatos passam pelo Assimp.
            AssimpNetModelPackExporter.ExportFile( modelPack, path );
        }
    }
}
