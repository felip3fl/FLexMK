using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using System.Runtime.InteropServices.WindowsRuntime;

namespace Placar;

public static class PhotoReader
{
    static readonly byte[] patterns = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "patterns.bin"));
    record Box(int X, int Y, int W, int H, double Confidence);
    public static async Task<Player[]> Read(byte[] data)
    {
        using var stream = new MemoryStream(data).AsRandomAccessStream();
        var decoder = await BitmapDecoder.CreateAsync(stream);
        const int width = 900;
        int height = (int)(900.0 * decoder.OrientedPixelHeight / decoder.OrientedPixelWidth);
        if (height > 2500 || height < 200)
            return [];
        var pixels = (await decoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, new BitmapTransform { ScaledWidth = width, ScaledHeight = (uint)height }, ExifOrientationMode.RespectExifOrientation, ColorManagementMode.DoNotColorManage)).DetachPixelData();
        byte[] gray = new byte[width * height];
        for (int i = 0; i < gray.Length; i++)
            gray[i] = Math.Max(pixels[4 * i], Math.Max(pixels[4 * i + 1], pixels[4 * i + 2]));
        return await new ScoreboardScan(gray, width, height).ReadPlayers();
    }

    private sealed class ScoreboardScan(byte[] gray, int width, int height)
    {
        double NormalizedCorrelation(int pattern, int x, int y, int w, int h, int step = 1)
        {
            if (x < 0 || y < 0 || x + w > width || y + h > height)
                return -1;
            double a = 0, b = 0, aa = 0, bb = 0, ab = 0, n = 0;
            for (int j = 0; j < 24; j += step)
            {
                int offset = (y + (2 * j + 1) * h / 48) * width + x;
                for (int i = 0; i < 16; i += step)
                {
                    int u = patterns[384 * pattern + j * 16 + i], v = gray[offset + (2 * i + 1) * w / 32];
                    a += u;
                    b += v;
                    aa += u * u;
                    bb += v * v;
                    ab += u * v;
                    n++;
                }
            }

            if (bb * n - b * b < 225 * n * n)
                return -1;
            return (ab * n - a * b) / Math.Sqrt((aa * n - a * a) * (bb * n - b * b));
        }

        List<Box> FindColumns()
        {
            List<Box> hits = [];
            for (int h = 48; h <= Math.Min(height / 2, 240); h += Math.Max(3, h / 20))
                for (int w = h * 6 / 10; w <= h * 11 / 10; w += Math.Max(3, h / 16))
                    ScanRows(hits, w, h);
            List<Box> columns = [];
            foreach (var box in hits.OrderByDescending(b => b.Confidence))
            {
                if (columns.Any(b => Math.Abs(b.X - box.X) < b.W))
                    continue;
                if (columns.Count > 0 && Math.Abs(columns[0].Y - box.Y) > columns[0].H / 2)
                    continue;
                columns.Add(box);
            }

            return columns;
        }

        void ScanRows(List<Box> hits, int w, int h)
        {
            for (int y = height / 5; y + h <= height; y += Math.Max(2, h / 35))
                ScanRow(hits, w, h, y);
        }

        void ScanRow(List<Box> hits, int w, int h, int y)
        {
            for (int x = 0; x + w * 3 / 2 < width; x += Math.Max(2, w / 30))
            {
                if (gray[(y + h / 6) * width + x + w * 85 / 100] < 115 || gray[(y + h / 2) * width + x + w * 85 / 100] < 105)
                    continue;
                if (NormalizedCorrelation(0, x, y, w, h, 3) < .40)
                    continue;
                double score = NormalizedCorrelation(0, x, y, w, h);
                if (score > .46)
                    hits.Add(new(x, y, w, h, score));
            }
        }

        public async Task<Player[]> ReadPlayers()
        {
            var columns = FindColumns();
            if (columns.Count is < 2 or > 4)
                return [];
            var engine = OcrEngine.TryCreateFromUserProfileLanguages();
            List<Player> players = [];
            foreach (var box in columns.OrderBy(b => b.X))
                players.Add(await ReadPlayer(box, engine));
            return players.ToArray();
        }

        async Task<string> Ocr(int x, int y, int w, int h, bool dark, OcrEngine engine)
        {
            if (engine == null)
                return "";
            byte[] bytes = new byte[240 * 108];
            Array.Fill(bytes, (byte)255);
            for (int j = 0; j < 80; j++)
                for (int i = 0; i < 200; i++)
                {
                    int k = (y + j * h / 80) * width + x + i * w / 200;
                    if (k >= 0 && k < gray.Length)
                        bytes[(j + 14) * 240 + 20 + i] = (byte)Math.Clamp((dark ? gray[k] - 70 : 210 - gray[k]) * 3, 0, 255);
                }

            using var bitmap = SoftwareBitmap.CreateCopyFromBuffer(bytes.AsBuffer(), BitmapPixelFormat.Gray8, 240, 108);
            return (await engine.RecognizeAsync(bitmap)).Text.Trim();
        }

        async Task<Player> ReadPlayer(Box box, OcrEngine engine)
        {
            int x = box.X, y = box.Y, w = box.W, h = box.H;
            int[] counts = new int[3];
            for (int row = 0; row < 3; row++)
            {
                int left = x + w * 122 / 100, top = y + row * h / 3;
                counts[row] = await ReadCount(left, top, w, h, engine);
            }

            var name = await ReadCharacter(x, y, w, h, engine);
            return new(name, "", counts[0], counts[1], counts[2]);
        }

        static IEnumerable<(int Scale, int Pattern, int X, int Y)> Candidates(int first, int last, int horizontal, int vertical, int step)
        {
            for (int scale = 85; scale <= 115; scale += 5)
                foreach (var offset in Offsets(horizontal, vertical, step, first, last))
                    yield return (scale, offset.Pattern, offset.X, offset.Y);
        }

        static IEnumerable<(int Pattern, int X, int Y)> Offsets(int horizontal, int vertical, int step, int first, int last)
        {
            for (int pattern = first; pattern <= last; pattern++)
                for (int x = -horizontal; x <= horizontal; x += step)
                    for (int y = -vertical; y <= vertical; y += step)
                        yield return (pattern, x, y);
        }

        async Task<int> ReadCount(int left, int top, int w, int h, OcrEngine engine)
        {
            double best = .53;
            int value = -1;
            foreach (var(scale, p, dx, dy)in Candidates(1, 3, w / 7, h / 14, 2))
            {
                var score = NormalizedCorrelation(p, left + dx, top + dy, w * 55 * scale / 10000, h * 32 / 100);
                if (score > best)
                {
                    best = score;
                    value = p;
                }
            }

            var digits = new string((await Ocr(left - w / 20, top, w * 65 / 100, h / 3, false, engine)).Where(char.IsAsciiDigit).ToArray());
            if (digits.Length == 2 && best < .76)
                value = int.Parse(digits);
            return value;
        }

        async Task<string> ReadCharacter(int x, int y, int w, int h, OcrEngine engine)
        {
            string name = await Ocr(x + w / 4, y - h / 3, w * 12 / 10, h / 3, true, engine);
            double confidence = .51;
            foreach (var(scale, p, dx, dy)in Candidates(4, 6, w / 5, h / 12, 1))
            {
                double score = NormalizedCorrelation(p, x + w * 3 / 10 + dx, y - h * 30 / 100 + dy, w * 11 * scale / 1000, h * 28 / 100);
                if (score > confidence)
                {
                    confidence = score;
                    name = new[]
                    {
                        "Wario",
                        "Yoshi",
                        "Toad"
                    }[p - 4];
                }
            }

            return name;
        }
    }
}
