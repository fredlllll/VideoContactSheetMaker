using System;
using System.Collections.Generic;
using System.IO;

namespace VideoContactSheetMaker {
	class ConsoleProgram {
		readonly List<InputFile> IncludeFolders = new List<InputFile>();
		bool Recursive;
		string OutputFolder;
		IProfile Profile = new DefaultProfile3();

		ContactSheetMaker cs;

		public int Run(CommandLineOptions options) {
			try {
				ApplyOptions(options);
				if (IncludeFolders.Count == 0) {
					Console.WriteLine(Properties.Resources.MissingInputFileFolder);
					return 1;
				}
				EnsureFFFilesExist();
				Console.WriteLine(Environment.NewLine + Environment.NewLine);
				DoWork();
			}
			catch (ParseException ex) {
				CommandLineHelp.PrintHelp();
				Console.WriteLine();
				Console.WriteLine(string.Format(Properties.Resources.InvalidArgument, ex.Message));
				return 1;
			}
			catch (Exception ex) {
				Console.WriteLine();
				ConsoleHelpers.WriteException(ex);
				return 1;
			}
			return 0;
		}

		void DoWork() {
			cs = new ContactSheetMaker(Profile, IncludeFolders, Recursive, OutputFolder);
			cs.CreateThumbnails();
		}

		void ApplyOptions(CommandLineOptions options) {
			Recursive = options.Recursive;

			if (!string.IsNullOrEmpty(options.Profile)) {
				IProfile profile = null;
				var profilePath = Path.GetFullPath(options.Profile);
				if (File.Exists(profilePath)) {
					try {
						var x = new System.Xml.Serialization.XmlSerializer(typeof(SerializableProfile));
						using (var fs = File.OpenRead(profilePath))
							profile = (SerializableProfile)x.Deserialize(fs);
					}
					catch (Exception e) {
						Console.WriteLine(e);
						throw new ParseException(Properties.Resources.TheProfilePathIsInvalid);
					}
				}
				else {
					if (options.Profile.Equals("default1", StringComparison.OrdinalIgnoreCase))
						profile = new DefaultProfile1();
					else if (options.Profile.Equals("default2", StringComparison.OrdinalIgnoreCase))
						profile = new DefaultProfile2();
					else if (options.Profile.Equals("default3", StringComparison.OrdinalIgnoreCase))
						profile = new DefaultProfile3();
					else
						throw new ParseException(Properties.Resources.TheProfilePathIsInvalid);
				}
				Profile = profile ?? new DefaultProfile1();
			}

			if (!string.IsNullOrEmpty(options.OutputFolder)) {
				OutputFolder = Path.GetFullPath(options.OutputFolder);
				if (!Directory.Exists(OutputFolder))
					Directory.CreateDirectory(OutputFolder);
			}

			if (options.Includes != null) {
				foreach (var include in options.Includes) {
					//is it an URL?
					if (Uri.TryCreate(include, UriKind.Absolute, out var uri) && !uri.IsFile) {
						IncludeFolders.Add(new InputFile(include, InputFileType.Url));
					}
					else {
						var path = Path.GetFullPath(include);
						var isDir = Directory.Exists(path);
						if (!isDir && !File.Exists(path)) {
							throw new ParseException(string.Format(Properties.Resources.ThePathDoesNotExist, path));
						}
						IncludeFolders.Add(new InputFile(path, isDir ? InputFileType.Directory : InputFileType.File));
					}
				}
			}
		}

		static void EnsureFFFilesExist() {
			if (string.IsNullOrEmpty(Utils.FfprobePath) || !File.Exists(Utils.FfprobePath)) {
				throw new ParseException(string.Format(Properties.Resources.MissingFile, Utils.FFprobeExecutableName));
			}
			if (string.IsNullOrEmpty(Utils.FfmpegPath) || !File.Exists(Utils.FfmpegPath)) {
				throw new ParseException(string.Format(Properties.Resources.MissingFile, Utils.FFmpegExecutableName));
			}
		}
	}
}
