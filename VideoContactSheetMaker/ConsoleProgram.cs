using System;
using System.Collections.Generic;
using System.IO;

namespace VideoContactSheetMaker {
	class ConsoleProgram {
		readonly List<InputFile> IncludeFolders = new List<InputFile>();
		bool Recursive;
		string OutputFolder;
		int SheetWidth = 1920;
		int SheetHeight = 1080;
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
			cs = new ContactSheetMaker(Profile, IncludeFolders, Recursive, OutputFolder, SheetWidth, SheetHeight);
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

			if (options.Columns.HasValue) {
				if (options.Columns.Value <= 0)
					throw new ParseException("Columns must be greater than 0.");
				Profile.Columns = options.Columns.Value;
			}

			if (options.Rows.HasValue) {
				if (options.Rows.Value <= 0)
					throw new ParseException("Rows must be greater than 0.");
				Profile.Rows = options.Rows.Value;
			}

			CalculateSheetLayout(options.SheetWidth, options.SheetHeight);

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

		void CalculateSheetLayout(int? requestedWidth, int? requestedHeight) {
			if (Profile.Columns <= 0)
				throw new ParseException("Columns must be greater than 0.");
			if (Profile.Rows <= 0)
				throw new ParseException("Rows must be greater than 0.");
			if (Profile.ThumbnailWidth <= 0 || Profile.ThumbnailHeight <= 0)
				throw new ParseException("Thumbnail dimensions in the profile must be greater than 0.");
			if (requestedWidth.HasValue && requestedWidth.Value <= 0)
				throw new ParseException("Sheet width must be greater than 0.");
			if (requestedHeight.HasValue && requestedHeight.Value <= 0)
				throw new ParseException("Sheet height must be greater than 0.");

			var columns = Profile.Columns;
			var rows = Profile.Rows;
			var headerHeight = Profile.HasHeader ? ContactSheetMaker.HeaderHeight : 0;
			var thumbnailAspect = (double)Profile.ThumbnailWidth / Profile.ThumbnailHeight;
			int cellWidth;
			int cellHeight;

			if (requestedWidth.HasValue && requestedHeight.HasValue) {
				// Fit a sheet with the profile's thumbnail aspect ratio inside the requested rectangle.
				var availableHeight = requestedHeight.Value - headerHeight;
				if (requestedWidth.Value < columns || availableHeight < rows)
					throw new ParseException("Sheet dimensions are too small for the grid.");
				var maxCellWidth = (double)requestedWidth.Value / columns;
				var maxCellHeight = (double)availableHeight / rows;
				var scale = Math.Min(maxCellWidth / Profile.ThumbnailWidth, maxCellHeight / Profile.ThumbnailHeight);
				cellWidth = Math.Max(1, Math.Min((int)maxCellWidth, (int)Math.Round(Profile.ThumbnailWidth * scale)));
				cellHeight = Math.Max(1, Math.Min((int)maxCellHeight, (int)Math.Round(Profile.ThumbnailHeight * scale)));
			}
			else if (requestedHeight.HasValue) {
				var availableHeight = requestedHeight.Value - headerHeight;
				if (availableHeight < rows)
					throw new ParseException("Sheet height is too small for the number of rows.");
				cellHeight = availableHeight / rows;
				cellWidth = Math.Max(1, (int)Math.Round(cellHeight * thumbnailAspect));
			}
			else {
				var width = requestedWidth ?? 1920;
				if (width < columns)
					throw new ParseException("Sheet width is too small for the number of columns.");
				cellWidth = width / columns;
				cellHeight = Math.Max(1, (int)Math.Round(cellWidth / thumbnailAspect));
			}

			SheetWidth = columns * cellWidth;
			SheetHeight = rows * cellHeight + headerHeight;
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
