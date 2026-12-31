using System.Diagnostics;

namespace FLexMK;

public static class PhotoDecoder
{
    public static async Task<byte[]> Decode(byte[] data)
    {
        if (data.Length < 12)
            return data;
        bool webp = data.AsSpan(0, 4).SequenceEqual("RIFF"u8) && data.AsSpan(8, 4).SequenceEqual("WEBP"u8);
        if (!webp && !data.AsSpan(4, 4).SequenceEqual("ftyp"u8))
            return data;
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + (webp ? ".webp" : ".heic"));
        try
        {
            await File.WriteAllBytesAsync(path, data);
            var info = new ProcessStartInfo("ffmpeg.exe")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                ArgumentList =
                {
                    "-nostdin",
                    "-loglevel",
                    "error",
                    "-protocol_whitelist",
                    "file",
                    "-f",
                    webp ? "webp_pipe" : "mov",
                    "-i",
                    path,
                    "-frames:v",
                    "1",
                    "-c:v",
                    "png",
                    "-f",
                    "image2pipe",
                    "pipe:1"
                }
            };
            using var process = Process.Start(info);
            using var buffer = new MemoryStream();
            await process.StandardOutput.BaseStream.CopyToAsync(buffer);
            await process.WaitForExitAsync();
            if (process.ExitCode != 0 || buffer.Length == 0)
                throw new InvalidDataException($"Falha ao ler {(webp ? "WebP" : "HEIC")} com FFmpeg.");
            return buffer.ToArray();
        }
        finally
        {
            File.Delete(path);
        }
    }
}
