using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using SkiaSharp;

namespace VideoContactSheetMaker {
	class ConsoleProgram {
		readonly List<InputFile> IncludeFolders = new List<InputFile>();
		bool Recursive;
		string OutputFolder;
		readonly SheetSettings Settings = new SheetSettings();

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
			cs = new ContactSheetMaker(Settings, IncludeFolders, Recursive, OutputFolder);
			cs.CreateThumbnails();
		}

		void ApplyOptions(CommandLineOptions options) {
			Recursive = options.Recursive;
			Settings.Overwrite = options.Overwrite;

			if (options.Columns.HasValue) {
				if (options.Columns.Value <= 0)
					throw new ParseException("Columns must be greater than 0.");
				Settings.Columns = options.Columns.Value;
			}

			if (options.Rows.HasValue) {
				if (options.Rows.Value <= 0)
					throw new ParseException("Rows must be greater than 0.");
				Settings.Rows = options.Rows.Value;
			}

			ApplyStyleOptions(options);
			ApplySheetOptions(options);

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

		void ApplyStyleOptions(CommandLineOptions options) {
			if (!string.IsNullOrEmpty(options.ThumbnailAspect))
				Settings.ThumbnailAspect = ParseAspect(options.ThumbnailAspect);

			if (!string.IsNullOrEmpty(options.Font)) {
				if (!Enum.TryParse(options.Font, true, out CustomFonts font)
					|| !Enum.IsDefined(typeof(CustomFonts), font))
					throw new ParseException($"Unknown font '{options.Font}'. Valid fonts: {string.Join(", ", Enum.GetNames(typeof(CustomFonts)))}.");
				Settings.Font = font;
			}

			if (options.FontHeaderColumnWidth.HasValue) {
				if (options.FontHeaderColumnWidth.Value < 0)
					throw new ParseException("Font header column width must be 0 or greater.");
				Settings.FontHeaderColumnWidth = options.FontHeaderColumnWidth.Value;
			}

			if (!string.IsNullOrEmpty(options.BackgroundColor))
				Settings.BackgroundColor = ParseColor(options.BackgroundColor, "--background-color");
			if (!string.IsNullOrEmpty(options.HeaderTextColor))
				Settings.HeaderTextColor = ParseColor(options.HeaderTextColor, "--header-text-color");
			if (!string.IsNullOrEmpty(options.OverlayTextColor))
				Settings.OverlayTextColor = ParseColor(options.OverlayTextColor, "--overlay-text-color");

			Settings.HasHeader = !options.NoHeader;
			Settings.ShowTimeStamp = !options.NoTimeStamps;
			Settings.ShowAdvertisement = !options.NoAdvertisement;
		}

		static double ParseAspect(string value) {
			var parts = value.Split(':');
			if (parts.Length != 2
				|| !double.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var width)
				|| !double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var height)
				|| !(width > 0) || !(height > 0)
				|| double.IsInfinity(width) || double.IsInfinity(height))
				throw new ParseException($"Invalid thumbnail aspect ratio '{value}'. Expected WIDTH:HEIGHT with positive numbers, for example 16:9.");
			return width / height;
		}

		static SKColor ParseColor(string value, string optionName) {
			var hex = value.Trim();
			if (hex.StartsWith("#"))
				hex = hex.Substring(1);
			if ((hex.Length != 6 && hex.Length != 8)
				|| !uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgba))
				throw new ParseException($"Invalid color '{value}' for {optionName}. Expected #RRGGBB or #RRGGBBAA.");
			if (hex.Length == 6)
				return new SKColor((byte)((rgba >> 16) & 0xFF), (byte)((rgba >> 8) & 0xFF), (byte)(rgba & 0xFF));
			return new SKColor((byte)((rgba >> 24) & 0xFF), (byte)((rgba >> 16) & 0xFF), (byte)((rgba >> 8) & 0xFF), (byte)(rgba & 0xFF));
		}

		void ApplySheetOptions(CommandLineOptions options) {
			if (options.SheetWidth.HasValue && options.SheetWidth.Value <= 0)
				throw new ParseException("Sheet width must be greater than 0.");
			if (options.SheetHeight.HasValue && options.SheetHeight.Value <= 0)
				throw new ParseException("Sheet height must be greater than 0.");
			Settings.RequestedSheetWidth = options.SheetWidth;
			Settings.RequestedSheetHeight = options.SheetHeight;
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
