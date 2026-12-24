using System;

namespace VideoContactSheetMaker {
	sealed class ParseException : Exception {
		public ParseException(string message)
			: base(message) {
		}
	}
}
