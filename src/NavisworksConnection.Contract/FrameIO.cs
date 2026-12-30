#nullable enable
using System;
using System.IO;
using System.Text;

namespace NavisworksConnection.Contract
{
    /// <summary>
    /// Length-prefixed UTF-8 JSON framing used on the named pipe: a 4-byte little-endian
    /// length followed by the UTF-8 JSON payload.
    /// </summary>
    public static class FrameIO
    {
        /// <summary>Maximum accepted frame size (64 MB).</summary>
        public const int MaxFrameBytes = 64 * 1024 * 1024;

        /// <summary>Writes one frame and flushes the stream.</summary>
        public static void WriteFrame(Stream stream, string json)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            if (json == null) throw new ArgumentNullException(nameof(json));

            byte[] payload = Encoding.UTF8.GetBytes(json);
            if (payload.Length > MaxFrameBytes)
            {
                throw new InvalidOperationException("Frame exceeds the maximum size of " + MaxFrameBytes + " bytes.");
            }

            byte[] header = BitConverter.GetBytes(payload.Length);
            stream.Write(header, 0, header.Length);
            stream.Write(payload, 0, payload.Length);
            stream.Flush();
        }

        /// <summary>
        /// Reads one frame. Returns <c>null</c> when the stream ends before a new frame starts
        /// (clean disconnect); throws <see cref="EndOfStreamException"/> on a truncated frame.
        /// </summary>
        public static string? ReadFrame(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));

            byte[] header = new byte[4];
            if (!ReadExactly(stream, header, 4, allowEofAtStart: true))
            {
                return null;
            }

            int length = BitConverter.ToInt32(header, 0);
            if (length < 0 || length > MaxFrameBytes)
            {
                throw new InvalidDataException("Invalid frame length: " + length + ".");
            }

            byte[] payload = new byte[length];
            ReadExactly(stream, payload, length, allowEofAtStart: false);
            return Encoding.UTF8.GetString(payload);
        }

        private static bool ReadExactly(Stream stream, byte[] buffer, int count, bool allowEofAtStart)
        {
            int read = 0;
            while (read < count)
            {
                int n = stream.Read(buffer, read, count - read);
                if (n <= 0)
                {
                    if (allowEofAtStart && read == 0)
                    {
                        return false;
                    }

                    throw new EndOfStreamException("Unexpected end of stream while reading a frame.");
                }

                read += n;
            }

            return true;
        }
    }
}
