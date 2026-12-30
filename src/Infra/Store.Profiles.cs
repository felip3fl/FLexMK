using Microsoft.Data.Sqlite;

namespace Placar;

partial class Store
{
    static void ImportProfiles(SqliteCommand cmd)
    {
        cmd.Parameters.Clear();
        cmd.CommandText = "CREATE TABLE IF NOT EXISTS profiles(key TEXT PRIMARY KEY,name TEXT NOT NULL,favorite TEXT NOT NULL)";
        cmd.ExecuteNonQuery();
        cmd.CommandText = "SELECT DISTINCT json_extract(j.value,'$.Alias') FROM matches m,json_each(m.players) j";
        List<string> names = [];
        using (var reader = cmd.ExecuteReader())
            while (reader.Read())
                if (!reader.IsDBNull(0))
                    names.Add(reader.GetString(0).Trim());
        foreach (var name in names.Where(n => n.Length > 0))
        {
            cmd.Parameters.Clear();
            cmd.CommandText = "INSERT OR IGNORE INTO profiles VALUES($key,$name,'')";
            cmd.Parameters.AddWithValue("$key", Profile.Key(name));
            cmd.Parameters.AddWithValue("$name", name);
            cmd.ExecuteNonQuery();
        }
    }

    public List<Profile> Profiles()
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT name,favorite FROM profiles ORDER BY key";
        using var reader = cmd.ExecuteReader();
        List<Profile> profiles = [];
        while (reader.Read())
            profiles.Add(new(reader.GetString(0), reader.GetString(1)));
        return profiles;
    }

    public void SaveProfile(string name, string favorite, bool edit = false)
    {
        name = RegistrationRules.ValidateProfile(name, favorite);
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = edit ? "UPDATE profiles SET favorite=$favorite WHERE key=$key" : "INSERT INTO profiles VALUES($key,$name,$favorite) ON CONFLICT(key) DO NOTHING";
        cmd.Parameters.AddWithValue("$key", Profile.Key(name));
        if (!edit)
            cmd.Parameters.AddWithValue("$name", name);
        cmd.Parameters.AddWithValue("$favorite", favorite);
        if (cmd.ExecuteNonQuery() != 1)
            throw new InvalidDataException("Este jogador já está cadastrado.");
    }
}
