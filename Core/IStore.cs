namespace Placar;

public interface IStore
{
    void Init();
    List<Profile> Profiles();
    void SaveProfile(string name, string favorite, bool edit = false);
    List<Match> History();
    long Add(byte[] photo, string name);
    byte[] Photo(long id);
    void Save(long id, Player[] players);
}
