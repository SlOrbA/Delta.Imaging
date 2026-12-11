using Xunit;

namespace Delta.Wsq.Tests
{
    // Quality / compression ratio / bit rate conversions. Pure arithmetic: these
    // tests do not need the native nbis DLLs.
    public class WsqCodecHelpersTests
    {
        private const float Tolerance = 0.001f;

        private static void AssertClose(float expected, float actual) =>
            Assert.InRange(actual, expected - Tolerance, expected + Tolerance);

        [Fact]
        public void Constants_DefaultsMatchFbiBitrate()
        {
            // 0.75 bpp <=> 15:1
            AssertClose(15f, WsqCodec.Constants.DefaultCompressionRatio);
            Assert.Equal(88, WsqCodec.Constants.DefaultQuality);
        }

        [Theory]
        [InlineData(15f, 0.75f)]
        [InlineData(5f, 2.25f)]
        public void CompressionRatioAndBitrate_AreInverse(float compressionRatio, float bitrate)
        {
            AssertClose(bitrate, WsqCodec.CompressionRatioToBitrate(compressionRatio));
            AssertClose(compressionRatio, WsqCodec.BitrateToCompressionRatio(bitrate));
        }

        [Fact]
        public void CompressionRatioToBitrate_ClampsToSupportedRange()
        {
            var atMin = WsqCodec.CompressionRatioToBitrate(WsqCodec.Constants.MinCompressionRatio);
            var atMax = WsqCodec.CompressionRatioToBitrate(WsqCodec.Constants.MaxCompressionRatio);

            Assert.Equal(atMin, WsqCodec.CompressionRatioToBitrate(1f));
            Assert.Equal(atMax, WsqCodec.CompressionRatioToBitrate(1000f));
        }

        [Fact]
        public void BitrateToCompressionRatio_ClampsToSupportedRange()
        {
            AssertClose(WsqCodec.Constants.MinCompressionRatio, WsqCodec.BitrateToCompressionRatio(100f));
            AssertClose(WsqCodec.Constants.MaxCompressionRatio, WsqCodec.BitrateToCompressionRatio(0.001f));
        }

        [Fact]
        public void QualityToCompressionRatio_MapsRangeEndsReversed()
        {
            AssertClose(WsqCodec.Constants.MinCompressionRatio,
                WsqCodec.QualityToCompressionRatio(WsqCodec.Constants.MaxQuality));
            AssertClose(WsqCodec.Constants.MaxCompressionRatio,
                WsqCodec.QualityToCompressionRatio(WsqCodec.Constants.MinQuality));
        }

        [Fact]
        public void QualityToCompressionRatio_ClampsQuality()
        {
            Assert.Equal(
                WsqCodec.QualityToCompressionRatio(WsqCodec.Constants.MaxQuality),
                WsqCodec.QualityToCompressionRatio(150));
            Assert.Equal(
                WsqCodec.QualityToCompressionRatio(WsqCodec.Constants.MinQuality),
                WsqCodec.QualityToCompressionRatio(-5));
        }

        [Fact]
        public void CompressionRatioToQuality_MapsRangeEndsReversed()
        {
            Assert.Equal(WsqCodec.Constants.MaxQuality,
                WsqCodec.CompressionRatioToQuality(WsqCodec.Constants.MinCompressionRatio));
            Assert.Equal(WsqCodec.Constants.MinQuality,
                WsqCodec.CompressionRatioToQuality(WsqCodec.Constants.MaxCompressionRatio));
        }

        [Fact]
        public void Quality_RoundTripsThroughCompressionRatio()
        {
            for (var quality = WsqCodec.Constants.MinQuality; quality <= WsqCodec.Constants.MaxQuality; quality++)
            {
                var compressionRatio = WsqCodec.QualityToCompressionRatio(quality);
                Assert.Equal(quality, WsqCodec.CompressionRatioToQuality(compressionRatio));
            }
        }
    }
}
