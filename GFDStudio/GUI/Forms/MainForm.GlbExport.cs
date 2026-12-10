using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using GFDLibrary.Conversion;
using GFDStudio.IO;
using Ookii.Dialogs.Wpf;

namespace GFDStudio.GUI.Forms
{
    public partial class MainForm
    {
        private ToolStripMenuItem GlbExportFilesToolStripMenuItem;
        private ToolStripMenuItem GlbExportMultipleAnimationsToolStripMenuItem;
        private ToolStripMenuItem GlbExportDirectoryToolStripMenuItem;

        /// <summary>Cria os itens de exportação no menu Tools. Chamado uma vez pelo construtor do MainForm.</summary>
        private void InitializeGlbExportMenu()
        {
            GlbExportFilesToolStripMenuItem = new ToolStripMenuItem
            {
                AutoSize = false,
                Name = "GlbExportFilesToolStripMenuItem",
                Size = new System.Drawing.Size( 421, 26 ),
                Text = "Export Models + Animations to GLB (select files)",
            };
            GlbExportFilesToolStripMenuItem.Click += GlbExportFilesToolStripMenuItem_Click;

            GlbExportMultipleAnimationsToolStripMenuItem = new ToolStripMenuItem
            {
                AutoSize = false,
                Name = "GlbExportMultipleAnimationsToolStripMenuItem",
                Size = new System.Drawing.Size( 421, 26 ),
                Text = "Export Model + Multiple Animation Packs to GLB/JS",
            };
            GlbExportMultipleAnimationsToolStripMenuItem.Click += GlbExportMultipleAnimationsToolStripMenuItem_Click;

            GlbExportDirectoryToolStripMenuItem = new ToolStripMenuItem
            {
                AutoSize = false,
                Name = "GlbExportDirectoryToolStripMenuItem",
                Size = new System.Drawing.Size( 421, 26 ),
                Text = "Mass Export Models + Animations to GLB (directory)",
            };
            GlbExportDirectoryToolStripMenuItem.Click += GlbExportDirectoryToolStripMenuItem_Click;

            toolsToolStripMenuItem.DropDownItems.Add( GlbExportFilesToolStripMenuItem );
            toolsToolStripMenuItem.DropDownItems.Add( GlbExportMultipleAnimationsToolStripMenuItem );
            toolsToolStripMenuItem.DropDownItems.Add( GlbExportDirectoryToolStripMenuItem );
        }

        private void GlbExportFilesToolStripMenuItem_Click( object sender, EventArgs e )
        {
            string[] files;
            using ( var dialog = new OpenFileDialog() )
            {
                dialog.Title = "Selecione os modelos (.gmd / .gfs)";
                dialog.Filter = "Modelos GFD (*.gmd;*.gfs)|*.gmd;*.gfs";
                dialog.Multiselect = true;
                if ( dialog.ShowDialog() != DialogResult.OK ) return;
                files = dialog.FileNames;
            }

            var output = AskDirectory( "Selecione a pasta onde os .glb serão salvos." );
            if ( output == null ) return;

            RunGlbExport( files, null, output );
        }

        private void GlbExportMultipleAnimationsToolStripMenuItem_Click( object sender, EventArgs e )
        {
            string modelPath;
            using ( var dialog = new OpenFileDialog() )
            {
                dialog.Title = "Selecione um modelo (.gmd / .gfs)";
                dialog.Filter = "Modelos GFD (*.gmd;*.gfs)|*.gmd;*.gfs";
                if ( dialog.ShowDialog() != DialogResult.OK ) return;
                modelPath = dialog.FileName;
            }

            string[] animationPackPaths;
            using ( var dialog = new OpenFileDialog() )
            {
                dialog.Title = "Selecione uma ou mais animações (.gap)";
                dialog.Filter = "Pacotes de animação (*.gap)|*.gap";
                dialog.Multiselect = true;
                if ( dialog.ShowDialog() != DialogResult.OK ) return;
                animationPackPaths = dialog.FileNames;
            }

            var output = AskDirectory( "Selecione a pasta onde os .glb e .js serão salvos." );
            if ( output == null ) return;

            RunGlbExport( new[] { modelPath }, null, output, animationPackPaths );
        }

        private void GlbExportDirectoryToolStripMenuItem_Click( object sender, EventArgs e )
        {
            var input = AskDirectory( "Selecione a pasta com os modelos (.gmd / .gfs). As subpastas também serão lidas." );
            if ( input == null ) return;

            var output = AskDirectory( "Selecione a pasta onde os .glb serão salvos." );
            if ( output == null ) return;

            var files = Directory.EnumerateFiles( input, "*.*", SearchOption.AllDirectories )
                                 .Where( x => x.EndsWith( ".gmd", StringComparison.OrdinalIgnoreCase ) || x.EndsWith( ".gfs", StringComparison.OrdinalIgnoreCase ) )
                                 .ToList();
            if ( files.Count == 0 )
            {
                MessageBox.Show( "Nenhum .gmd ou .gfs encontrado nessa pasta." );
                return;
            }

            RunGlbExport( files, input, output );
        }

        private static string AskDirectory( string description )
        {
            var dialog = new VistaFolderBrowserDialog { Description = description };
            return dialog.ShowDialog() == true ? dialog.SelectedPath : null;
        }

        private void RunGlbExport( System.Collections.Generic.IEnumerable<string> files, string rootDirectory, string outputDirectory,
                                   System.Collections.Generic.IEnumerable<string> additionalAnimationPackPaths = null )
        {
            // 1024 px por lado deixa cada persona leve para o app; use 0 para manter o tamanho original.
            var options = new GlbExportOptions { MaxTextureSize = 1024, IncludeBlendAnimations = true, WriteJsModule = true, KeepGlb = true };
            var oldTitle = Text;
            var oldCursor = Cursor.Current;
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                var result = GlbBatchExporter.Run( files, rootDirectory, outputDirectory, options, useAllGapsWhenNoNameMatch: true,
                                                   progress: text => { Text = oldTitle + " - exportando " + text; Application.DoEvents(); },
                                                   additionalAnimationPackPaths: additionalAnimationPackPaths );
                MessageBox.Show( $"Exportados (.glb + .js): {result.Exported}\nCom erro: {result.Failed}\n\nVeja os detalhes em:\n{result.LogPath}\n\nLista para o app:\n{result.ManifestPath}",
                                 "Exportar para GLB" );
            }
            catch ( Exception ex )
            {
                MessageBox.Show( "Falha ao exportar: " + ex.Message, "Exportar para GLB" );
            }
            finally
            {
                Cursor.Current = oldCursor;
                Text = oldTitle;
            }
        }
    }
}
