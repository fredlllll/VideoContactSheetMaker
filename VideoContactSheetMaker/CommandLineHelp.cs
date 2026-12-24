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
			new HelpInfo("-p", Properties.Resources.Path, Properties.Resources.ProfilePath),
			new HelpInfo("-r", string.Empty, Properties.Resources.RecursiveAppliesToIncludedFolders),
			new HelpInfo("-o", Properties.Resources.Path, Properties.Resources.OutputFolder),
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
				if (info.Args != null)
					arg = arg + " " + info.Args;
				Console.WriteLine("  {0,-12}   {1}", arg, string.Format(info.ArgsDescription, PATHS_SEP));
			}
			Console.WriteLine();
		}
	}
}
