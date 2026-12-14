using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using GFDLibrary.Conversion.AssimpNet.Utilities;
using GFDLibrary.Materials;
using GFDLibrary.Textures;
using Ai = Assimp;

namespace GFDLibrary.Conversion.AssimpNet
{
    public static class AssimpNetModelPackConverter
    {
        public static ModelPack ConvertFromAssimpScene( string filePath, ModelConverterOptions options )
        {
            // Import scene
            var aiScene = AssimpHelper.ImportScene( filePath );
            return ConvertFromAssimpScene(aiScene, filePath, options);
        }

        public static ModelPack ConvertFromAssimpScene(Ai.Scene aiScene, string filePath, ModelConverterOptions options)
        {
            if (aiScene == null) throw new InvalidDataException($"Assimp could not import '{filePath}'.");
            // For importing textures
            string baseDirectoryPath = Path.GetDirectoryName(filePath);

            // Build textures & Materials
            var model = new ModelPack( options.Version );
            model.Textures = new TextureDictionary( options.Version );
            model.Materials = new MaterialDictionary( options.Version );

            foreach ( var aiSceneMaterial in aiScene.Materials )
            {
                var optionsTemp = options;
                Material mat = ConvertMaterialAndTextures( aiSceneMaterial, aiScene, optionsTemp, baseDirectoryPath, model.Textures );
                model.Materials.Add( mat );

                Trace.TraceInformation( "ModelPackConverter -> Material added: " + mat );
            }

            // Create scene
            model.Model = AssimpNetModelConverter.ConvertFromAssimpScene( aiScene, options );

            return model;
        }

        private static Material ConvertMaterialAndTextures( Ai.Material aiMaterial, Ai.Scene aiScene, ModelConverterOptions options, string baseDirectoryPath, TextureDictionary textureDictionary )
        {
            // Convert all textures
            TextureInfo diffuseTexture = null;
            if ( aiMaterial.HasTextureDiffuse )
                diffuseTexture = ConvertTexture( aiMaterial.TextureDiffuse, aiScene, options, baseDirectoryPath );

            TextureInfo lightmapTexture = null;
            if ( aiMaterial.HasTextureLightMap )
                lightmapTexture = ConvertTexture( aiMaterial.TextureLightMap, aiScene, options, baseDirectoryPath );

            TextureInfo displacementTexture = null;
            if ( aiMaterial.HasTextureDisplacement )
                displacementTexture = ConvertTexture( aiMaterial.TextureDisplacement, aiScene, options, baseDirectoryPath );

            TextureInfo opacityTexture = null;
            if ( aiMaterial.HasTextureOpacity )
                opacityTexture = ConvertTexture( aiMaterial.TextureOpacity, aiScene, options, baseDirectoryPath );

            TextureInfo normalTexture = null;
            if ( aiMaterial.HasTextureNormal )
                normalTexture = ConvertTexture( aiMaterial.TextureNormal, aiScene, options, baseDirectoryPath );

            TextureInfo heightTexture = null;
            if ( aiMaterial.HasTextureHeight )
                heightTexture = ConvertTexture( aiMaterial.TextureHeight, aiScene, options, baseDirectoryPath );

            TextureInfo emissiveTexture = null;
            if ( aiMaterial.HasTextureEmissive )
                emissiveTexture = ConvertTexture( aiMaterial.TextureEmissive, aiScene, options, baseDirectoryPath );

            TextureInfo ambientTexture = null;
            if ( aiMaterial.HasTextureAmbient )
                ambientTexture = ConvertTexture( aiMaterial.TextureAmbient, aiScene, options, baseDirectoryPath );

            TextureInfo specularTexture = null;
            if ( aiMaterial.HasTextureSpecular )
                specularTexture = ConvertTexture( aiMaterial.TextureSpecular, aiScene, options, baseDirectoryPath );

            TextureInfo reflectionTexture = null;
            if ( aiMaterial.HasTextureReflection )
                reflectionTexture = ConvertTexture( aiMaterial.TextureReflection, aiScene, options, baseDirectoryPath );

            // Convert material
            string materialName = AssimpConverterCommon.UnescapeName( aiMaterial.Name );
            Material material = new Material( materialName );
            //if ( options.Version >= 0x02000000 )

            if ( diffuseTexture != null )
            {
                textureDictionary.Add( diffuseTexture.Texture );
                var materialOptions = options.DefaultMaterial;
                if ( options.Materials.TryGetValue( materialName, out var materialOptionsOverride ) )
                    materialOptions = materialOptionsOverride;

                material = MaterialFactory.CreateMaterial( materialName, diffuseTexture.Name, materialOptions.Preset );

                // Alpha textures on FBX cutout geometry (feathers, foliage, hair cards)
                // need a discard threshold. Blending the entire material makes layered
                // surfaces such as paper stacks look translucent and disables reliable
                // depth writes. Keep the material opaque and clip only nearly transparent
                // texels; surviving texels retain their original color.
                if ( HasAlpha( diffuseTexture.PixelFormat ) )
                {
                    material.DrawMethod = MaterialDrawMethod.Opaque;
                    material.Flags |= MaterialFlags.AlphaTest;
                    material.AlphaClip = 16; // 16 / 256 = 6.25% opacity
                    material.AlphaClipMode = AlphaClipMode.Greater;
                }
            }

            return material;
        }

        private static TextureInfo ConvertTexture( Ai.TextureSlot aiTextureSlot, Ai.Scene aiScene, ModelConverterOptions options, string baseDirectoryPath )
        {
            var relativeFilePath = aiTextureSlot.FilePath;
            var embeddedTexture = aiScene?.GetEmbeddedTexture( relativeFilePath );
            var fullFilePath = embeddedTexture == null
                ? Path.GetFullPath( Path.Combine( baseDirectoryPath, relativeFilePath ) )
                : null;
            var sourceName = embeddedTexture != null && !string.IsNullOrWhiteSpace( embeddedTexture.Filename )
                ? embeddedTexture.Filename
                : relativeFilePath;
            var textureName = AssimpConverterCommon.UnescapeName( Path.GetFileNameWithoutExtension( sourceName ) + ".dds" );
            if ( embeddedTexture != null && string.IsNullOrWhiteSpace( embeddedTexture.Filename ) )
                textureName = "embedded_" + relativeFilePath.TrimStart( '*' ) + ".dds";

            Texture texture;
            if ( embeddedTexture != null )
            {
                using var bitmap = DecodeEmbeddedTexture( embeddedTexture );
                texture = TextureEncoder.Encode( textureName, TextureFormat.DDS, bitmap );
            }
            else if ( !File.Exists( fullFilePath ) )
            {
                texture = Texture.CreateDefaultTexture( textureName );
            }
            else if ( relativeFilePath.EndsWith( ".dds", StringComparison.InvariantCultureIgnoreCase ) )
            {
                var ddsData = File.ReadAllBytes( fullFilePath );
                NormalizePremultipliedDxt2Header( ddsData );
                texture = new Texture( textureName, TextureFormat.DDS, ddsData );

            }
            else
            {
                var bitmap = new Bitmap( fullFilePath );
                texture = TextureEncoder.Encode( textureName, TextureFormat.DDS, bitmap );
            }
            if ( options.Version == ResourceVersion.MetaphorRefantazio)
                texture.IsTexSourceExternal = true;

            return TextureInfo.GetTextureInfo( texture );
        }

        private static Bitmap DecodeEmbeddedTexture( Ai.EmbeddedTexture embeddedTexture )
        {
            if ( embeddedTexture.HasCompressedData )
            {
                using var stream = new MemoryStream( embeddedTexture.CompressedData );
                using var decoded = new Bitmap( stream );
                return new Bitmap( decoded );
            }

            if ( !embeddedTexture.HasNonCompressedData || embeddedTexture.Width <= 0 || embeddedTexture.Height <= 0 )
                throw new InvalidDataException( $"Embedded texture '{embeddedTexture.Filename}' contains no decodable image data." );

            var bitmap = new Bitmap( embeddedTexture.Width, embeddedTexture.Height );
            var texels = embeddedTexture.NonCompressedData;
            for ( var y = 0; y < embeddedTexture.Height; y++ )
            for ( var x = 0; x < embeddedTexture.Width; x++ )
            {
                var texel = texels[y * embeddedTexture.Width + x];
                bitmap.SetPixel( x, y, Color.FromArgb( texel.A, texel.R, texel.G, texel.B ) );
            }

            return bitmap;
        }

        private static void NormalizePremultipliedDxt2Header( byte[] ddsData )
        {
            // DXT2 has the same BC2 blocks as DXT3; DXT2 only marks the RGB
            // channels as premultiplied. Several DDS readers reject the DXT2
            // FourCC outright, so expose the equivalent DXT3 block layout.
            const int fourCcOffset = 84;
            if ( ddsData != null && ddsData.Length >= fourCcOffset + 4 &&
                 ddsData[fourCcOffset] == (byte)'D' && ddsData[fourCcOffset + 1] == (byte)'X' &&
                 ddsData[fourCcOffset + 2] == (byte)'T' && ddsData[fourCcOffset + 3] == (byte)'2' )
                ddsData[fourCcOffset + 3] = (byte)'3';
        }

        private static bool HasAlpha( TexturePixelFormat pixelFormat )
        {
            return pixelFormat == TexturePixelFormat.BC2 || pixelFormat == TexturePixelFormat.BC3;
        }
    }

    public class ModelPackConverterOptions
    {
        /// <summary>
        /// Gets or sets the material preset that should be used while converting the materials.
        /// </summary>
        public object MaterialPreset { get; set; }

        /// <summary>
        /// Gets or sets the version to use for the converted resources.
        /// </summary>
        public uint Version { get; set; }

        /// <summary>
        /// Gets or sets whether to convert the up axis of the inverse bind pose matrices to Z-up. This is used by Persona 5's battle models for example.
        /// </summary>
        public bool ConvertSkinToZUp { get; set; }

        /// <summary>
        /// Gets or sets whether to generate dummy (white) vertex colors if they're not already present. Some material shaders rely on vertex colors being present, and the lack of them will cause graphics corruption.
        /// </summary>
        public bool GenerateVertexColors { get; set; }

        /// <summary>
        /// Sometimes extra vertex attributes are generated for one reason or another, on games using the GFD formats after P5 this causes problems if the data for the attributes does not exist, this sets the minimal amount of attributes to circumvent this issue.
        /// </summary>
        public bool MinimalVertexAttributes { get; set; }

        /// <summary>
        /// If, for whatever reason, the GFD Helper IDs are missing, we try to add them
        /// </summary>
        public bool AutoAddGFDHelperIDs { get; set; }

        public ModelPackConverterOptions()
        {
            // MaterialPreset = MaterialPreset.CharacterSkinP5;
            Version = ResourceVersion.Persona5;
            ConvertSkinToZUp = false;
            GenerateVertexColors = false;
            MinimalVertexAttributes = true;
        }
    }
}
