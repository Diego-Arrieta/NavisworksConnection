#nullable enable
using System;
using System.IO;
using System.Text;
using NavisworksConnection.Contract;
using Xunit;

namespace NavisworksConnection.Tests
{
    public sealed class FrameIOTests
    {
        [Fact]
        public void WriteFrame_ThenReadFrame_RoundTripsMultipleFrames()
        {
            using var stream = new MemoryStream();
            FrameIO.WriteFrame(stream, "{\"a\":1}");
            FrameIO.WriteFrame(stream, "{\"b\":\"ñandú\"}");
            stream.Position = 0;

            Assert.Equal("{\"a\":1}", FrameIO.ReadFrame(stream));
            Assert.Equal("{\"b\":\"ñandú\"}", FrameIO.ReadFrame(stream));
            Assert.Null(FrameIO.ReadFrame(stream));
        }

        [Fact]
        public void WriteFrame_UsesFourByteLittleEndianLengthPrefix()
        {
            using var stream = new MemoryStream();
            FrameIO.WriteFrame(stream, "abc");
            byte[] bytes = stream.ToArray();

            Assert.Equal(4 + 3, bytes.Length);
            Assert.Equal(3, BitConverter.ToInt32(bytes, 0));
            Assert.Equal("abc", Encoding.UTF8.GetString(bytes, 4, 3));
        }

        [Fact]
        public void ReadFrame_TruncatedPayload_ThrowsEndOfStream()
        {
            using var stream = new MemoryStream();
            FrameIO.WriteFrame(stream, "abcdef");
            stream.SetLength(6); // header + 2 of 6 payload bytes
            stream.Position = 0;

            Assert.Throws<EndOfStreamException>(() => FrameIO.ReadFrame(stream));
        }

        [Fact]
        public void ReadFrame_InvalidLength_ThrowsInvalidData()
        {
            using var stream = new MemoryStream(new byte[] { 0xFF, 0xFF, 0xFF, 0x7F });
            Assert.Throws<InvalidDataException>(() => FrameIO.ReadFrame(stream));
        }

        [Fact]
        public void ReadFrame_EmptyStream_ReturnsNull()
        {
            using var stream = new MemoryStream();
            Assert.Null(FrameIO.ReadFrame(stream));
        }
    }
}
