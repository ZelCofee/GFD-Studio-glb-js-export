using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using GFDLibrary;
using GFDLibrary.Animations;
using GFDLibrary.Conversion;
using GFDStudio.FormatModules;

namespace GFDStudio.IO
{
    public class GlbBatchResult
    {
        public int Exported { get; set; }
        public int Failed { get; set; }
        public string LogPath { get; set; }
        public string ManifestPath { get; set; }
    }

    /// <summary>
    /// Exporta modelos (.gmd/.gfs) para .glb, juntando animações embutidas, .gap vizinhos e pacotes selecionados.
    /// Também gera manifest.json e export_log.txt na pasta de saída.
    /// </summary>
    public static class GlbBatchExporter
    {
        /// <param name="modelPaths">modelos a exportar</param>
        /// <param name="rootDirectory">se informado, a estrutura de subpastas relativa a ele é mantida na saída</param>
        /// <param name="outputDirectory">pasta de saída</param>
        /// <param name="useAllGapsWhenNoNameMatch">se nenhum .gap começa com o nome do modelo, usa todos os .gap da pasta</param>
        /// <param name="additionalAnimationPackPaths">arquivos .gap adicionais combinados com cada modelo</param>
        public static GlbBatchResult Run( IEnumerable<string> modelPaths, string rootDirectory, string outputDirectory,
                                          GlbExportOptions options, bool useAllGapsWhenNoNameMatch, Action<string> progress = null,
                                          IEnumerable<string> additionalAnimationPackPaths = null )
        {
            Directory.CreateDirectory( outputDirectory );
            var log = new List<string>();
            var manifest = new List<object>();
            var result = new GlbBatchResult();
            var gapCache = new Dictionary<string, AnimationPack>( StringComparer.OrdinalIgnoreCase );
            var additionalGapPaths = ( additionalAnimationPackPaths ?? Enumerable.Empty<string>() )
                .Distinct( StringComparer.OrdinalIgnoreCase )
                .ToList();

            var paths = modelPaths.ToList();
            for ( int i = 0; i < paths.Count; i++ )
            {
                var path = paths[i];
                string baseName = Path.GetFileNameWithoutExtension( path );
                progress?.Invoke( $"({i + 1}/{paths.Count}) {baseName}" );

                try
                {
                    var pack = ModuleImportUtilities.ImportFile<ModelPack>( path );
                    if ( pack == null || pack.Model == null )
                        throw new InvalidOperationException( "arquivo sem modelo" );

                    if ( pack.Version >= 0x2000000 )
                        CollectModelParts.CollectDisconnectedModelPartsForModelPack( pack, path );

                    var sources = new List<GlbAnimationSource>();
                    var usedGaps = new List<string>();

                    // animações embutidas no próprio modelo
                    AddAnimations( sources, pack.AnimationPack, baseName, options );

                    // .gap na mesma pasta e arquivos selecionados manualmente
                    var gapPaths = FindGaps( path, baseName, useAllGapsWhenNoNameMatch )
                        .Concat( additionalGapPaths )
                        .Distinct( StringComparer.OrdinalIgnoreCase );
                    foreach ( var gapPath in gapPaths )
                    {
                        try
                        {
                            AnimationPack gap;
                            bool explicitlySelected = additionalGapPaths.Contains( gapPath, StringComparer.OrdinalIgnoreCase );
                            if ( explicitlySelected )
                                gap = ModuleImportUtilities.ImportFile<AnimationPack>( gapPath );
                            else if ( !gapCache.TryGetValue( gapPath, out gap ) )
                                gapCache[gapPath] = gap = ModuleImportUtilities.ImportFile<AnimationPack>( gapPath );

                            if ( gap == null ) continue;
                            gap.FixTargetIds( pack.Model );
                            AddAnimations( sources, gap, Path.GetFileNameWithoutExtension( gapPath ), options );
                            usedGaps.Add( Path.GetFileName( gapPath ) );
                        }
                        catch ( Exception ex )
                        {
                            log.Add( $"[AVISO] {baseName}: não consegui ler {Path.GetFileName( gapPath )}: {ex.Message}" );
                        }
                    }

                    string relative = rootDirectory != null ? Path.GetRelativePath( rootDirectory, path ) : Path.GetFileName( path );
                    string outFile = Path.Combine( outputDirectory, Path.ChangeExtension( relative, ".glb" ) );
                    Directory.CreateDirectory( Path.GetDirectoryName( outFile ) );

                    var report = GlbExporter.Export( pack, sources, outFile, options );

                    string jsRelative = null;
                    if ( options.WriteJsModule )
                    {
                        string jsFile = Path.ChangeExtension( outFile, ".js" );
                        GlbExporter.WriteJsModule( outFile, baseName, jsFile );
                        jsRelative = Path.ChangeExtension( relative, ".js" ).Replace( '\\', '/' );
                        if ( !options.KeepGlb ) File.Delete( outFile );
                    }

                    log.Add( $"[OK] {relative}{( jsRelative != null ? " (+ .js)" : "" )}: {report.MeshCount} malhas, {report.JointCount} ossos, {report.TextureCount} imagens, " +
                             $"{report.Animations.Count} animações (gap: {( usedGaps.Count == 0 ? "nenhum" : string.Join( ", ", usedGaps ) )})" );
                    foreach ( var w in report.Warnings ) log.Add( $"      aviso: {w}" );
                    if ( report.Animations.Count == 0 ) log.Add( "      aviso: nenhuma animação foi exportada para este modelo." );

                    manifest.Add( new Dictionary<string, object>
                    {
                        { "name", baseName },
                        { "file", options.KeepGlb || !options.WriteJsModule ? Path.ChangeExtension( relative, ".glb" ).Replace( '\\', '/' ) : null },
                        { "js", jsRelative },
                        { "animations", report.Animations.Select( a => new Dictionary<string, object>
                            { { "name", a.Name }, { "duration", a.Duration }, { "nodeChannels", a.NodeChannels }, { "materialTracks", a.MaterialTracks } } ).ToList() },
                    } );
                    result.Exported++;
                }
                catch ( Exception ex )
                {
                    result.Failed++;
                    log.Add( $"[ERRO] {baseName}: {ex.Message}" );
                }
            }

            result.ManifestPath = Path.Combine( outputDirectory, "manifest.json" );
            File.WriteAllText( result.ManifestPath, JsonSerializer.Serialize( manifest, new JsonSerializerOptions { WriteIndented = true } ) );
            result.LogPath = Path.Combine( outputDirectory, "export_log.txt" );
            File.WriteAllLines( result.LogPath, log );
            return result;
        }

        private static void AddAnimations( List<GlbAnimationSource> sources, AnimationPack pack, string prefix, GlbExportOptions options )
        {
            if ( pack == null ) return;

            if ( pack.Animations != null )
                for ( int i = 0; i < pack.Animations.Count; i++ )
                    sources.Add( new GlbAnimationSource { Name = $"{prefix}|{i}", Animation = pack.Animations[i] } );

            if ( options != null && options.IncludeBlendAnimations && pack.BlendAnimations != null )
                for ( int i = 0; i < pack.BlendAnimations.Count; i++ )
                    sources.Add( new GlbAnimationSource { Name = $"{prefix}|blend{i}", Animation = pack.BlendAnimations[i] } );
        }

        private static IEnumerable<string> FindGaps( string modelPath, string baseName, bool useAllWhenNoNameMatch )
        {
            var dir = Path.GetDirectoryName( modelPath );
            var all = Directory.EnumerateFiles( dir, "*.gap", SearchOption.TopDirectoryOnly ).OrderBy( x => x, StringComparer.OrdinalIgnoreCase ).ToList();
            var named = all.Where( x => Path.GetFileName( x ).StartsWith( baseName, StringComparison.OrdinalIgnoreCase ) ).ToList();
            if ( named.Count > 0 || !useAllWhenNoNameMatch ) return named;
            return all;
        }
    }
}
