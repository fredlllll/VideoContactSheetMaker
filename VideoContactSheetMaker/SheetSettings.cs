using SkiaSharp;

namespace VideoContactSheetMaker {
	class SheetSettings {
		public int Rows { get; set; } = 4;
		public int Columns { get; set; } = 5;
		public int SheetWidth { get; set; } = 1920;
		public int SheetHeight { get; set; } = 1080;
		public double ThumbnailAspect { get; set; } = 16.0 / 9.0;
		public CustomFonts Font { get; set; } = CustomFonts.Roboto;
		public int FontHeaderColumnWidth { get; set; } = 15;
		public SKColor BackgroundColor { get; set; } = new SKColor(36, 36, 36);
		public SKColor HeaderTextColor { get; set; } = SKColors.White;
		public SKColor OverlayTextColor { get; set; } = SKColors.White;
		public bool HasHeader { get; set; } = true;
		public bool ShowTimeStamp { get; set; } = true;
		public bool ShowAdvertisement { get; set; } = true;
	}
}
