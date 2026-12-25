using System;
using System.IO;
using System.Net.Http;

namespace VideoContactSheetMaker {

	enum InputFileType {
		File,
		Directory,
		Url
	}

	class InputFile {
		private static readonly HttpClient Http = new HttpClient();

		public InputFile(string input, InputFileType type) {

			File = input;
			Type = type;

			var uri = new Uri(input);
			Filename = Path.GetFileName(uri.LocalPath);
			FilenameWithoutExtension = Path.GetFileNameWithoutExtension(uri.LocalPath);

			if (Type == InputFileType.Url) {
				try {
					//Try getting file size
					using (var req = new HttpRequestMessage(HttpMethod.Head, input))
					using (var resp = Http.Send(req)) {
						if (resp.IsSuccessStatusCode)
							FileSize = resp.Content.Headers.ContentLength ?? 0;
					}
				}
				catch {
					FileSize = 0;
				}
			}
			else if (Type == InputFileType.File) {
				FileSize = new FileInfo(input).Length;
			}


		}

		public readonly string FilenameWithoutExtension;
		public readonly string Filename;
		public readonly string File;
		public readonly InputFileType Type;
		public readonly long FileSize;
	}
}
