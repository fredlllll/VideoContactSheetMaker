using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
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

		sealed class FileJob {
			public InputFile Input;
			public string OutputFile;
			public FFProbeWrapper.MediaInfo MediaInfo;
			public FFProbeWrapper.MediaInfo.StreamInfo VideoStream;
			public SheetLayout Layout;
			public int[] ColumnEdges;
			public int[] RowEdges;
			public float[] Positions;
			public byte[][] Thumbnails;
			public Stopwatch Stopwatch;
			public int RemainingThumbnails;
		}

		sealed class ThumbnailTask {
			public FileJob Job;
			public int Index;
		}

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

		public void CreateThumbnails() {
			var positionList = new float[TotalThumbnails];
			for (var i = 0; i < TotalThumbnails; i++) {
				positionList[i] = 1.0F / (TotalThumbnails + 1);
			}

			var columns = Settings.Columns;
			var rows = Settings.Rows;
			var parallelOptions = new ParallelOptions {
				MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount)
			};

			var jobs = new FileJob[InputFiles.Count];
			Parallel.For(0, InputFiles.Count, parallelOptions, index => {
				jobs[index] = PrepareFile(InputFiles[index], columns, rows, positionList);
			});

			var tasks = new List<ThumbnailTask>();
			foreach (var job in jobs) {
				if (job == null)
					continue;
				for (var i = 0; i < job.Thumbnails.Length; i++) {
					tasks.Add(new ThumbnailTask { Job = job, Index = i });
				}
			}

			Parallel.ForEach(tasks, parallelOptions, task => {
				var job = task.Job;
				var i = task.Index;
				var row = i / columns;
				var column = i % columns;
				var cellWidth = job.ColumnEdges[column + 1] - job.ColumnEdges[column];
				var cellHeight = job.RowEdges[row + 1] - job.RowEdges[row];
				var ffMpeg = new FFmpegWrapper.FFmpegWrapper();
				job.Thumbnails[i] = ffMpeg.GetVideoThumbnail(job.Input.File, job.Positions[i], cellWidth, cellHeight);
				if (Interlocked.Decrement(ref job.RemainingThumbnails) == 0)
					RenderSheet(job, columns, rows, positionList);
			});
		}

		FileJob PrepareFile(InputFile f, int columns, int rows, float[] positionList) {
			var outputFile = Utils.SafePathCombine(string.IsNullOrEmpty(OutputFolder) ? (f.Type == InputFileType.Url ? Utils.CurrentDirectory : System.IO.Path.GetDirectoryName(f.File)) : OutputFolder,
				f.FilenameWithoutExtension + ".jpg");
			if (!Settings.Overwrite && System.IO.File.Exists(outputFile)) {
				Console.WriteLine($"Skipping '{f.Filename}' ('{outputFile}' already exists).");
				return null;
			}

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

			var positions = new float[TotalThumbnails];
			var position = 0f;
			for (int i = 0; i < TotalThumbnails; i++) {
				position += Convert.ToSingle(mediaInfo.Duration.TotalSeconds * positionList[i]);
				positions[i] = position;
			}

			return new FileJob {
				Input = f,
				OutputFile = outputFile,
				MediaInfo = mediaInfo,
				VideoStream = videoStream,
				Layout = layout,
				ColumnEdges = BuildEdges(0, layout.Width, columns),
				RowEdges = BuildEdges(headerHeight, layout.Height - headerHeight, rows),
				Positions = positions,
				Thumbnails = new byte[TotalThumbnails][],
				Stopwatch = st,
				RemainingThumbnails = TotalThumbnails
			};
		}

		void RenderSheet(FileJob job, int columns, int rows, float[] positionList) {
			var f = job.Input;
			var mediaInfo = job.MediaInfo;
			var videoStream = job.VideoStream;
			var layout = job.Layout;
			var columnEdges = job.ColumnEdges;
			var rowEdges = job.RowEdges;
			var thumbnails = job.Thumbnails;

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
				using (var output = System.IO.File.Create(job.OutputFile)) {
					data.SaveTo(output);
				}
			}

			job.Thumbnails = null;
			job.Stopwatch.Stop();
			Console.WriteLine($"'{job.OutputFile}' created in {job.Stopwatch.Elapsed}");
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
