using System.IO.Compression;
using System.Xml.Linq;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Placar;

record Player(string Character,string Alias,int First,int Second,int Third)
{
    public string Name => string.IsNullOrWhiteSpace(Alias) ? Character : Profile.Key(Alias);
}
record Placement(int Count,int Weight)
{
    public int Points=>Count*Weight;
}
record Score(Player Player,int Fourth)
{
    public Placement[] Placements {get;}=[
        new(Player.First,9),new(Player.Second,6),new(Player.Third,3),new(Fourth,1)
    ];
    public int Points=>Placements.Sum(place=>place.Points);
}

static class Ranking
{
    public static Score[] Calculate(Player[] players)
    {
        int races = players.Sum(p=>p.First);
        if(players.Length is <2 or >4 || races<=0 || players.Sum(p=>p.Second)!=races ||
           players.Sum(p=>p.Third)!=(players.Length==2 ? 0 : races))
            throw new InvalidDataException("Confira os totais de cada colocação.");
        return players.Select(p=>{
            int last = races-p.First-p.Second-p.Third;
            if(last<0 || (players.Length<4 && last!=0) || Math.Min(p.First,Math.Min(p.Second,p.Third))<0)
                throw new InvalidDataException("Confira as colocações de "+p.Name);
            return new Score(p,last);
        }).OrderByDescending(s=>s.Points).ToArray();
    }
}

static class Spreadsheet
{
    public static IEnumerable<(string,Player[])> Read()
    {
        using var zip=ZipFile.OpenRead(Path.Combine(AppContext.BaseDirectory,"Material","Mario Kart 64.xlsx"));
        XElement Load(string part){
            using var stream=zip.GetEntry("xl/"+part+".xml").Open();
            return XElement.Load(stream);
        }
        XNamespace ns=Load("workbook").Name.Namespace;
        var strings=Load("sharedStrings").Elements(ns+"si").Select(x=>x.Value).ToArray();
        int index=0;
        foreach(var sheet in Load("workbook").Descendants(ns+"sheet")){
            var cells=Load("worksheets/sheet"+(++index)).Descendants(ns+"c")
                .Where(x=>x.Element(ns+"v")!=null).ToDictionary(x=>(string)x.Attribute("r"),x=>x.Element(ns+"v").Value);
            var list=new List<Player>();
            foreach(char col in "BCDE"){
                if(!cells.TryGetValue(col+"1",out var key)) continue;
                var name=strings[int.Parse(key)];
                if(name=="partidas") break;
                int Get(int row)=>int.Parse(cells[col+row.ToString()]);
                list.Add(new("Não identificado",name,Get(2),Get(3),Get(4)));
            }
            var players=list.ToArray();
            foreach(var score in Ranking.Calculate(players)){
                var col="BCDE"[list.IndexOf(score.Player)];
                if(score.Points!=int.Parse(cells[col+"12"])) throw new InvalidDataException("Total divergente na aba "+index);
            }
            yield return ((string)sheet.Attribute("name"),players);
        }
    }
}

record Match(long Id,string Title,Player[] Players,bool HasPhoto)
{
    public override string ToString()=>Title+(Players==null?"  ·  Pendente":"");
}
sealed partial class Store(string path)
{
    SqliteConnection Open(){
        var connection=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=path}.ToString());
        connection.Open();
        return connection;
    }
    public void Init(){
        SQLitePCL.Batteries_V2.Init();
        using var db=Open();
        using var tx=db.BeginTransaction();
        using var cmd=db.CreateCommand();
        cmd.Transaction=tx;
        cmd.CommandText="CREATE TABLE IF NOT EXISTS matches(id INTEGER PRIMARY KEY, title TEXT, sheet TEXT UNIQUE, photo BLOB, players TEXT)";
        cmd.ExecuteNonQuery();
        foreach(var (title,players) in Spreadsheet.Read()){
            cmd.Parameters.Clear();
            cmd.CommandText="INSERT OR IGNORE INTO matches(title,sheet,players) VALUES('Excel · '||$s,$s,$p)";
            cmd.Parameters.AddWithValue("$s",title);
            cmd.Parameters.AddWithValue("$p",JsonSerializer.Serialize(players));
            cmd.ExecuteNonQuery();
        }
        ImportProfiles(cmd);
        tx.Commit();
    }
    public long Add(byte[] photo,string name){
        using var db=Open();
        using var cmd=db.CreateCommand();
        cmd.CommandText="INSERT INTO matches(title,photo) VALUES($t,$b) RETURNING id";
        cmd.Parameters.AddWithValue("$t",DateTime.Now.ToString("dd/MM/yy HH:mm")+" · "+name);
        cmd.Parameters.AddWithValue("$b",photo);
        return (long)cmd.ExecuteScalar();
    }
    public byte[] Photo(long id){
        using var db=Open();
        using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT photo FROM matches WHERE id=$id";
        cmd.Parameters.AddWithValue("$id",id);
        return (byte[])cmd.ExecuteScalar();
    }
    public void Save(long id,Player[] players){
        var names=Profiles().Select(p=>p.Name).ToHashSet();
        if(players.Any(p=>!names.Contains(p.Alias)))
            throw new InvalidDataException("Selecione um jogador cadastrado em cada coluna.");
        if(players.Select(p=>Profile.Key(p.Alias)).Distinct().Count()!=players.Length)
            throw new InvalidDataException("Selecione jogadores diferentes em cada coluna.");
        var characters=players.Select(p=>Profile.CharacterName(p.Character)).Where(c=>c!=null).ToArray();
        if(characters.Distinct().Count()!=characters.Length)
            throw new InvalidDataException("Selecione personagens diferentes em cada coluna.");
        using var db=Open();
        using var cmd=db.CreateCommand();
        cmd.CommandText="UPDATE matches SET players=$p WHERE id=$id AND photo IS NOT NULL";
        cmd.Parameters.AddWithValue("$id",id);
        cmd.Parameters.AddWithValue("$p",JsonSerializer.Serialize(players));
        cmd.ExecuteNonQuery();
    }
    public List<Match> History(){
        using var db=Open();
        using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT id,title,players,photo IS NOT NULL FROM matches ORDER BY id DESC";
        using var reader=cmd.ExecuteReader();
        List<Match> result=[];
        while(reader.Read()) result.Add(new(reader.GetInt64(0),reader.GetString(1),
            reader.IsDBNull(2)?null:JsonSerializer.Deserialize<Player[]>(reader.GetString(2)),reader.GetBoolean(3)));
        return result;
    }
}
record Profile(string Name,string Favorite)
{
    public static readonly string[] Characters=["Mario","Luigi","Peach","Toad","Yoshi","Donkey Kong","Wario","Bowser"];
    public static string Key(string name)=>name.Trim().Normalize().ToUpperInvariant();
    public static string CharacterName(string value){
        var name=value?.Trim();
        if(string.Equals(name,"DK",StringComparison.OrdinalIgnoreCase))return "Donkey Kong";
        return Characters.FirstOrDefault(c=>c.Equals(name,StringComparison.OrdinalIgnoreCase));
    }
}

partial class Store
{
    static void ImportProfiles(SqliteCommand cmd){
        cmd.Parameters.Clear();
        cmd.CommandText="CREATE TABLE IF NOT EXISTS profiles(key TEXT PRIMARY KEY,name TEXT NOT NULL,favorite TEXT NOT NULL)";
        cmd.ExecuteNonQuery();
        cmd.CommandText="SELECT DISTINCT json_extract(j.value,'$.Alias') FROM matches m,json_each(m.players) j";
        List<string> names=[];
        using(var reader=cmd.ExecuteReader())
            while(reader.Read())if(!reader.IsDBNull(0))names.Add(reader.GetString(0).Trim());
        foreach(var name in names.Where(n=>n.Length>0)){
            cmd.Parameters.Clear();
            cmd.CommandText="INSERT OR IGNORE INTO profiles VALUES($key,$name,'')";
            cmd.Parameters.AddWithValue("$key",Profile.Key(name));
            cmd.Parameters.AddWithValue("$name",name);
            cmd.ExecuteNonQuery();
        }
    }
    public List<Profile> Profiles(){
        using var db=Open();
        using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT name,favorite FROM profiles ORDER BY key";
        using var reader=cmd.ExecuteReader();
        List<Profile> profiles=[];
        while(reader.Read())profiles.Add(new(reader.GetString(0),reader.GetString(1)));
        return profiles;
    }
    public void SaveProfile(string name,string favorite,bool edit=false){
        name=name.Trim();
        if(name.Length==0)throw new InvalidDataException("Informe o nome do jogador.");
        if(favorite!=""&&!Profile.Characters.Contains(favorite))throw new InvalidDataException("Personagem inválido.");
        using var db=Open();
        using var cmd=db.CreateCommand();
        cmd.CommandText=edit?"UPDATE profiles SET favorite=$favorite WHERE key=$key":
            "INSERT INTO profiles VALUES($key,$name,$favorite) ON CONFLICT(key) DO NOTHING";
        cmd.Parameters.AddWithValue("$key",Profile.Key(name));
        if(!edit)cmd.Parameters.AddWithValue("$name",name);
        cmd.Parameters.AddWithValue("$favorite",favorite);
        if(cmd.ExecuteNonQuery()!=1)throw new InvalidDataException("Este jogador já está cadastrado.");
    }
}

