using System.Text.RegularExpressions;

namespace GFDLibrary.Conversion.AssimpNet.Utilities
{
    internal static class AssimpConverterCommon
    {
        // Based on Maxscript importer
        // Match only the legacy terminal attachment suffix. GLB exporter mesh nodes
        // may include source names such as "Arch_Mesh1_mesh0"; the old unanchored
        // expression misclassified those real model nodes and detached their meshes.
        public static readonly Regex LegacyMeshAttachmentNameRegex = new( "_Mesh([0-9]+)$", RegexOptions.Compiled );
        public static readonly Regex MeshAttachmentNameRegex = new
            ( $"{ModelConversionHelpers.MeshAttachmentNameSuffix}([0-9]+)", RegexOptions.Compiled );

        public static string UnescapeName( string name )
        {
            return name.Replace( "___", " " );
        }

        public static string EscapeName( string name )
        {
            return name.Replace( " ", "___" );
        }
    }
}
