using System;
using System.IO;
using CommandLine;
using CommandLine.Text;

namespace VideoContactSheetMaker {
	static class CommandLineHelp {
		static readonly char PATHS_SEP = Path.PathSeparator;

		readonly struct HelpInfo {
			public string Option { get; }
			public string Args { get; }
			public string ArgsDescription { get; }
			public HelpInfo(string option, string args, string argsDescription) {
				Option = option;
				Args = args;
				ArgsDescription = argsDescription;
			}
		}

		static readonly HelpInfo[] helpInfos = {
			new HelpInfo("-i", Properties.Resources.Path, Properties.Resources.IncludeAFileOrFolder),
			new HelpInfo("-r", string.Empty, Properties.Resources.RecursiveAppliesToIncludedFolders),
			new HelpInfo("-o", Properties.Resources.Path, Properties.Resources.OutputFolder),
			new HelpInfo("--rows", "N", "Optional: Number of rows in the grid (default: 4)"),
			new HelpInfo("--columns", "N", "Optional: Number of columns in the grid (default: 5)"),
			new HelpInfo("--sheet-width", "N", "Optional: Width of the output contact sheet in pixels (default: 1920)"),
			new HelpInfo("--sheet-height", "N", "Optional: Height of the output contact sheet in pixels (inferred if omitted; both given fits inside without stretching)"),
			new HelpInfo("--thumbnail-aspect", "W:H", "Optional: Override thumbnail aspect ratio (default: follow each video's aspect ratio)"),
			new HelpInfo("--font", "NAME", "Optional: Font: MonoFonto, NeoLetters, Absender, FuturistFixed, Roboto (default: Roboto)"),
			new HelpInfo("--font-header-column-width", "N", "Optional: Padding width for header labels (default: 15)"),
			new HelpInfo("--background-color", "#RRGGBB[AA]", "Optional: Sheet background color (default: #242424)"),
			new HelpInfo("--header-text-color", "#RRGGBB[AA]", "Optional: Header text color (default: #FFFFFF)"),
			new HelpInfo("--overlay-text-color", "#RRGGBB[AA]", "Optional: Timestamp overlay color (default: #FFFFFF)"),
			new HelpInfo("--no-header", string.Empty, "Optional: Do not draw the header"),
			new HelpInfo("--no-timestamps", string.Empty, "Optional: Do not overlay timestamps on thumbnails"),
			new HelpInfo("--no-advertisement", string.Empty, "Optional: Do not draw the advertisement text in the header"),
			new HelpInfo("--overwrite", string.Empty, "Optional: Regenerate and overwrite output files that already exist (default: skip existing)"),
			new HelpInfo("-v, --version", string.Empty, "Optional: Print the program version"),
		};

		public static void PrintParserHelp<T>(ParserResult<T> result) {
			var helpText = HelpText.AutoBuild(result, h => {
				h.AdditionalNewLineAfterOption = false;
				h.AutoVersion = false;
				h.Heading = Properties.Resources.AvailableCommands;
				h.Copyright = string.Empty;
				return HelpText.DefaultParsingErrorsHandler(result, h);
			}, e => e);
			Console.WriteLine(helpText);
		}

		public static void PrintHelp() {
			Console.WriteLine(Properties.Resources.AvailableCommands);
			Console.WriteLine();
			foreach (var info in helpInfos) {
				var arg = info.Option;
				if (!string.IsNullOrEmpty(info.Args))
					arg = arg + " " + info.Args;
				Console.WriteLine("  {0,-31} {1}", arg, string.Format(info.ArgsDescription, PATHS_SEP));
			}
			Console.WriteLine();
		}
	}
}
