using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace FLexMK;

public sealed partial class Store(string path) : IStore
{
    SqliteConnection Open(bool withPhotos = false)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = !withPhotos }.ToString());
        connection.Open();
        if (!withPhotos)
            return connection;
        using var attach = connection.CreateCommand();
        attach.CommandText = "ATTACH DATABASE $path AS photos";
        attach.Parameters.AddWithValue("$path", path + ".photos");
        attach.ExecuteNonQuery();
        return connection;
    }

    public void Init()
    {
        SQLitePCL.Batteries_V2.Init();
        using var db = Open(withPhotos: true);
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "CREATE TABLE IF NOT EXISTS matches(id INTEGER PRIMARY KEY, title TEXT, sheet TEXT UNIQUE, photo BLOB, players TEXT)";
        cmd.ExecuteNonQuery();
        cmd.CommandText = "CREATE TABLE IF NOT EXISTS photos.readings(id INTEGER PRIMARY KEY, title TEXT, detected TEXT, preview BLOB)";
        cmd.ExecuteNonQuery();
        foreach (var(title, players)in Spreadsheet.Read())
        {
            cmd.Parameters.Clear();
            cmd.CommandText = "INSERT OR IGNORE INTO matches(title,sheet,players) VALUES('Excel · '||$s,$s,$p)";
            cmd.Parameters.AddWithValue("$s", title);
            cmd.Parameters.AddWithValue("$p", JsonSerializer.Serialize(players));
            cmd.ExecuteNonQuery();
        }

        ImportProfiles(cmd);
        tx.Commit();
    }

    public long Add(byte[] photo, string name, MatchDate date, Player[] detected = null, byte[] preview = null)
    {
        using var db = Open(withPhotos: true);
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT INTO matches(title,photo) VALUES($t,$b) RETURNING id";
        cmd.Parameters.AddWithValue("$t", date.ToString() + " · " + name);
        cmd.Parameters.AddWithValue("$b", photo);
        var id = (long)cmd.ExecuteScalar();
        cmd.Parameters.Clear();
        cmd.CommandText = "INSERT OR REPLACE INTO photos.readings SELECT id,title,$detected,$preview FROM matches WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.Parameters.AddWithValue("$detected", detected == null ? DBNull.Value : JsonSerializer.Serialize(detected));
        cmd.Parameters.AddWithValue("$preview", preview == null || ReferenceEquals(photo, preview) ? DBNull.Value : preview);
        cmd.ExecuteNonQuery();
        tx.Commit();
        return id;
    }

    public async Task<byte[]> LoadPreview(long id)
    {
        using var db = Open(withPhotos: true);
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT preview FROM matches JOIN photos.readings USING(id,title) WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        if (cmd.ExecuteScalar() is byte[] preview)
            return preview;

        var original = Photo(id);
        var decoded = await PhotoDecoder.Decode(original);
        if (ReferenceEquals(original, decoded))
            return original;

        cmd.CommandText = """
            INSERT INTO photos.readings(id,title,preview) SELECT id,title,$preview FROM matches WHERE id=$id
            ON CONFLICT(id) DO UPDATE SET preview=excluded.preview, title=excluded.title,
                detected=CASE WHEN title=excluded.title THEN detected END
            """;
        cmd.Parameters.AddWithValue("$preview", decoded);
        cmd.ExecuteNonQuery();
        return decoded;
    }

    public byte[] Photo(long id)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT photo FROM matches WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        return (byte[])cmd.ExecuteScalar();
    }

    public void Save(long id, Player[] players)
    {
        RegistrationRules.ValidatePlayers(players, Profiles());
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "UPDATE matches SET players=$p WHERE id=$id AND photo IS NOT NULL";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.Parameters.AddWithValue("$p", JsonSerializer.Serialize(players));
        cmd.ExecuteNonQuery();
    }

    public List<Match> History()
    {
        using var db = Open(withPhotos: true);
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT id,title,players,photo IS NOT NULL,CASE WHEN players IS NULL THEN detected END
            FROM matches LEFT JOIN photos.readings USING(id,title) ORDER BY id DESC
            """;
        using var reader = cmd.ExecuteReader();
        List<Match> result = [];
        while (reader.Read())
            result.Add(new Match(reader.GetInt64(0), reader.GetString(1), ReadPlayers(2), reader.GetBoolean(3))
            {
                DetectedPlayers = ReadPlayers(4)
            });
        return result;

        Player[] ReadPlayers(int column) => reader.IsDBNull(column) ? null : JsonSerializer.Deserialize<Player[]>(reader.GetString(column));
    }
}
