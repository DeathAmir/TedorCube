// ClassicalSharp copyright 2014-2016 UnknownShadow200 | Licensed under MIT
using System;
using System.IO;
using System.Windows.Forms;
using ClassicalSharp;

namespace Launcher {
	internal static class Program {
		public const string AppName = "TedorBox Launcher 0.99.6";
		public static string AppDirectory;
		public static bool ShowingErrorDialog = false;
		[STAThread]
		static void Main(string[] args) {
			AppDirectory = AppDomain.CurrentDomain.BaseDirectory;
			if (!CheckFilesExist()) return;
			RunLauncher();
		}
		static bool CheckFilesExist() {
			string path = Path.Combine(AppDirectory, "TedorBox.exe");
			if (!File.Exists(path)) {
				path = Path.Combine(AppDirectory, "ClassicalSharp.exe");
				if (!File.Exists(path)) {
					MessageBox.Show("TedorBox.exe needs to be in the same folder as the launcher.", "Missing file");
					return false;
				}
			}
			path = Path.Combine(AppDirectory, "OpenTK.dll");
			if (!File.Exists(path)) {
				MessageBox.Show("OpenTK.dll needs to be in the same folder as the launcher.", "Missing file");
				return false;
			}
			return true;
		}
		static void RunLauncher() {
			string logPath = Path.Combine(AppDirectory, "launcher.log");
			AppDomain.CurrentDomain.UnhandledException += UnhandledExceptionHandler;
			ErrorHandler2.InstallHandler(logPath);
			OpenTK.Configuration.SkipPerfCountersHack();
			LauncherWindow window = new LauncherWindow();
			window.Run();
		}
		static void UnhandledExceptionHandler(object sender, UnhandledExceptionEventArgs e) { ShowingErrorDialog = true; }
	}
}
