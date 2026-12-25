using System;
using System.Collections.Generic;
using System.Diagnostics;
using SkiaSharp;

namespace VideoContactSheetMaker {
	class ContactSheetMaker {
		private const string AdvertisementText = "VCSM";
		private const string AdvertisementSubText = "Video Contact Sheet Maker @ github";
		readonly List<InputFile> InputFiles = new List<InputFile>();
		private readonly IProfile Profile;
		readonly string OutputFolder;

		internal const int HeaderHeight = 90;
		private readonly int SheetWidth;
		private readonly int SheetHeight;
		private int TotalThumbnails => Profile.Rows * Profile.Columns;

		private readonly Dictionary<CustomFonts, SKTypeface> TextFonts = new Dictionary<CustomFonts, SKTypeface>();

		public ContactSheetMaker(IProfile profile, List<InputFile> includes, bool recursive, string outputPath, int sheetWidth, int sheetHeight) {
			Profile = profile;
			OutputFolder = outputPath;
			SheetWidth = sheetWidth;
			SheetHeight = sheetHeight;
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

		public void CreateThumbnails() {
			var positionList = new float[TotalThumbnails];
			for (var i = 0; i < TotalThumbnails; i++) {
				positionList[i] = 1.0F / (TotalThumbnails + 1);
			}

			var columns = Profile.Columns;
			var rows = Profile.Rows;
			var headerHeight = Profile.HasHeader ? HeaderHeight : 0;
			var columnEdges = BuildEdges(0, SheetWidth, columns);
			var rowEdges = BuildEdges(headerHeight, SheetHeight - headerHeight, rows);

			foreach (var f in InputFiles) {
				var st = Stopwatch.StartNew();
				Console.WriteLine($"Processing '{f.Filename}'...");
				var ffProbe = new FFProbeWrapper.FFProbeWrapper();
				var mediaInfo = ffProbe.GetMediaInfo(f.File);

				var thumbnails = new byte[TotalThumbnails][];
				var position = 0f;
				for (int i = 0; i < TotalThumbnails; i++) {
					var row = i / columns;
					var column = i % columns;
					var cellWidth = columnEdges[column + 1] - columnEdges[column];
					var cellHeight = rowEdges[row + 1] - rowEdges[row];
					var ffMpeg = new FFmpegWrapper.FFmpegWrapper();
					position += Convert.ToSingle(mediaInfo.Duration.TotalSeconds * positionList[i]);
					thumbnails[i] = ffMpeg.GetVideoThumbnail(f.File, position, cellWidth, cellHeight);
				}

				var imageInfo = new SKImageInfo(SheetWidth, SheetHeight);
				using (var surface = SKSurface.Create(imageInfo)) {
					if (surface == null)
						throw new InvalidOperationException($"Unable to create an image surface of {SheetWidth}x{SheetHeight}.");
					var canvas = surface.Canvas;
					canvas.Clear((SKColor)Profile.BackgroundColor);

					if (Profile.HasHeader) {
						using (var font = CreateFont(TextFonts[Profile.Font], 16))
						using (var textPaint = new SKPaint { IsAntialias = true, Color = (SKColor)Profile.HeaderTextColor }) {
							string text =
								$@"{$"{"File Name: ".PadRight(Profile.FontHeaderColumnWidth, ' ')} {f.Filename}"}
{$"{"File Size: ".PadRight(Profile.FontHeaderColumnWidth, ' ')} {Utils.BytesToString(f.FileSize)}"} ({f.FileSize:N0} bytes)
{$"{"Resolution: ".PadRight(Profile.FontHeaderColumnWidth, ' ')} {mediaInfo.Streams[0].Width}x{mediaInfo.Streams[0].Height}"}
{$"{"Duration: ".PadRight(Profile.FontHeaderColumnWidth, ' ')} {mediaInfo.Duration.TrimMiliseconds()}"}";
							DrawMultilineText(canvas, text, font, textPaint, 7, 7);
							if (Profile.ShowAdvertisement) {
								var headerColor = (SKColor)Profile.HeaderTextColor;
								textPaint.Color = headerColor.WithAlpha((byte)(headerColor.Alpha * 0.7f));
								using (var bigFont = CreateFont(TextFonts[Profile.Font], 44, true)) {
									var bigWidth = bigFont.MeasureText(AdvertisementText, textPaint);
									var bigHeight = GetLineHeight(bigFont);
									DrawTextLine(canvas, AdvertisementText, bigFont, textPaint,
										SheetWidth - bigWidth - 3, 7);
									var subWidth = font.MeasureText(AdvertisementSubText, textPaint);
									DrawTextLine(canvas, AdvertisementSubText, font, textPaint,
										SheetWidth - subWidth - 3, 7 + bigHeight + 3);
								}
							}
						}
					}

					using (var timestampFont = CreateFont(TextFonts[Profile.Font], 22, true))
					using (var overlayPaint = new SKPaint { IsAntialias = true, Color = (SKColor)Profile.OverlayTextColor }) {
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
								canvas.DrawImage(thumbnail, currentWidth, currentHeight, sampling, null);
							}

							if (Profile.ShowTimeStamp) {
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

					var outputFile = Utils.SafePathCombine(string.IsNullOrEmpty(OutputFolder) ? (f.Type == InputFileType.Url ? Utils.CurrentDirectory : System.IO.Path.GetDirectoryName(f.File)) : OutputFolder,
						f.FilenameWithoutExtension + ".jpg");
					using (var img = surface.Snapshot())
					using (var data = img.Encode(SKEncodedImageFormat.Jpeg, 100))
					using (var output = System.IO.File.Create(outputFile)) {
						data.SaveTo(output);
					}
					st.Stop();
					Console.WriteLine($"'{outputFile}' created in {st.Elapsed}");
				}
			}
		}
	}
}
