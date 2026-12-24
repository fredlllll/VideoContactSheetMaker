using System.Collections.Generic;
using CommandLine;

namespace VideoContactSheetMaker {
	public class CommandLineOptions {
		[Option('i', "include", Required = true, HelpText = "Include a file or folder. Can be specified multiple times.")]
		public IEnumerable<string> Includes { get; set; }

		[Option('p', "profile", HelpText = "Path to profile or a default profile name, otherwise it uses standard profile.")]
		public string Profile { get; set; }

		[Option('r', "recursive", HelpText = "Recursive, applies to included folders.")]
		public bool Recursive { get; set; }

		[Option('o', "output", HelpText = "Output folder, by default its the same folder as the file.")]
		public string OutputFolder { get; set; }
	}
}
