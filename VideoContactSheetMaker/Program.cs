using System;
using System.Text;

namespace VideoContactSheetMaker {
	class Program {
		static int Main(string[] args) {
			Console.OutputEncoding = Encoding.UTF8;
			if (!Utils.FfFilesExist) {
				Console.WriteLine(Properties.Resources.FFmpegFFprobeIsMissing);
				return -1;
			}
			return CommandLineProcessor.Run(args);
		}
	}
}
