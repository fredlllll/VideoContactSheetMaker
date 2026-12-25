using System.Collections.Generic;
using CommandLine;

namespace VideoContactSheetMaker {
	public class CommandLineOptions {
		[Option('i', "include", Required = true, HelpText = "Include a file or folder. Can be specified multiple times.")]
		public IEnumerable<string> Includes { get; set; }

		[Option('r', "recursive", HelpText = "Recursive, applies to included folders.")]
		public bool Recursive { get; set; }

		[Option('o', "output", HelpText = "Output folder, by default its the same folder as the file.")]
		public string OutputFolder { get; set; }

		[Option("columns", HelpText = "Number of columns in the grid (default: 5).")]
		public int? Columns { get; set; }

		[Option("rows", HelpText = "Number of rows in the grid (default: 4).")]
		public int? Rows { get; set; }

		[Option("sheet-width", HelpText = "Width of the output contact sheet in pixels (default: 1920 when neither sheet dimension is specified).")]
		public int? SheetWidth { get; set; }

		[Option("sheet-height", HelpText = "Height of the output contact sheet in pixels. Inferred from the video aspect ratio if omitted.")]
		public int? SheetHeight { get; set; }

		[Option("thumbnail-aspect", HelpText = "Optional override for thumbnail aspect ratio as WIDTH:HEIGHT. By default each video's aspect ratio is used.")]
		public string ThumbnailAspect { get; set; }

		[Option("font", HelpText = "Font to use: MonoFonto, NeoLetters, Absender, FuturistFixed or Roboto (default: Roboto).")]
		public string Font { get; set; }

		[Option("font-header-column-width", HelpText = "Padding width for header labels (default: 15).")]
		public int? FontHeaderColumnWidth { get; set; }

		[Option("background-color", HelpText = "Sheet background color as #RRGGBB or #RRGGBBAA (default: #242424).")]
		public string BackgroundColor { get; set; }

		[Option("header-text-color", HelpText = "Header text color as #RRGGBB or #RRGGBBAA (default: #FFFFFF).")]
		public string HeaderTextColor { get; set; }

		[Option("overlay-text-color", HelpText = "Timestamp overlay color as #RRGGBB or #RRGGBBAA (default: #FFFFFF).")]
		public string OverlayTextColor { get; set; }

		[Option("no-header", HelpText = "Do not draw the header (file info and advertisement).")]
		public bool NoHeader { get; set; }

		[Option("no-timestamps", HelpText = "Do not overlay timestamps on thumbnails.")]
		public bool NoTimeStamps { get; set; }

		[Option("no-advertisement", HelpText = "Do not draw the advertisement text in the header.")]
		public bool NoAdvertisement { get; set; }

		[Option("overwrite", HelpText = "Regenerate and overwrite output files that already exist (default: skip existing).")]
		public bool Overwrite { get; set; }

		[Option('v', "version", HelpText = "Print the program version.")]
		public bool Version { get; set; }
	}
}
