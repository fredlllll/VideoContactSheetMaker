using System;

namespace VideoContactSheetMaker {
	sealed class SheetLayout {
		public int Width { get; }
		public int Height { get; }
		public int CellWidth { get; }
		public int CellHeight { get; }

		SheetLayout(int width, int height, int cellWidth, int cellHeight) {
			Width = width;
			Height = height;
			CellWidth = cellWidth;
			CellHeight = cellHeight;
		}

		public static SheetLayout Calculate(int rows, int columns, bool hasHeader, double thumbnailAspect, int? requestedWidth, int? requestedHeight) {
			if (columns <= 0)
				throw new ParseException("Columns must be greater than 0.");
			if (rows <= 0)
				throw new ParseException("Rows must be greater than 0.");
			if (!(thumbnailAspect > 0) || double.IsInfinity(thumbnailAspect))
				throw new ParseException("Thumbnail aspect ratio must be greater than 0.");
			if (requestedWidth.HasValue && requestedWidth.Value <= 0)
				throw new ParseException("Sheet width must be greater than 0.");
			if (requestedHeight.HasValue && requestedHeight.Value <= 0)
				throw new ParseException("Sheet height must be greater than 0.");

			var headerHeight = hasHeader ? ContactSheetMaker.HeaderHeight : 0;
			int cellWidth;
			int cellHeight;

			if (requestedWidth.HasValue && requestedHeight.HasValue) {
				// Fit a sheet with the video's aspect ratio inside the requested rectangle.
				var availableHeight = requestedHeight.Value - headerHeight;
				if (requestedWidth.Value < columns || availableHeight < rows)
					throw new ParseException("Sheet dimensions are too small for the grid.");
				var maxCellWidth = (double)requestedWidth.Value / columns;
				var maxCellHeight = (double)availableHeight / rows;
				var maxWidthInt = (int)Math.Floor(maxCellWidth);
				var maxHeightInt = (int)Math.Floor(maxCellHeight);
				if (maxCellWidth / maxCellHeight > thumbnailAspect) {
					cellHeight = maxHeightInt;
					cellWidth = Math.Min(maxWidthInt, Math.Max(1, (int)Math.Round(cellHeight * thumbnailAspect)));
				}
				else {
					cellWidth = maxWidthInt;
					cellHeight = Math.Min(maxHeightInt, Math.Max(1, (int)Math.Round(cellWidth / thumbnailAspect)));
				}
			}
			else if (requestedHeight.HasValue) {
				var availableHeight = requestedHeight.Value - headerHeight;
				if (availableHeight < rows)
					throw new ParseException("Sheet height is too small for the number of rows.");
				cellHeight = availableHeight / rows;
				cellWidth = Math.Max(1, (int)Math.Round(cellHeight * thumbnailAspect));
			}
			else {
				var width = requestedWidth ?? 1920;
				if (width < columns)
					throw new ParseException("Sheet width is too small for the number of columns.");
				cellWidth = width / columns;
				cellHeight = Math.Max(1, (int)Math.Round(cellWidth / thumbnailAspect));
			}

			return new SheetLayout(columns * cellWidth, rows * cellHeight + headerHeight, cellWidth, cellHeight);
		}
	}
}
