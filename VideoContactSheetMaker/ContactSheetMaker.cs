using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using SkiaSharp;

namespace VideoContactSheetMaker {
	class ContactSheetMaker {
		private const string AdvertisementText = "VCSM";
		private const string AdvertisementSubText = "Video Contact Sheet Maker @ github";
		readonly List<InputFile> InputFiles = new List<InputFile>();
		private readonly SheetSettings Settings;
		readonly string OutputFolder;

		internal const int HeaderHeight = 90;
		private int TotalThumbnails => Settings.Rows * Settings.Columns;

		private readonly Dictionary<CustomFonts, SKTypeface> TextFonts = new Dictionary<CustomFonts, SKTypeface>();

		public ContactSheetMaker(SheetSettings settings, List<InputFile> includes, bool recursive, string outputPath) {
			Settings = settings;
			OutputFolder = outputPath;
			InstallFonts();
			foreach (var s in includes) {
				switch (s.Type) {
				case InputFileType.File:
					InputFiles.Add(s);
					break;
				case InputFileType.Directory:
					foreach (var f in FileHelper.GetFilesRecursive(s.File, recursive))
						InputFiles.Add(new InputFile(f, InputFileType.File));
					break;
				case InputFileType.Url:
					InputFiles.Add(s);
					break;
				}
			}
		}

		void InstallFonts() {
			var dir = Utils.SafePathCombine(System.IO.Path.GetDirectoryName(typeof(ContactSheetMaker).Assembly.Location), "Fonts");

			TextFonts.Add(CustomFonts.MonoFonto, LoadTypeface(Utils.SafePathCombine(dir, "monofonto.ttf")));
			TextFonts.Add(CustomFonts.NeoLetters, LoadTypeface(Utils.SafePathCombine(dir, "neoletters.ttf")));
			TextFonts.Add(CustomFonts.Absender, LoadTypeface(Utils.SafePathCombine(dir, "absender1.ttf")));
			TextFonts.Add(CustomFonts.FuturistFixed, LoadTypeface(Utils.SafePathCombine(dir, "FUTRFW.ttf")));
			TextFonts.Add(CustomFonts.Roboto, LoadTypeface(Utils.SafePathCombine(dir, "RobotoMono-Bold.ttf")));
		}

		static SKTypeface LoadTypeface(string path) {
			var typeface = SKTypeface.FromFile(path);
			if (typeface == null)
				throw new InvalidOperationException($"Unable to load font '{path}'.");
			return typeface;
		}

		static SKFont CreateFont(SKTypeface typeface, float size, bool bold = false) {
			var font = new SKFont(typeface, size);
			font.Embolden = bold;
			return font;
		}

		static float GetLineHeight(SKFont font) {
			var metrics = font.Metrics;
			return metrics.Descent - metrics.Ascent + metrics.Leading;
		}

		static void DrawTextLine(SKCanvas canvas, string text, SKFont font, SKPaint paint, float x, float top) {
			var metrics = font.Metrics;
			canvas.DrawText(text, x, top - metrics.Ascent, SKTextAlign.Left, font, paint);
		}

		static void DrawMultilineText(SKCanvas canvas, string text, SKFont font, SKPaint paint, float x, float top) {
			var lineHeight = GetLineHeight(font);
			var lines = text.Split('\n');
			for (var i = 0; i < lines.Length; i++)
				DrawTextLine(canvas, lines[i].TrimEnd('\r'), font, paint, x, top + i * lineHeight);
		}

		static int[] BuildEdges(int start, int length, int count) {
			var edges = new int[count + 1];
			for (var i = 0; i <= count; i++)
				edges[i] = start + (int)((long)length * i / count);
			return edges;
		}

		string GetOutputFile(InputFile f) {
			return Utils.SafePathCombine(string.IsNullOrEmpty(OutputFolder) ? (f.Type == InputFileType.Url ? Utils.CurrentDirectory : System.IO.Path.GetDirectoryName(f.File)) : OutputFolder,
				f.FilenameWithoutExtension + ".jpg");
		}

		public void CreateThumbnails() {
			var activeFiles = new List<InputFile>();
			foreach (var f in InputFiles) {
				var outputFile = GetOutputFile(f);
				if (!Settings.Overwrite && System.IO.File.Exists(outputFile)) {
					Console.WriteLine($"Skipping '{f.Filename}' ('{outputFile}' already exists).");
					continue;
				}
				activeFiles.Add(f);
			}
			if (activeFiles.Count == 0)
				return;

			var positionList = new float[TotalThumbnails];
			for (var i = 0; i < TotalThumbnails; i++) {
				positionList[i] = 1.0F / (TotalThumbnails + 1);
			}

			// Split the CPU budget between concurrent files and concurrent thumbnails per file.
			var maxConcurrency = Math.Max(1, Environment.ProcessorCount);
			var fileParallelism = 1;
			var bestTotal = 0;
			var maxFiles = Math.Min(activeFiles.Count, maxConcurrency);
			for (var candidates = maxFiles; candidates >= 1; candidates--) {
				var perFile = Math.Max(1, maxConcurrency / candidates);
				var total = candidates * perFile;
				if (total > bestTotal) {
					bestTotal = total;
					fileParallelism = candidates;
				}
			}

			var fileOptions = new ParallelOptions { MaxDegreeOfParallelism = fileParallelism };
			var thumbnailOptions = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, maxConcurrency / fileParallelism) };
			var columns = Settings.Columns;
			var rows = Settings.Rows;

			Parallel.ForEach(activeFiles, fileOptions,
				f => ProcessFile(f, columns, rows, positionList, thumbnailOptions));
		}

		void ProcessFile(InputFile f, int columns, int rows, float[] positionList, ParallelOptions thumbnailOptions) {
			var outputFile = GetOutputFile(f);
			var st = Stopwatch.StartNew();
			Console.WriteLine($"Processing '{f.Filename}'...");
			var ffProbe = new FFProbeWrapper.FFProbeWrapper();
			var mediaInfo = ffProbe.GetMediaInfo(f.File);
			var videoStream = GetVideoStream(mediaInfo);
			var thumbnailAspect = Settings.ThumbnailAspect
				?? (double)videoStream.DisplayWidth / videoStream.DisplayHeight;
			var layout = SheetLayout.Calculate(rows, columns, Settings.HasHeader, thumbnailAspect,
				Settings.RequestedSheetWidth, Settings.RequestedSheetHeight);
			var headerHeight = Settings.HasHeader ? HeaderHeight : 0;
			var columnEdges = BuildEdges(0, layout.Width, columns);
			var rowEdges = BuildEdges(headerHeight, layout.Height - headerHeight, rows);

			var thumbnails = new byte[TotalThumbnails][];
			var positions = new float[TotalThumbnails];
			var position = 0f;
			for (int i = 0; i < TotalThumbnails; i++) {
				position += Convert.ToSingle(mediaInfo.Duration.TotalSeconds * positionList[i]);
				positions[i] = position;
			}
			Parallel.For(0, TotalThumbnails, thumbnailOptions, i => {
				var row = i / columns;
				var column = i % columns;
				var cellWidth = columnEdges[column + 1] - columnEdges[column];
				var cellHeight = rowEdges[row + 1] - rowEdges[row];
				var ffMpeg = new FFmpegWrapper.FFmpegWrapper();
				thumbnails[i] = ffMpeg.GetVideoThumbnail(f.File, positions[i], cellWidth, cellHeight);
			});

			var imageInfo = new SKImageInfo(layout.Width, layout.Height);
			using (var surface = SKSurface.Create(imageInfo)) {
				if (surface == null)
					throw new InvalidOperationException($"Unable to create an image surface of {layout.Width}x{layout.Height}.");
				var canvas = surface.Canvas;
				canvas.Clear(Settings.BackgroundColor);

				if (Settings.HasHeader) {
					using (var font = CreateFont(TextFonts[Settings.Font], 16))
					using (var textPaint = new SKPaint { IsAntialias = true, Color = Settings.HeaderTextColor }) {
						string text =
							$@" {$"{"File Name: ".PadRight(Settings.FontHeaderColumnWidth, ' ')} {f.Filename}"}
 {$"{"File Size: ".PadRight(Settings.FontHeaderColumnWidth, ' ')} {Utils.BytesToString(f.FileSize)}"} ({f.FileSize:N0} bytes)
 {$"{"Resolution: ".PadRight(Settings.FontHeaderColumnWidth, ' ')} {videoStream.DisplayWidth}x{videoStream.DisplayHeight}"}
 {$"{"Duration: ".PadRight(Settings.FontHeaderColumnWidth, ' ')} {mediaInfo.Duration.TrimMiliseconds()}"}";
						DrawMultilineText(canvas, text, font, textPaint, 7, 7);
						if (Settings.ShowAdvertisement) {
							var headerColor = Settings.HeaderTextColor;
							textPaint.Color = headerColor.WithAlpha((byte)(headerColor.Alpha * 0.7f));
							using (var bigFont = CreateFont(TextFonts[Settings.Font], 44, true)) {
								var bigWidth = bigFont.MeasureText(AdvertisementText, textPaint);
								var bigHeight = GetLineHeight(bigFont);
								DrawTextLine(canvas, AdvertisementText, bigFont, textPaint,
									layout.Width - bigWidth - 3, 7);
								var subWidth = font.MeasureText(AdvertisementSubText, textPaint);
								DrawTextLine(canvas, AdvertisementSubText, font, textPaint,
									layout.Width - subWidth - 3, 7 + bigHeight + 3);
							}
						}
					}
				}

				using (var timestampFont = CreateFont(TextFonts[Settings.Font], 22, true))
				using (var overlayPaint = new SKPaint { IsAntialias = true, Color = Settings.OverlayTextColor }) {
					for (int i = 0; i < TotalThumbnails; i++) {
						var row = i / columns;
						var column = i % columns;
						var currentWidth = columnEdges[column];
						var currentHeight = rowEdges[row];
						var cellWidth = columnEdges[column + 1] - currentWidth;
						var cellHeight = rowEdges[row + 1] - currentHeight;
						using (var thumbnail = SKImage.FromEncodedData(thumbnails[i])) {
							if (thumbnail == null)
								throw new InvalidOperationException("Unable to decode thumbnail image.");
							var sampling = new SKSamplingOptions(SKFilterMode.Nearest, SKMipmapMode.None);
							var imageX = currentWidth + (cellWidth - thumbnail.Width) / 2f;
							var imageY = currentHeight + (cellHeight - thumbnail.Height) / 2f;
							canvas.DrawImage(thumbnail, imageX, imageY, sampling, null);
						}

						if (Settings.ShowTimeStamp) {
							var timestamp = 0f;
							for (int j = 0; j <= i; j++)
								timestamp += positionList[j];
							string text =
								$"{TimeSpan.FromSeconds(mediaInfo.Duration.TotalSeconds / 100 * (timestamp * 100f)).TrimMiliseconds()}";
							var width = timestampFont.MeasureText(text, overlayPaint);
							var height = GetLineHeight(timestampFont);
							DrawTextLine(canvas, text, timestampFont, overlayPaint,
								currentWidth + cellWidth - width - 3,
								currentHeight + cellHeight - height - 3);
						}
					}
				}

				using (var img = surface.Snapshot())
				using (var data = img.Encode(SKEncodedImageFormat.Jpeg, 100))
				using (var output = System.IO.File.Create(outputFile)) {
					data.SaveTo(output);
				}
			}

			st.Stop();
			Console.WriteLine($"'{outputFile}' created in {st.Elapsed}");
		}

		static FFProbeWrapper.MediaInfo.StreamInfo GetVideoStream(FFProbeWrapper.MediaInfo mediaInfo) {
			if (mediaInfo?.Streams == null || mediaInfo.Streams.Length == 0)
				throw new InvalidOperationException("No streams found in media file.");
			FFProbeWrapper.MediaInfo.StreamInfo fallback = null;
			foreach (var stream in mediaInfo.Streams) {
				if (stream.Width <= 0 || stream.Height <= 0)
					continue;
				if (fallback == null)
					fallback = stream;
				if (string.Equals(stream.CodecType, "video", StringComparison.OrdinalIgnoreCase))
					return stream;
			}
			if (fallback != null)
				return fallback;
			throw new InvalidOperationException("No video stream with valid dimensions found in media file.");
		}
	}
}
