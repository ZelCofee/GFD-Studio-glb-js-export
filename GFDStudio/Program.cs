using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using GFDLibrary;
using GFDLibrary.Conversion.AssimpNet.Utilities;
using GFDStudio.GUI.Forms;
using GFDStudio.IO;

namespace GFDStudio
{
    internal static class Program
    {
        public static Assembly Assembly { get; } = Assembly.GetExecutingAssembly();
        public static AssemblyName AssemblyName { get; } = Assembly.GetName();
        public static string Name { get; } = "GFD Studio";
        public static Version Version { get; } = AssemblyName.Version;

        public static bool DarkMode { get; set; } = true;

        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        private static void Main( string[] args )
        {
            if (args.Length == 4 && args[0] == "--velvet-room-import-worker")
            {
                Environment.ExitCode = VelvetRoomSceneAssetWorker.Run(args[1], args[2], args[3]);
                return;
            }

            AppDiagnostics.SetStage("Application startup");
            AppDiagnostics.Write("STARTUP", $"Executable={Environment.ProcessPath}; BaseDirectory={AppContext.BaseDirectory}; Version={Version}.");
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) =>
            {
                AppDiagnostics.LogUnhandled("Windows Forms UI thread", e.Exception);
                MessageBox.Show($"O GFD Studio encontrou um erro inesperado.\n\nLog: {AppDiagnostics.LogPath}\n\n{e.Exception.Message}",
                    "GFD Studio", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                AppDiagnostics.LogUnhandled("AppDomain", e.ExceptionObject as Exception);
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                AppDiagnostics.LogUnhandled("Background task", e.Exception);
                e.SetObserved();
            };
#if WINDOWS && DEBUG
            AllocConsole();
#endif
            Logger.Log += ( s, e ) =>
            {
                var fmt = $"{DateTime.Now} {e.Severity} {e.Message}\n";
#if WINDOWS && DEBUG
                Console.WriteLine( fmt );
#endif
                try
                {
                    File.AppendAllTextAsync( "GFDStudio.log", fmt );
                }
                catch ( Exception )
                {
                    // C'est la vie
                }
            };

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault( false );

            //var scene = AssimpHelper.ImportScene( @"C:\Users\cweer\Downloads\c_0006_001_F.FBX" );
            ////var originalModel = Resource.Load<ModelPack>( @"C:\Users\cweer\Downloads\c_0006_001_F.GFS" );
            //ModelPack originalModel = null;
            //using ( var form = new ModelConversionOptionsDialog(scene, originalModel ) )
            //{
            //    Application.Run( form );
            //}

            AppDiagnostics.SetStage("Creating main window");
            using ( var mainForm = new MainForm() )
            {
                AppDiagnostics.SetStage("Main window created");
                if ( args.Length > 0 && File.Exists( args[0] ) )
                    mainForm.OpenFile( args[0] );

                AppDiagnostics.SetStage("Main message loop");
                Application.Run( mainForm );
            }
        }

#if WINDOWS
        [DllImport( "kernel32.dll", SetLastError = true )]
        [return: MarshalAs( UnmanagedType.Bool )]
        static extern bool AllocConsole();
#endif
    }
}
