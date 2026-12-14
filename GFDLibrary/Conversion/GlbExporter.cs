using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GFDLibrary.Animations;
using GFDLibrary.Materials;
using GFDLibrary.Models;
using GFDLibrary.Textures;

namespace GFDLibrary.Conversion
{
    /// <summary>
    /// Opções da exportação para GLB.
    /// </summary>
    public class GlbExportOptions
    {
        /// <summary>Mantém o canal alpha de todas as texturas (PNG). Padrão: só nos materiais que realmente são transparentes.</summary>
        public bool KeepAlpha { get; set; } = false;

        /// <summary>Qualidade do JPEG usado nas texturas sem transparência (1-100).</summary>
        public int JpegQuality { get; set; } = 90;

        /// <summary>Reduz texturas maiores que isso (0 = não reduz).</summary>
        public int MaxTextureSize { get; set; } = 0;

        /// <summary>Inverte o V das coordenadas de textura.</summary>
        public bool FlipV { get; set; } = false;

        /// <summary>Descarta animações com dados idênticos a uma que já foi exportada.</summary>
        public bool RemoveDuplicateAnimations { get; set; } = true;

        /// <summary>Exporta também as "blend animations" (relativas/aditivas).</summary>
        public bool IncludeBlendAnimations { get; set; } = false;

        /// <summary>Grava também um módulo .js (GLB em base64) ao lado do .glb, pronto para o app carregar.</summary>
        public bool WriteJsModule { get; set; } = true;

        /// <summary>Mantém o .glb depois de gerar o .js. Desligue se só precisar do .js.</summary>
        public bool KeepGlb { get; set; } = true;
    }

    public class GlbAnimationSource
    {
        public string Name { get; set; }
        public Animation Animation { get; set; }
    }

    public class GlbExportedAnimation
    {
        public string Name { get; set; }
        public float Duration { get; set; }
        public int NodeChannels { get; set; }
        public int MaterialTracks { get; set; }
    }

    public class GlbExportReport
    {
        public List<string> Warnings { get; } = new List<string>();
        public List<GlbExportedAnimation> Animations { get; } = new List<GlbExportedAnimation>();
        public int MeshCount { get; set; }
        public int MaterialCount { get; set; }
        public int TextureCount { get; set; }
        public int JointCount { get; set; }
        public int DuplicateAnimationsSkipped { get; set; }
    }

    /// <summary>
    /// Exporta um ModelPack (modelo + materiais + texturas) e animações do GFD para um arquivo .glb
    /// com esqueleto (skin) e animações. Não depende do Assimp.
    /// </summary>
    public sealed class GlbExporter
    {
        private readonly GlbExportOptions mOptions;
        private readonly MemoryStream mBin = new MemoryStream();
        private readonly List<object> mBufferViews = new List<object>();
        private readonly List<object> mAccessors = new List<object>();
        private readonly GlbExportReport mReport = new GlbExportReport();
        private readonly Dictionary<string, int> mTimeAccessorCache = new Dictionary<string, int>();

        private GlbExporter( GlbExportOptions options )
        {
            mOptions = options ?? new GlbExportOptions();
        }

        public static GlbExportReport Export( ModelPack modelPack, IEnumerable<GlbAnimationSource> animations, string outputPath, GlbExportOptions options = null )
        {
            var exporter = new GlbExporter( options );
            var glb = exporter.Build( modelPack, animations?.ToList() ?? new List<GlbAnimationSource>() );
            File.WriteAllBytes( outputPath, glb );
            return exporter.mReport;
        }

        /// <summary>
        /// Converte um .glb em um módulo .js que registra o modelo em window.PERSONAS[id].
        /// Vários arquivos .js podem ser carregados na mesma página sem se sobrepor.
        /// </summary>
        public static string WriteJsModule( string glbPath, string id, string jsPath )
        {
            var safeId = new string( ( id ?? "persona" ).ToLowerInvariant().Select( c => char.IsLetterOrDigit( c ) && c < 128 || c == '_' || c == '-' ? c : '_' ).ToArray() );
            var base64 = Convert.ToBase64String( File.ReadAllBytes( glbPath ) );
            File.WriteAllText( jsPath, "window.PERSONAS=window.PERSONAS||{};window.PERSONAS[\"" + safeId + "\"]=\"" + base64 + "\";\n", new UTF8Encoding( false ) );
            return safeId;
        }

        // ---------------------------------------------------------------- construção

        private byte[] Build( ModelPack pack, List<GlbAnimationSource> animSources )
        {
            var model = pack.Model;
            if ( model == null || model.RootNode == null )
                throw new InvalidOperationException( "O arquivo não contém um modelo." );

            var gfdNodes = model.Nodes.ToList();
            var nodeIndex = new Dictionary<Node, int>( ReferenceEqualityComparer.Instance );
            for ( int i = 0; i < gfdNodes.Count; i++ )
                nodeIndex[gfdNodes[i]] = i;

            // ---- nós
            var gltfNodes = new List<Dictionary<string, object>>();
            foreach ( var node in gfdNodes )
            {
                var d = new Dictionary<string, object>();
                d["name"] = node.Name ?? ( "node" + gltfNodes.Count );

                var t = node.Translation;
                var r = Quaternion.Normalize( node.Rotation );
                var s = node.Scale;

                if ( Math.Abs( s.X - s.Y ) > 1e-4f || Math.Abs( s.X - s.Z ) > 1e-4f )
                    mReport.Warnings.Add( $"Nó '{node.Name}' tem escala não uniforme; a ordem de rotação/escala pode divergir." );

                if ( t != Vector3.Zero ) d["translation"] = new float[] { Fin( t.X ), Fin( t.Y ), Fin( t.Z ) };
                if ( r != Quaternion.Identity ) d["rotation"] = new float[] { Fin( r.X ), Fin( r.Y ), Fin( r.Z ), Fin( r.W ) };
                if ( s != Vector3.One ) d["scale"] = new float[] { Fin( s.X ), Fin( s.Y ), Fin( s.Z ) };
                gltfNodes.Add( d );
            }

            var childLists = new List<List<int>>();
            for ( int i = 0; i < gfdNodes.Count; i++ )
            {
                var list = new List<int>();
                foreach ( var child in gfdNodes[i].Children )
                    list.Add( nodeIndex[child] );
                childLists.Add( list );
            }

            // ---- skin
            var jointNodes = new List<int>();
            var boneToJointIndex = Array.Empty<int>();
            int skinIndex = -1;
            var skins = new List<object>();
            if ( model.Bones != null && model.Bones.Count > 0 )
            {
                boneToJointIndex = new int[model.Bones.Count];
                var jointIndexByNode = new Dictionary<int, int>();
                var ibm = new List<float>( model.Bones.Count * 16 );
                for ( int b = 0; b < model.Bones.Count; b++ )
                {
                    int boneNodeIndex = model.Bones[b].NodeIndex;
                    if ( jointIndexByNode.TryGetValue( boneNodeIndex, out int existingJointIndex ) )
                    {
                        // GFD palettes can repeat a node when separate meshes have
                        // different inverse-bind entries. glTF skin.joints must be
                        // unique, so map every source palette entry to one node joint.
                        boneToJointIndex[b] = existingJointIndex;
                        continue;
                    }

                    var boneNode = gfdNodes[boneNodeIndex];
                    int jointIndex = jointNodes.Count;
                    jointIndexByNode.Add( boneNodeIndex, jointIndex );
                    boneToJointIndex[b] = jointIndex;
                    jointNodes.Add( boneNodeIndex );

                    // Os vértices são exportados já na pose de repouso do arquivo,
                    // então a inversa do bind é simplesmente a inversa do mundo do osso.
                    if ( !Matrix4x4.Invert( boneNode.WorldTransform, out var inv ) )
                    {
                        inv = Matrix4x4.Identity;
                        mReport.Warnings.Add( $"Osso '{boneNode.Name}' tem matriz não inversível." );
                    }

                    // System.Numerics (linhas) -> glTF (colunas): a ordem de memória é a mesma.
                    var m = new float[]
                    {
                        inv.M11, inv.M12, inv.M13, inv.M14,
                        inv.M21, inv.M22, inv.M23, inv.M24,
                        inv.M31, inv.M32, inv.M33, inv.M34,
                        inv.M41, inv.M42, inv.M43, inv.M44,
                    };
                    for ( int k = 0; k < 16; k++ ) ibm.Add( Fin( m[k] ) );
                }

                int ibmAccessor = AddAccessor( FloatBytes( ibm.ToArray() ), 5126, jointNodes.Count, "MAT4", null );
                skins.Add( new Dictionary<string, object>
                {
                    { "joints", jointNodes.ToArray() },
                    { "inverseBindMatrices", ibmAccessor },
                    { "skeleton", nodeIndex[model.RootNode] },
                } );
                skinIndex = 0;
                mReport.JointCount = jointNodes.Count;
            }

            // ---- materiais / texturas
            var texBuilder = new TextureBuilder( this, pack );
            var materialIndexByName = new Dictionary<string, int>( StringComparer.Ordinal );
            var gltfMaterials = new List<object>();
            if ( pack.Materials != null )
            {
                foreach ( var material in pack.Materials.Materials )
                {
                    materialIndexByName[material.Name] = gltfMaterials.Count;
                    gltfMaterials.Add( BuildMaterial( material, texBuilder ) );
                }
            }
            int defaultMaterial = -1;

            // ---- malhas
            var gltfMeshes = new List<object>();
            for ( int n = 0; n < gfdNodes.Count; n++ )
            {
                var node = gfdNodes[n];
                if ( !node.HasAttachments ) continue;

                int meshNo = 0;
                foreach ( var mesh in node.Meshes )
                {
                    if ( mesh.Vertices == null || mesh.Vertices.Length == 0 || mesh.Triangles == null || mesh.Triangles.Length == 0 )
                        continue;

                    int matIdx;
                    if ( mesh.MaterialName == null || !materialIndexByName.TryGetValue( mesh.MaterialName, out matIdx ) )
                    {
                        if ( defaultMaterial < 0 )
                        {
                            defaultMaterial = gltfMaterials.Count;
                            gltfMaterials.Add( new Dictionary<string, object>
                            {
                                { "name", "default" },
                                { "doubleSided", true },
                                { "pbrMetallicRoughness", new Dictionary<string, object> { { "baseColorFactor", new float[] { 0.8f, 0.8f, 0.8f, 1f } }, { "metallicFactor", 0f }, { "roughnessFactor", 1f } } },
                            } );
                        }
                        matIdx = defaultMaterial;
                    }

                    bool skinned = skinIndex >= 0 && mesh.VertexWeights != null && mesh.VertexWeights.Length == mesh.VertexCount;
                    var primitive = BuildPrimitive( model, gfdNodes, node, mesh, skinned, matIdx, boneToJointIndex );
                    gltfMeshes.Add( new Dictionary<string, object>
                    {
                        { "name", ( node.Name ?? "node" ) + "_" + meshNo },
                        { "primitives", new object[] { primitive } },
                    } );

                    var meshNode = new Dictionary<string, object>
                    {
                        { "name", skinned
                            ? ModelConversionHelpers.GetMeshExportName( node.Name ?? "node", meshNo )
                            : ( node.Name ?? "node" ) + "_mesh" + meshNo },
                        { "mesh", gltfMeshes.Count - 1 },
                    };
                    if ( skinned ) meshNode["skin"] = skinIndex;
                    gltfNodes.Add( meshNode );
                    // Skinned vertices above are baked into model/world space. Keep
                    // their glTF attachment nodes at the model root, as expected by
                    // the Assimp GFD importer, so the skeleton transform is not applied
                    // a second time and the importer can map the mesh back to its node.
                    childLists[skinned ? nodeIndex[model.RootNode] : n].Add( gltfNodes.Count - 1 );
                    childLists.Add( new List<int>() );
                    meshNo++;
                    mReport.MeshCount++;
                }
            }

            for ( int i = 0; i < childLists.Count; i++ )
                if ( childLists[i].Count > 0 )
                    gltfNodes[i]["children"] = childLists[i].ToArray();

            // ---- animações
            var nodeByName = new Dictionary<string, int>( StringComparer.Ordinal );
            for ( int i = 0; i < gfdNodes.Count; i++ )
                if ( gfdNodes[i].Name != null && !nodeByName.ContainsKey( gfdNodes[i].Name ) )
                    nodeByName[gfdNodes[i].Name] = i;

            var gltfAnimations = new List<object>();
            var seen = new HashSet<string>();
            var usedNames = new HashSet<string>();
            foreach ( var src in animSources )
            {
                if ( src?.Animation == null ) continue;
                var built = BuildAnimation( src, gfdNodes, nodeByName, seen, usedNames );
                if ( built != null ) gltfAnimations.Add( built );
            }

            // ---- JSON
            var root = new Dictionary<string, object>();
            root["asset"] = new Dictionary<string, object> { { "version", "2.0" }, { "generator", "GFD Studio (GLB exporter)" } };
            root["scene"] = 0;
            root["scenes"] = new object[] { new Dictionary<string, object> { { "nodes", new int[] { nodeIndex[model.RootNode] } } } };
            root["nodes"] = gltfNodes;
            if ( gltfMeshes.Count > 0 ) root["meshes"] = gltfMeshes;
            if ( skins.Count > 0 ) root["skins"] = skins;
            if ( gltfMaterials.Count > 0 ) root["materials"] = gltfMaterials;
            texBuilder.WriteTo( root );
            if ( gltfAnimations.Count > 0 ) root["animations"] = gltfAnimations;
            root["accessors"] = mAccessors;
            root["bufferViews"] = mBufferViews;
            root["buffers"] = new object[] { new Dictionary<string, object> { { "byteLength", ( int )Align4( mBin.Length ) } } };

            mReport.MaterialCount = gltfMaterials.Count;
            mReport.TextureCount = texBuilder.ImageCount;

            PadBin();
            var json = Encoding.UTF8.GetBytes( JsonSerializer.Serialize( root ) );
            return PackGlb( json, mBin.ToArray() );
        }

        // ---------------------------------------------------------------- geometria

        private Dictionary<string, object> BuildPrimitive( Model model, List<Node> gfdNodes, Node node, Mesh mesh, bool skinned, int materialIndex, int[] boneToJointIndex )
        {
            var bones = model.Bones ?? new List<Bone>();
            var transformed = skinned
                ? mesh.Transform( node, gfdNodes, bones, true, true, null )      // espaço do mundo, pose de repouso
                : mesh.Transform( node, gfdNodes, bones, false, false, null );  // espaço local do nó

            var verts = transformed.Vertices;
            var normals = transformed.Normals;
            int count = verts.Length;

            var pos = new float[count * 3];
            var min = new float[] { float.MaxValue, float.MaxValue, float.MaxValue };
            var max = new float[] { float.MinValue, float.MinValue, float.MinValue };
            for ( int i = 0; i < count; i++ )
            {
                var v = verts[i];
                var a = new float[] { Fin( v.X ), Fin( v.Y ), Fin( v.Z ) };
                for ( int c = 0; c < 3; c++ )
                {
                    pos[i * 3 + c] = a[c];
                    if ( a[c] < min[c] ) min[c] = a[c];
                    if ( a[c] > max[c] ) max[c] = a[c];
                }
            }

            var attrs = new Dictionary<string, object>();
            attrs["POSITION"] = AddAccessor( FloatBytes( pos ), 5126, count, "VEC3", 34962, min, max );

            if ( normals != null )
            {
                var nrm = new float[count * 3];
                for ( int i = 0; i < count; i++ )
                {
                    nrm[i * 3] = Fin( normals[i].X );
                    nrm[i * 3 + 1] = Fin( normals[i].Y );
                    nrm[i * 3 + 2] = Fin( normals[i].Z );
                }
                attrs["NORMAL"] = AddAccessor( FloatBytes( nrm ), 5126, count, "VEC3", 34962 );
            }

            for ( int ch = 0; ch < mesh.TexCoordChannels.Length; ch++ )
            {
                var uv = mesh.TexCoordChannels[ch];
                if ( uv == null || uv.Length == 0 ) continue;
                if ( uv.Length != count )
                {
                    mReport.Warnings.Add( $"A malha '{node.Name}' tem {uv.Length} UVs no canal {ch}, mas {count} vértices; o canal foi ignorado." );
                    continue;
                }
                var f = new float[count * 2];
                for ( int i = 0; i < count; i++ )
                {
                    f[i * 2] = Fin( uv[i].X );
                    f[i * 2 + 1] = Fin( mOptions.FlipV ? 1f - uv[i].Y : uv[i].Y );
                }
                attrs["TEXCOORD_" + ch] = AddAccessor( FloatBytes( f ), 5126, count, "VEC2", 34962 );
            }

            for ( int ch = 0; ch < mesh.ColorChannels.Length; ch++ )
            {
                var colors = mesh.ColorChannels[ch];
                if ( colors == null || colors.Length == 0 ) continue;
                if ( colors.Length != count )
                {
                    mReport.Warnings.Add( $"A malha '{node.Name}' tem {colors.Length} cores no canal {ch}, mas {count} vértices; o canal foi ignorado." );
                    continue;
                }

                var rgba = new float[count * 4];
                for ( int i = 0; i < count; i++ )
                {
                    rgba[i * 4] = colors[i].R / 255f;
                    rgba[i * 4 + 1] = colors[i].G / 255f;
                    rgba[i * 4 + 2] = colors[i].B / 255f;
                    rgba[i * 4 + 3] = colors[i].A / 255f;
                }
                attrs["COLOR_" + ch] = AddAccessor( FloatBytes( rgba ), 5126, count, "VEC4", 34962 );
            }

            if ( skinned )
            {
                var joints = new ushort[count * 4];
                var weights = new float[count * 4];
                for ( int i = 0; i < count; i++ )
                {
                    var vw = mesh.VertexWeights[i];
                    float sum = 0;
                    int n = ( vw.Weights == null || vw.Indices == null ) ? 0 : Math.Min( 4, Math.Min( vw.Weights.Length, vw.Indices.Length ) );
                    for ( int j = 0; j < n; j++ )
                    {
                        if ( vw.Weights[j] <= 0 ) continue;
                        int boneIndex = vw.Indices[j];
                        if ( boneIndex >= boneToJointIndex.Length )
                            throw new InvalidDataException( $"A malha '{node.Name}' referencia o osso {boneIndex}, mas a paleta tem apenas {boneToJointIndex.Length} entradas." );
                        joints[i * 4 + j] = ( ushort )boneToJointIndex[boneIndex];
                        weights[i * 4 + j] = vw.Weights[j];
                        sum += vw.Weights[j];
                    }

                    if ( sum > 0 )
                        for ( int j = 0; j < 4; j++ ) weights[i * 4 + j] /= sum;
                    else
                        weights[i * 4] = 1f; // sem peso nenhum: prende no joint 0
                }
                attrs["JOINTS_0"] = AddAccessor( UShortBytes( joints ), 5123, count, "VEC4", 34962 );
                attrs["WEIGHTS_0"] = AddAccessor( FloatBytes( weights ), 5126, count, "VEC4", 34962 );
            }

            var tris = mesh.Triangles;
            int idxCount = tris.Length * 3;
            int idxAccessor;
            if ( count <= 65535 )
            {
                var idx = new ushort[idxCount];
                for ( int i = 0; i < tris.Length; i++ )
                {
                    idx[i * 3] = ( ushort )tris[i].A;
                    idx[i * 3 + 1] = ( ushort )tris[i].B;
                    idx[i * 3 + 2] = ( ushort )tris[i].C;
                }
                idxAccessor = AddAccessor( UShortBytes( idx ), 5123, idxCount, "SCALAR", 34963 );
            }
            else
            {
                var idx = new uint[idxCount];
                for ( int i = 0; i < tris.Length; i++ )
                {
                    idx[i * 3] = tris[i].A;
                    idx[i * 3 + 1] = tris[i].B;
                    idx[i * 3 + 2] = tris[i].C;
                }
                var bytes = new byte[idx.Length * 4];
                Buffer.BlockCopy( idx, 0, bytes, 0, bytes.Length );
                idxAccessor = AddAccessor( bytes, 5125, idxCount, "SCALAR", 34963 );
            }

            return new Dictionary<string, object>
            {
                { "attributes", attrs },
                { "indices", idxAccessor },
                { "material", materialIndex },
                { "mode", 4 },
            };
        }

        // ---------------------------------------------------------------- materiais

        private Dictionary<string, object> BuildMaterial( Material material, TextureBuilder tex )
        {
            var d = new Dictionary<string, object>();
            d["name"] = material.Name;
            d["doubleSided"] = material.DisableBackfaceCulling != 0;

            bool opaque = material.DrawMethod == MaterialDrawMethod.Opaque;
            bool alphaMask = opaque && material.Flags.HasFlag( MaterialFlags.AlphaTest ) && material.DiffuseMap != null;
            bool alphaBlend = !opaque;
            bool needsAlpha = alphaMask || alphaBlend;
            d["alphaMode"] = alphaMask ? "MASK" : alphaBlend ? "BLEND" : "OPAQUE";
            if ( alphaMask )
                d["alphaCutoff"] = Math.Clamp( ( float )material.AlphaClip / 256f, 0f, 1f );

            var pbr = new Dictionary<string, object>();
            pbr["metallicFactor"] = 0f;
            var legacy = material.LegacyParameters;
            var baseColor = legacy != null && material.Flags.HasFlag( MaterialFlags.HasDiffuseColor )
                ? legacy.DiffuseColor
                : new Vector4( 1f, 1f, 1f, 1f );
            var ambientColor = legacy != null && material.Flags.HasFlag( MaterialFlags.HasAmbientColor )
                ? legacy.AmbientColor
                : Vector4.One;
            var emissiveColor = legacy != null && material.Flags.HasFlag( MaterialFlags.HasEmissiveColor )
                ? legacy.EmissiveColor
                : Vector4.Zero;
            var specularColor = legacy != null && material.Flags.HasFlag( MaterialFlags.HasSpecularColor )
                ? legacy.SpecularColor
                : Vector4.Zero;
            float specularPower = Math.Max( 0f, specularColor.W );
            pbr["roughnessFactor"] = specularPower > 0f
                ? Math.Clamp( MathF.Sqrt( 2f / ( specularPower + 2f ) ), 0.04f, 1f )
                : 1f;

            int diffuse = tex.Add( material.DiffuseMap, needsAlpha );
            if ( diffuse >= 0 )
            {
                pbr["baseColorTexture"] = new Dictionary<string, object> { { "index", diffuse } };
                pbr["baseColorFactor"] = new float[] { Fin( baseColor.X ), Fin( baseColor.Y ), Fin( baseColor.Z ), Fin( baseColor.W ) };
            }
            else
            {
                var c = legacy != null && material.Flags.HasFlag( MaterialFlags.HasDiffuseColor )
                    ? legacy.DiffuseColor
                    : new Vector4( 0.8f, 0.8f, 0.8f, 1f );
                baseColor = c;
                pbr["baseColorFactor"] = new float[] { Fin( c.X ), Fin( c.Y ), Fin( c.Z ), alphaBlend ? Fin( c.W ) : 1f };
            }
            if ( material.Flags.HasFlag( MaterialFlags.HasEmissiveColor ) )
                d["emissiveFactor"] = new float[] { Fin( emissiveColor.X ), Fin( emissiveColor.Y ), Fin( emissiveColor.Z ) };
            d["pbrMetallicRoughness"] = pbr;

            // Todos os mapas do material vão em extras (o glTF só tem lugar para alguns),
            // incluindo o mapa de destaque/brilho e as informações de blend do jogo.
            var maps = new Dictionary<string, object>();
            AddMap( maps, "diffuse", material.DiffuseMap, tex, needsAlpha );
            AddMap( maps, "normal", material.NormalMap, tex, false );
            AddMap( maps, "specular", material.SpecularMap, tex, false );
            AddMap( maps, "reflection", material.ReflectionMap, tex, false );
            AddMap( maps, "highlight", material.HighlightMap, tex, true );
            AddMap( maps, "glow", material.GlowMap, tex, true );
            AddMap( maps, "night", material.NightMap, tex, false );
            AddMap( maps, "detail", material.DetailMap, tex, false );
            AddMap( maps, "shadow", material.ShadowMap, tex, false );
            AddMap( maps, "map10", material.TextureMap10, tex, false );

            var type0 = material.Attributes?.OfType<MaterialAttributeType0>().FirstOrDefault();
            var type1 = material.Attributes?.OfType<MaterialAttributeType1>().FirstOrDefault();
            var type4 = material.Attributes?.OfType<MaterialAttributeType4>().FirstOrDefault();

            var gfd = new Dictionary<string, object>();
            gfd["drawMethod"] = material.DrawMethod.ToString();
            gfd["alphaClip"] = ( int )material.AlphaClip;
            gfd["alphaClipMode"] = material.AlphaClipMode.ToString();
            gfd["ambientColor"] = new float[] { Fin( ambientColor.X ), Fin( ambientColor.Y ), Fin( ambientColor.Z ), Fin( ambientColor.W ) };
            gfd["diffuseColor"] = new float[] { Fin( baseColor.X ), Fin( baseColor.Y ), Fin( baseColor.Z ), Fin( baseColor.W ) };
            gfd["emissiveColor"] = new float[] { Fin( emissiveColor.X ), Fin( emissiveColor.Y ), Fin( emissiveColor.Z ), Fin( emissiveColor.W ) };
            gfd["specularColor"] = new float[] { Fin( specularColor.X ), Fin( specularColor.Y ), Fin( specularColor.Z ), Fin( specularColor.W ) };
            gfd["reflectivity"] = legacy?.Reflectivity ?? 0f;
            gfd["diffusivity"] = legacy?.Diffusivity ?? 0f;
            gfd["hasDiffuseMap"] = material.DiffuseMap != null;
            gfd["sourceColors"] = legacy == null ? null : new Dictionary<string, object>
            {
                { "ambient", new float[] { Fin( legacy.AmbientColor.X ), Fin( legacy.AmbientColor.Y ), Fin( legacy.AmbientColor.Z ), Fin( legacy.AmbientColor.W ) } },
                { "diffuse", new float[] { Fin( legacy.DiffuseColor.X ), Fin( legacy.DiffuseColor.Y ), Fin( legacy.DiffuseColor.Z ), Fin( legacy.DiffuseColor.W ) } },
                { "emissive", new float[] { Fin( legacy.EmissiveColor.X ), Fin( legacy.EmissiveColor.Y ), Fin( legacy.EmissiveColor.Z ), Fin( legacy.EmissiveColor.W ) } },
                { "specular", new float[] { Fin( legacy.SpecularColor.X ), Fin( legacy.SpecularColor.Y ), Fin( legacy.SpecularColor.Z ), Fin( legacy.SpecularColor.W ) } },
            };
            gfd["blendSourceColor"] = material.BlendSourceColor;
            gfd["blendDestinationColor"] = material.BlendDestinationColor;
            gfd["sourceAlpha"] = material.SourceAlpha;
            gfd["destinationAlpha"] = material.DestinationAlpha;
            gfd["disableBackfaceCulling"] = material.DisableBackfaceCulling;
            gfd["flags2Value"] = ( int )material.Flags2;
            gfd["flagsValue"] = unchecked( ( int )material.Flags );
            gfd["texCoordFlags0"] = material.TexCoordFlags0;
            gfd["texCoordFlags1"] = material.TexCoordFlags1;
            gfd["highlightMapBlendMode"] = material.HighlightMapBlendMode.ToString();
            gfd["highlightMapBlendModeValue"] = ( int )material.HighlightMapBlendMode;
            gfd["flags"] = material.Flags.ToString();
            gfd["hasUVAnimation"] = material.Flags.HasFlag( MaterialFlags.HasUVAnimation );
            gfd["legacyAttributes"] = new Dictionary<string, object>
            {
                ["type0"] = type0 == null ? null : new Dictionary<string, object>
                {
                    ["present"] = true,
                    ["color"] = new[] { Fin( type0.Color.X ), Fin( type0.Color.Y ), Fin( type0.Color.Z ), Fin( type0.Color.W ) },
                    ["lightThreshold"] = Fin( type0.LightTreshold ), ["lightFactor"] = Fin( type0.LightFactor ),
                    ["lightBrightness"] = Fin( type0.LightBrightness ), ["shadowThreshold"] = Fin( type0.ShadowTreshold ),
                    ["shadowFactor"] = Fin( type0.ShadowFactor ), ["flagsValue"] = ( int )type0.Type0Flags
                },
                ["type1"] = type1 == null ? null : new Dictionary<string, object>
                {
                    ["present"] = true,
                    ["lightColor"] = new[] { Fin( type1.LightColor.X ), Fin( type1.LightColor.Y ), Fin( type1.LightColor.Z ), Fin( type1.LightColor.W ) },
                    ["lightThreshold"] = Fin( type1.LightTreshold ), ["lightFactor"] = Fin( type1.LightFactor )
                },
                ["type4"] = type4 == null ? null : new Dictionary<string, object>
                {
                    ["present"] = true,
                    ["lightColor"] = new[] { Fin( type4.LightColor.X ), Fin( type4.LightColor.Y ), Fin( type4.LightColor.Z ), Fin( type4.LightColor.W ) },
                    ["lightThreshold"] = Fin( type4.LightThreshold ), ["lightFactor"] = Fin( type4.LightFactor )
                }
            };
            gfd["maps"] = maps;
            d["extras"] = new Dictionary<string, object> { { "gfd", gfd } };
            return d;
        }

        private static void AddMap( Dictionary<string, object> maps, string key, TextureMap map, TextureBuilder tex, bool needsAlpha )
        {
            if ( map == null || string.IsNullOrEmpty( map.Name ) ) return;
            int idx = tex.Add( map, needsAlpha );
            maps[key] = new Dictionary<string, object>
            {
                { "name", map.Name }, { "texture", idx },
                { "minificationFilter", map.MinificationFilter.ToString() },
                { "minificationFilterValue", ( byte )map.MinificationFilter },
                { "magnificationFilter", map.MagnificationFilter.ToString() },
                { "magnificationFilterValue", ( byte )map.MagnificationFilter },
                { "wrapModeU", map.WrapModeU.ToString() },
                { "wrapModeUValue", ( byte )map.WrapModeU },
                { "wrapModeV", map.WrapModeV.ToString() },
                { "wrapModeVValue", ( byte )map.WrapModeV },
            };
        }

        /// <summary>Converte as texturas do ModelPack em imagens do glTF, sem repetir imagens.</summary>
        private sealed class TextureBuilder
        {
            private readonly GlbExporter mOwner;
            private readonly ModelPack mPack;
            private readonly List<object> mImages = new List<object>();
            private readonly List<object> mTextures = new List<object>();
            private readonly List<object> mSamplers = new List<object>();
            private readonly Dictionary<string, int> mImageByKey = new Dictionary<string, int>( StringComparer.OrdinalIgnoreCase );
            private readonly Dictionary<string, int> mTextureByKey = new Dictionary<string, int>( StringComparer.OrdinalIgnoreCase );
            private readonly Dictionary<string, int> mSamplerByKey = new Dictionary<string, int>( StringComparer.Ordinal );

            public int ImageCount => mImages.Count;

            public TextureBuilder( GlbExporter owner, ModelPack pack )
            {
                mOwner = owner;
                mPack = pack;
            }

            /// <returns>índice da textura no glTF, ou -1 se não existir/não decodificar.</returns>
            public int Add( TextureMap map, bool needsAlpha )
            {
                if ( map == null || string.IsNullOrEmpty( map.Name ) || mPack.Textures == null ) return -1;

                // a mesma textura pode virar duas imagens (JPEG sem alpha e PNG com alpha), conforme o uso
                bool alpha = needsAlpha || mOwner.mOptions.KeepAlpha;
                string imageKey = map.Name + ( alpha ? "|alpha" : "|opaque" );
                int minFilter = ToGltfMinFilter( map.MinificationFilter );
                int magFilter = ToGltfMagFilter( map.MagnificationFilter );
                int wrapS = ToGltfWrap( map.WrapModeU );
                int wrapT = ToGltfWrap( map.WrapModeV );
                string samplerKey = $"{minFilter}:{magFilter}:{wrapS}:{wrapT}";
                string textureKey = imageKey + "|" + samplerKey;
                if ( mTextureByKey.TryGetValue( textureKey, out int existing ) ) return existing;

                int imageIndex;
                if ( !mImageByKey.TryGetValue( imageKey, out imageIndex ) )
                {
                    if ( !mPack.Textures.TryGetTexture( map.Name, out var texture ) || texture.Data == null || texture.Data.Length == 0 )
                    {
                        mOwner.mReport.Warnings.Add( $"Textura '{map.Name}' não está no arquivo (provavelmente externa)." );
                        mTextureByKey[textureKey] = -1;
                        return -1;
                    }

                    byte[] bytes;
                    string mime;
                    try
                    {
                        using ( var bitmap = TextureDecoder.Decode( texture ) )
                            bytes = mOwner.EncodeImage( bitmap, alpha, out mime );
                    }
                    catch ( Exception ex )
                    {
                        mOwner.mReport.Warnings.Add( $"Não consegui decodificar a textura '{map.Name}': {ex.Message}" );
                        mTextureByKey[textureKey] = -1;
                        return -1;
                    }

                    int view = mOwner.AddBufferView( bytes, null );
                    mImages.Add( new Dictionary<string, object>
                    {
                        { "name", Path.GetFileNameWithoutExtension( map.Name ) },
                        { "mimeType", mime },
                        { "bufferView", view },
                    } );
                    imageIndex = mImages.Count - 1;
                    mImageByKey[imageKey] = imageIndex;
                }

                if ( !mSamplerByKey.TryGetValue( samplerKey, out int samplerIndex ) )
                {
                    samplerIndex = mSamplers.Count;
                    mSamplers.Add( new Dictionary<string, object>
                    {
                        { "magFilter", magFilter }, { "minFilter", minFilter },
                        { "wrapS", wrapS }, { "wrapT", wrapT },
                    } );
                    mSamplerByKey[samplerKey] = samplerIndex;
                }

                mTextures.Add( new Dictionary<string, object> { { "sampler", samplerIndex }, { "source", imageIndex } } );
                mTextureByKey[textureKey] = mTextures.Count - 1;
                return mTextures.Count - 1;
            }

            private static int ToGltfMinFilter( TextureFilteringMethod filter ) => filter switch
            {
                TextureFilteringMethod.Nearest => 9728,
                TextureFilteringMethod.Linear => 9729,
                TextureFilteringMethod.Nearest_Nearest => 9984,
                TextureFilteringMethod.Linear_Nearest => 9985,
                TextureFilteringMethod.Nearest_Linear => 9986,
                TextureFilteringMethod.Linear_Linear => 9987,
                TextureFilteringMethod.ConvolutionMin => 9987,
                TextureFilteringMethod.ConvolutionMag => 9987,
                _ => 9987,
            };

            private static int ToGltfMagFilter( TextureFilteringMethod filter ) => filter switch
            {
                TextureFilteringMethod.Nearest or TextureFilteringMethod.Nearest_Nearest or TextureFilteringMethod.Linear_Nearest => 9728,
                _ => 9729,
            };

            private static int ToGltfWrap( TextureWrapMethod wrap ) => wrap switch
            {
                TextureWrapMethod.Mirror => 33648,
                TextureWrapMethod.Clamp or TextureWrapMethod.Border => 33071,
                _ => 10497,
            };

            public void WriteTo( Dictionary<string, object> root )
            {
                if ( mTextures.Count == 0 ) return;
                root["images"] = mImages;
                root["textures"] = mTextures;
                root["samplers"] = mSamplers;
            }
        }

        private byte[] EncodeImage( Bitmap source, bool keepAlpha, out string mime )
        {
            Bitmap work = source;
            bool dispose = false;
            int max = mOptions.MaxTextureSize;
            if ( max > 0 && ( source.Width > max || source.Height > max ) )
            {
                double k = ( double )max / Math.Max( source.Width, source.Height );
                int w = Math.Max( 1, ( int )Math.Round( source.Width * k ) );
                int h = Math.Max( 1, ( int )Math.Round( source.Height * k ) );
                work = new Bitmap( w, h, PixelFormat.Format32bppArgb );
                dispose = true;
                using ( var g = System.Drawing.Graphics.FromImage( work ) )
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.CompositingMode = CompositingMode.SourceCopy;
                    g.DrawImage( source, 0, 0, w, h );
                }
            }

            try
            {
                using ( var ms = new MemoryStream() )
                {
                    if ( keepAlpha )
                    {
                        work.Save( ms, ImageFormat.Png );
                        mime = "image/png";
                    }
                    else
                    {
                        var codec = ImageCodecInfo.GetImageEncoders().First( c => c.FormatID == ImageFormat.Jpeg.Guid );
                        using ( var prm = new EncoderParameters( 1 ) )
                        {
                            prm.Param[0] = new EncoderParameter( System.Drawing.Imaging.Encoder.Quality, ( long )Math.Max( 1, Math.Min( 100, mOptions.JpegQuality ) ) );
                            work.Save( ms, codec, prm );
                        }
                        mime = "image/jpeg";
                    }
                    return ms.ToArray();
                }
            }
            finally
            {
                if ( dispose ) work.Dispose();
            }
        }

        // ---------------------------------------------------------------- animações

        private sealed class ChannelData
        {
            public int Node;
            public string Path;
            public float[] Times;
            public float[] Values;
            public int Components;
        }

        private sealed class MaterialTrack
        {
            public string Material;
            public string KeyType;
            public int Components;
            public float[] Times;
            public float[] Values;
        }

        private Dictionary<string, object> BuildAnimation( GlbAnimationSource src, List<Node> gfdNodes, Dictionary<string, int> nodeByName,
                                                            HashSet<string> seen, HashSet<string> usedNames )
        {
            var anim = src.Animation;
            var channels = new List<ChannelData>();
            var materialTracks = new List<MaterialTrack>();

            foreach ( var controller in anim.Controllers ?? new List<AnimationController>() )
            {
                if ( controller.Layers == null ) continue;

                if ( controller.TargetKind == TargetKind.Node )
                {
                    if ( controller.TargetName == null || !nodeByName.TryGetValue( controller.TargetName, out int ni ) )
                        continue;
                    CollectNodeChannels( controller, ni, gfdNodes[ni], channels );
                }
                else if ( controller.TargetKind == TargetKind.Material )
                {
                    CollectMaterialTracks( controller, materialTracks );
                }
            }

            // glTF não aceita dois canais para o mesmo nó/propriedade na mesma animação
            var distinct = channels.GroupBy( c => c.Node + ":" + c.Path ).Select( g => g.First() ).ToList();
            if ( distinct.Count != channels.Count )
                mReport.Warnings.Add( $"Animação '{src.Name}' tem {channels.Count - distinct.Count} canais repetidos para o mesmo osso; mantive o primeiro de cada." );
            channels = distinct;

            if ( channels.Count == 0 && materialTracks.Count == 0 )
            {
                mReport.Warnings.Add( $"Animação '{src.Name}' não tem canais que eu consiga exportar ({Describe( anim, nodeByName )})." );
                return null;
            }

            if ( mOptions.RemoveDuplicateAnimations )
            {
                string sig = Signature( channels, materialTracks );
                if ( !seen.Add( sig ) )
                {
                    mReport.DuplicateAnimationsSkipped++;
                    mReport.Warnings.Add( $"Animação '{src.Name}' é idêntica a uma já exportada e foi ignorada." );
                    return null;
                }
            }

            string name = string.IsNullOrEmpty( src.Name ) ? "anim" : src.Name;
            string unique = name;
            for ( int n = 2; !usedNames.Add( unique ); n++ ) unique = name + "#" + n;

            var samplers = new List<object>();
            var chanList = new List<object>();
            float duration = 0f;
            foreach ( var c in channels )
            {
                int input = GetTimeAccessor( c.Times );
                int output = AddAccessor( FloatBytes( c.Values ), 5126, c.Times.Length, c.Components == 4 ? "VEC4" : "VEC3", null );
                samplers.Add( new Dictionary<string, object> { { "input", input }, { "output", output }, { "interpolation", "LINEAR" } } );
                chanList.Add( new Dictionary<string, object>
                {
                    { "sampler", samplers.Count - 1 },
                    { "target", new Dictionary<string, object> { { "node", c.Node }, { "path", c.Path } } },
                } );
                duration = Math.Max( duration, c.Times[c.Times.Length - 1] );
            }

            var result = new Dictionary<string, object>();
            result["name"] = unique;

            // faixas de material (scroll de UV, etc.) não existem no glTF: vão em extras
            var matExtras = new List<object>();
            foreach ( var t in materialTracks )
            {
                matExtras.Add( new Dictionary<string, object>
                {
                    { "material", t.Material }, { "keyType", t.KeyType }, { "components", t.Components },
                    { "times", t.Times }, { "values", t.Values },
                } );
                duration = Math.Max( duration, t.Times[t.Times.Length - 1] );
            }

            var extras = new Dictionary<string, object>();
            extras["duration"] = Math.Max( duration, anim.Duration );
            if ( anim.Speed.HasValue ) extras["speed"] = anim.Speed.Value;
            if ( matExtras.Count > 0 ) extras["gfdMaterialTracks"] = matExtras;
            result["extras"] = extras;

            if ( chanList.Count > 0 )
            {
                result["samplers"] = samplers;
                result["channels"] = chanList;
            }
            else
            {
                // glTF exige ao menos um canal; coloca um canal vazio estático no nó raiz
                float[] t = new float[] { 0f };
                int input = GetTimeAccessor( t );
                var rest = gfdNodes[0].Rotation;
                int output = AddAccessor( FloatBytes( new float[] { rest.X, rest.Y, rest.Z, rest.W } ), 5126, 1, "VEC4", null );
                result["samplers"] = new object[] { new Dictionary<string, object> { { "input", input }, { "output", output } } };
                result["channels"] = new object[] { new Dictionary<string, object> { { "sampler", 0 }, { "target", new Dictionary<string, object> { { "node", 0 }, { "path", "rotation" } } } } };
            }

            mReport.Animations.Add( new GlbExportedAnimation
            {
                Name = unique,
                Duration = Math.Max( duration, anim.Duration ),
                NodeChannels = channels.Count,
                MaterialTracks = materialTracks.Count,
            } );
            return result;
        }

        /// <summary>Resumo do que a animação contém, para explicar nos avisos por que nada foi exportado.</summary>
        private static string Describe( Animation anim, Dictionary<string, int> nodeByName )
        {
            var counts = new Dictionary<string, int>();
            foreach ( var c in anim.Controllers ?? new List<AnimationController>() )
            {
                string keyTypes = c.Layers == null ? "sem camadas" : string.Join( "+", c.Layers.Select( l => l.KeyType.ToString() ).Distinct() );
                string found = "";
                if ( c.TargetKind == TargetKind.Node )
                    found = ( c.TargetName != null && nodeByName.ContainsKey( c.TargetName ) ) ? ", osso existe" : ", osso NÃO existe no modelo";

                string k = c.TargetKind + " [" + keyTypes + "]" + found;
                int n;
                counts[k] = counts.TryGetValue( k, out n ) ? n + 1 : 1;
            }

            return counts.Count == 0 ? "sem controladores" : string.Join( "; ", counts.Select( kv => kv.Value + "x " + kv.Key ) );
        }

        private static void CollectNodeChannels( AnimationController controller, int nodeIdx, Node restNode, List<ChannelData> output )
        {
            var pos = new List<KeyValuePair<float, Vector3>>();
            var rot = new List<KeyValuePair<float, Quaternion>>();
            var scl = new List<KeyValuePair<float, Vector3>>();

            foreach ( var layer in controller.Layers )
            {
                if ( layer.Keys == null || !layer.HasPRSKeyFrames ) continue;
                foreach ( var key in layer.Keys )
                {
                    var prs = key as PRSKey;
                    if ( prs == null ) continue;
                    if ( prs.HasPosition ) pos.Add( new KeyValuePair<float, Vector3>( prs.Time, prs.Position * layer.PositionScale ) );
                    if ( prs.HasRotation ) rot.Add( new KeyValuePair<float, Quaternion>( prs.Time, prs.Rotation ) );
                    if ( prs.HasScale ) scl.Add( new KeyValuePair<float, Vector3>( prs.Time, prs.Scale * layer.ScaleScale ) );
                }
            }

            // rotação
            var rs = SortDedupe( rot );
            if ( rs.Count > 0 )
            {
                var times = new float[rs.Count];
                var vals = new float[rs.Count * 4];
                Quaternion prev = Quaternion.Identity;
                for ( int i = 0; i < rs.Count; i++ )
                {
                    var q = rs[i].Value;
                    float len = q.Length();
                    q = len > 1e-6f ? Quaternion.Normalize( q ) : Quaternion.Identity;
                    if ( i > 0 && Quaternion.Dot( prev, q ) < 0 ) q = new Quaternion( -q.X, -q.Y, -q.Z, -q.W ); // caminho curto
                    prev = q;
                    times[i] = rs[i].Key;
                    vals[i * 4] = Fin( q.X ); vals[i * 4 + 1] = Fin( q.Y ); vals[i * 4 + 2] = Fin( q.Z ); vals[i * 4 + 3] = Fin( q.W );
                }
                output.Add( new ChannelData { Node = nodeIdx, Path = "rotation", Times = times, Values = vals, Components = 4 } );
            }

            // posição (só se algum valor sair do repouso)
            var ps = SortDedupe( pos );
            if ( ps.Count > 0 && ps.Any( p => ( p.Value - restNode.Translation ).Length() > 1e-4f ) )
                output.Add( Vec3Channel( nodeIdx, "translation", ps ) );

            // escala (idem)
            var ss = SortDedupe( scl );
            if ( ss.Count > 0 && ss.Any( p => ( p.Value - restNode.Scale ).Length() > 1e-4f ) )
                output.Add( Vec3Channel( nodeIdx, "scale", ss ) );
        }

        private static ChannelData Vec3Channel( int nodeIdx, string path, List<KeyValuePair<float, Vector3>> keys )
        {
            var times = new float[keys.Count];
            var vals = new float[keys.Count * 3];
            for ( int i = 0; i < keys.Count; i++ )
            {
                times[i] = keys[i].Key;
                vals[i * 3] = Fin( keys[i].Value.X ); vals[i * 3 + 1] = Fin( keys[i].Value.Y ); vals[i * 3 + 2] = Fin( keys[i].Value.Z );
            }
            return new ChannelData { Node = nodeIdx, Path = path, Times = times, Values = vals, Components = 3 };
        }

        private static List<KeyValuePair<float, T>> SortDedupe<T>( List<KeyValuePair<float, T>> keys )
        {
            var sorted = keys.Select( ( k, i ) => new { k, i } ).OrderBy( x => x.k.Key ).ThenBy( x => x.i ).Select( x => x.k ).ToList();
            var result = new List<KeyValuePair<float, T>>();
            foreach ( var k in sorted )
            {
                if ( result.Count > 0 && result[result.Count - 1].Key == k.Key ) result[result.Count - 1] = k; // mesma hora: vale a última
                else result.Add( k );
            }
            return result;
        }

        private static void CollectMaterialTracks( AnimationController controller, List<MaterialTrack> output )
        {
            foreach ( var layer in controller.Layers )
            {
                if ( layer.Keys == null || layer.Keys.Count == 0 ) continue;

                int comps;
                var first = layer.Keys[0];
                if ( first is Vector3Key ) comps = 3;
                else if ( first is SingleKey ) comps = 1;
                else if ( first is Single5Key ) comps = 5;
                else continue;

                var ordered = layer.Keys.OrderBy( k => k.Time ).ToList();
                var times = new float[ordered.Count];
                var vals = new float[ordered.Count * comps];
                for ( int i = 0; i < ordered.Count; i++ )
                {
                    times[i] = ordered[i].Time;
                    if ( ordered[i] is Vector3Key v )
                    {
                        vals[i * 3] = Fin( v.Value.X ); vals[i * 3 + 1] = Fin( v.Value.Y ); vals[i * 3 + 2] = Fin( v.Value.Z );
                    }
                    else if ( ordered[i] is SingleKey s ) vals[i] = Fin( s.Value );
                    else if ( ordered[i] is Single5Key f )
                    {
                        vals[i * 5] = Fin( f.Field00 ); vals[i * 5 + 1] = Fin( f.Field04 ); vals[i * 5 + 2] = Fin( f.Field08 );
                        vals[i * 5 + 3] = Fin( f.Field0C ); vals[i * 5 + 4] = Fin( f.Field10 );
                    }
                }

                output.Add( new MaterialTrack { Material = controller.TargetName, KeyType = layer.KeyType.ToString(), Components = comps, Times = times, Values = vals } );
            }
        }

        private static string Signature( List<ChannelData> channels, List<MaterialTrack> tracks )
        {
            using ( var sha = SHA256.Create() )
            using ( var ms = new MemoryStream() )
            using ( var w = new BinaryWriter( ms ) )
            {
                foreach ( var c in channels.OrderBy( x => x.Node ).ThenBy( x => x.Path, StringComparer.Ordinal ) )
                {
                    w.Write( c.Node ); w.Write( c.Path );
                    foreach ( var f in c.Times ) w.Write( f );
                    foreach ( var f in c.Values ) w.Write( f );
                }
                foreach ( var t in tracks )
                {
                    w.Write( t.Material ?? "" ); w.Write( t.KeyType );
                    foreach ( var f in t.Times ) w.Write( f );
                    foreach ( var f in t.Values ) w.Write( f );
                }
                w.Flush();
                return Convert.ToBase64String( sha.ComputeHash( ms.ToArray() ) );
            }
        }

        private int GetTimeAccessor( float[] times )
        {
            var bytes = FloatBytes( times );
            string key = Convert.ToBase64String( bytes );
            if ( mTimeAccessorCache.TryGetValue( key, out int idx ) ) return idx;
            idx = AddAccessor( bytes, 5126, times.Length, "SCALAR", null, new float[] { times[0] }, new float[] { times[times.Length - 1] } );
            mTimeAccessorCache[key] = idx;
            return idx;
        }

        // ---------------------------------------------------------------- baixo nível

        private static float Fin( float f ) => float.IsFinite( f ) ? f : 0f;

        private static long Align4( long n ) => ( n + 3 ) & ~3L;

        private void PadBin()
        {
            while ( mBin.Length % 4 != 0 ) mBin.WriteByte( 0 );
        }

        private int AddBufferView( byte[] data, int? target )
        {
            PadBin();
            var view = new Dictionary<string, object>
            {
                { "buffer", 0 },
                { "byteOffset", ( int )mBin.Length },
                { "byteLength", data.Length },
            };
            if ( target.HasValue ) view["target"] = target.Value;
            mBin.Write( data, 0, data.Length );
            mBufferViews.Add( view );
            return mBufferViews.Count - 1;
        }

        private int AddAccessor( byte[] data, int componentType, int count, string type, int? target, float[] min = null, float[] max = null )
        {
            int view = AddBufferView( data, target );
            var acc = new Dictionary<string, object>
            {
                { "bufferView", view },
                { "componentType", componentType },
                { "count", count },
                { "type", type },
            };
            if ( min != null ) acc["min"] = min;
            if ( max != null ) acc["max"] = max;
            mAccessors.Add( acc );
            return mAccessors.Count - 1;
        }

        private static byte[] FloatBytes( float[] f )
        {
            var b = new byte[f.Length * 4];
            Buffer.BlockCopy( f, 0, b, 0, b.Length );
            return b;
        }

        private static byte[] UShortBytes( ushort[] u )
        {
            var b = new byte[u.Length * 2];
            Buffer.BlockCopy( u, 0, b, 0, b.Length );
            return b;
        }

        private static byte[] PackGlb( byte[] json, byte[] bin )
        {
            int jsonPad = ( int )Align4( json.Length ) - json.Length;
            int binPad = ( int )Align4( bin.Length ) - bin.Length;
            int total = 12 + 8 + json.Length + jsonPad + 8 + bin.Length + binPad;

            using ( var ms = new MemoryStream( total ) )
            using ( var w = new BinaryWriter( ms ) )
            {
                w.Write( 0x46546C67u ); w.Write( 2u ); w.Write( ( uint )total );
                w.Write( ( uint )( json.Length + jsonPad ) ); w.Write( 0x4E4F534Au ); w.Write( json );
                for ( int i = 0; i < jsonPad; i++ ) w.Write( ( byte )0x20 );
                w.Write( ( uint )( bin.Length + binPad ) ); w.Write( 0x004E4942u ); w.Write( bin );
                for ( int i = 0; i < binPad; i++ ) w.Write( ( byte )0 );
                w.Flush();
                return ms.ToArray();
            }
        }
    }
}
