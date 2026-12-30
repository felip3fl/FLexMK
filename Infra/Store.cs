using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Placar;

public sealed partial class Store(string path) : IStore
{
    SqliteConnection Open()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path }.ToString());
        connection.Open();
        return connection;
    }

    public void Init()
    {
        SQLitePCL.Batteries_V2.Init();
        using var db = Open();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "CREATE TABLE IF NOT EXISTS matches(id INTEGER PRIMARY KEY, title TEXT, sheet TEXT UNIQUE, photo BLOB, players TEXT)";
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

    public long Add(byte[] photo, string name)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "INSERT INTO matches(title,photo) VALUES($t,$b) RETURNING id";
        cmd.Parameters.AddWithValue("$t", DateTime.Now.ToString("dd/MM/yy HH:mm") + " · " + name);
        cmd.Parameters.AddWithValue("$b", photo);
        return (long)cmd.ExecuteScalar();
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
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT id,title,players,photo IS NOT NULL FROM matches ORDER BY id DESC";
        using var reader = cmd.ExecuteReader();
        List<Match> result = [];
        while (reader.Read())
            result.Add(new(reader.GetInt64(0), reader.GetString(1), reader.IsDBNull(2) ? null : JsonSerializer.Deserialize<Player[]>(reader.GetString(2)), reader.GetBoolean(3)));
        return result;
    }
}
