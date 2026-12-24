using SkiaSharp;

namespace VideoContactSheetMaker {
	/// <summary>
	/// Serializable RGBA color. Kept as a separate type so profile XML files stay compatible
	/// with the format previously produced by ImageSharp's Rgba32.
	/// </summary>
	public struct Rgba32 {
		public byte R { get; set; }
		public byte G { get; set; }
		public byte B { get; set; }
		public byte A { get; set; }

		public Rgba32(byte r, byte g, byte b, byte a = 255) {
			R = r;
			G = g;
			B = b;
			A = a;
		}

		public static Rgba32 Black => new Rgba32(0, 0, 0);
		public static Rgba32 White => new Rgba32(255, 255, 255);

		public static implicit operator SKColor(Rgba32 color) => new SKColor(color.R, color.G, color.B, color.A);
	}
}
