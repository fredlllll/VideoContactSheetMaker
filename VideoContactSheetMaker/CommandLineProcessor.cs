using System;
using CommandLine;

namespace VideoContactSheetMaker {
	static class CommandLineProcessor {
		public static int Run(string[] args) {
			if (Array.IndexOf(args, "--version") >= 0 || Array.IndexOf(args, "-v") >= 0) {
				Console.WriteLine(GetVersion());
				return 0;
			}
			var parser = new Parser(settings => {
				settings.HelpWriter = null;
				settings.AutoVersion = false;
				settings.AllowMultiInstance = true;
			});
			var result = parser.ParseArguments<CommandLineOptions>(args);
			return result.MapResult(
				options => new ConsoleProgram().Run(options),
				errors => {
					CommandLineHelp.PrintParserHelp(result);
					return 1;
				});
		}

		static string GetVersion() {
			var version = typeof(CommandLineProcessor).Assembly.GetName().Version;
			return version == null ? "unknown" : version.ToString(3);
		}
	}
}
