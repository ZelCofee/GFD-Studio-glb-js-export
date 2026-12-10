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
            int skinIndex = -1;
            var skins = new List<object>();
            if ( model.Bones != null && model.Bones.Count > 0 )
            {
                var ibm = new float[model.Bones.Count * 16];
                for ( int b = 0; b < model.Bones.Count; b++ )
                {
                    var boneNode = gfdNodes[model.Bones[b].NodeIndex];
                    jointNodes.Add( model.Bones[b].NodeIndex );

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
                    for ( int k = 0; k < 16; k++ ) ibm[b * 16 + k] = Fin( m[k] );
                }

                int ibmAccessor = AddAccessor( FloatBytes( ibm ), 5126, model.Bones.Count, "MAT4", null );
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
                    var primitive = BuildPrimitive( model, gfdNodes, node, mesh, skinned, matIdx );
                    gltfMeshes.Add( new Dictionary<string, object>
                    {
                        { "name", ( node.Name ?? "node" ) + "_" + meshNo },
                        { "primitives", new object[] { primitive } },
                    } );

                    var meshNode = new Dictionary<string, object>
                    {
                        { "name", ( node.Name ?? "node" ) + "_mesh" + meshNo },
                        { "mesh", gltfMeshes.Count - 1 },
                    };
                    if ( skinned ) meshNode["skin"] = skinIndex;
                    gltfNodes.Add( meshNode );
                    childLists[n].Add( gltfNodes.Count - 1 );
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

        private Dictionary<string, object> BuildPrimitive( Model model, List<Node> gfdNodes, Node node, Mesh mesh, bool skinned, int materialIndex )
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

            for ( int ch = 0; ch < 2; ch++ )
            {
                var uv = mesh.TexCoordChannels[ch];
                if ( uv == null || uv.Length != count ) continue;
                var f = new float[count * 2];
                for ( int i = 0; i < count; i++ )
                {
                    f[i * 2] = Fin( uv[i].X );
                    f[i * 2 + 1] = Fin( mOptions.FlipV ? 1f - uv[i].Y : uv[i].Y );
                }
                attrs["TEXCOORD_" + ch] = AddAccessor( FloatBytes( f ), 5126, count, "VEC2", 34962 );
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
                        joints[i * 4 + j] = vw.Indices[j];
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
            d["doubleSided"] = true;

            bool opaque = material.DrawMethod == MaterialDrawMethod.Opaque;
            d["alphaMode"] = opaque ? "OPAQUE" : "BLEND";

            var pbr = new Dictionary<string, object>();
            pbr["metallicFactor"] = 0f;
            pbr["roughnessFactor"] = 1f;

            int diffuse = tex.Add( material.DiffuseMap, !opaque );
            if ( diffuse >= 0 )
            {
                pbr["baseColorTexture"] = new Dictionary<string, object> { { "index", diffuse } };
                pbr["baseColorFactor"] = new float[] { 1f, 1f, 1f, 1f };
            }
            else
            {
                var c = material.LegacyParameters != null ? material.LegacyParameters.DiffuseColor : new Vector4( 0.8f, 0.8f, 0.8f, 1f );
                pbr["baseColorFactor"] = new float[] { Fin( c.X ), Fin( c.Y ), Fin( c.Z ), opaque ? 1f : Fin( c.W ) };
            }
            d["pbrMetallicRoughness"] = pbr;

            // Todos os mapas do material vão em extras (o glTF só tem lugar para alguns),
            // incluindo o mapa de destaque/brilho e as informações de blend do jogo.
            var maps = new Dictionary<string, object>();
            AddMap( maps, "diffuse", material.DiffuseMap, tex, !opaque );
            AddMap( maps, "normal", material.NormalMap, tex, false );
            AddMap( maps, "specular", material.SpecularMap, tex, false );
            AddMap( maps, "reflection", material.ReflectionMap, tex, false );
            AddMap( maps, "highlight", material.HighlightMap, tex, true );
            AddMap( maps, "glow", material.GlowMap, tex, true );
            AddMap( maps, "night", material.NightMap, tex, false );
            AddMap( maps, "detail", material.DetailMap, tex, false );
            AddMap( maps, "shadow", material.ShadowMap, tex, false );
            AddMap( maps, "map10", material.TextureMap10, tex, false );

            var gfd = new Dictionary<string, object>();
            gfd["drawMethod"] = material.DrawMethod.ToString();
            gfd["alphaClip"] = ( int )material.AlphaClip;
            gfd["alphaClipMode"] = material.AlphaClipMode.ToString();
            gfd["highlightMapBlendMode"] = material.HighlightMapBlendMode.ToString();
            gfd["flags"] = material.Flags.ToString();
            gfd["hasUVAnimation"] = material.Flags.HasFlag( MaterialFlags.HasUVAnimation );
            gfd["maps"] = maps;
            d["extras"] = new Dictionary<string, object> { { "gfd", gfd } };
            return d;
        }

        private static void AddMap( Dictionary<string, object> maps, string key, TextureMap map, TextureBuilder tex, bool needsAlpha )
        {
            if ( map == null || string.IsNullOrEmpty( map.Name ) ) return;
            int idx = tex.Add( map, needsAlpha );
            maps[key] = new Dictionary<string, object> { { "name", map.Name }, { "texture", idx } };
        }

        /// <summary>Converte as texturas do ModelPack em imagens do glTF, sem repetir imagens.</summary>
        private sealed class TextureBuilder
        {
            private readonly GlbExporter mOwner;
            private readonly ModelPack mPack;
            private readonly List<object> mImages = new List<object>();
            private readonly List<object> mTextures = new List<object>();
            private readonly Dictionary<string, int> mTextureByKey = new Dictionary<string, int>( StringComparer.OrdinalIgnoreCase );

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
                string key = map.Name + ( alpha ? "|alpha" : "|opaque" );
                if ( mTextureByKey.TryGetValue( key, out int existing ) ) return existing;

                if ( !mPack.Textures.TryGetTexture( map.Name, out var texture ) || texture.Data == null || texture.Data.Length == 0 )
                {
                    mOwner.mReport.Warnings.Add( $"Textura '{map.Name}' não está no arquivo (provavelmente externa)." );
                    mTextureByKey[key] = -1;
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
                    mTextureByKey[key] = -1;
                    return -1;
                }

                int view = mOwner.AddBufferView( bytes, null );
                mImages.Add( new Dictionary<string, object>
                {
                    { "name", Path.GetFileNameWithoutExtension( map.Name ) },
                    { "mimeType", mime },
                    { "bufferView", view },
                } );
                mTextures.Add( new Dictionary<string, object> { { "sampler", 0 }, { "source", mImages.Count - 1 } } );
                mTextureByKey[key] = mTextures.Count - 1;
                return mTextures.Count - 1;
            }

            public void WriteTo( Dictionary<string, object> root )
            {
                if ( mTextures.Count == 0 ) return;
                root["images"] = mImages;
                root["textures"] = mTextures;
                root["samplers"] = new object[]
                {
                    new Dictionary<string, object> { { "magFilter", 9729 }, { "minFilter", 9987 }, { "wrapS", 10497 }, { "wrapT", 10497 } },
                };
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
