using System.IO.Compression;
using System.Xml.Linq;

namespace FLexMK;

internal static class Spreadsheet
{
    public static IEnumerable<(string, Player[])> Read()
    {
        using var zip = ZipFile.OpenRead(Path.Combine(AppContext.BaseDirectory, "Material", "Mario Kart 64.xlsx"));
        XElement Load(string part)
        {
            using var stream = zip.GetEntry("xl/" + part + ".xml").Open();
            return XElement.Load(stream);
        }

        XNamespace ns = Load("workbook").Name.Namespace;
        var strings = Load("sharedStrings").Elements(ns + "si").Select(x => x.Value).ToArray();
        int index = 0;
        foreach (var sheet in Load("workbook").Descendants(ns + "sheet"))
        {
            var cells = Load("worksheets/sheet" + (++index)).Descendants(ns + "c").Where(x => x.Element(ns + "v") != null).ToDictionary(x => (string)x.Attribute("r"), x => x.Element(ns + "v").Value);
            var list = new List<Player>();
            foreach (char col in "BCDE")
            {
                if (!cells.TryGetValue(col + "1", out var key))
                    continue;
                var name = strings[int.Parse(key)];
                if (name == "partidas")
                    break;
                int Get(int row) => int.Parse(cells[col + row.ToString()]);
                list.Add(new("Não identificado", name, Get(2), Get(3), Get(4)));
            }

            var players = list.ToArray();
            foreach (var score in Ranking.Calculate(players))
            {
                var col = "BCDE"[list.IndexOf(score.Player)];
                if (score.Points != int.Parse(cells[col + "12"]))
                    throw new InvalidDataException("Total divergente na aba " + index);
            }

            yield return ((string)sheet.Attribute("name"), players);
        }
    }
}
