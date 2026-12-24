using CommandLine;

namespace VideoContactSheetMaker {
	static class CommandLineProcessor {
		public static int Run(string[] args) {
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
	}
}
