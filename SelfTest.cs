namespace Placar;

static class SelfTest
{
    public static async Task Run(){
        foreach(var character in Profile.Characters){
            var file=Path.Combine(AppContext.BaseDirectory,"Personagens",character+".png");
            using var stream=File.OpenRead(file).AsRandomAccessStream();
            var decoder=await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(stream);
            if(decoder.PixelHeight==0 || decoder.PixelWidth==0)
                throw new Exception("Imagem inválida para "+character);
        }
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".db");
        try{
            var store=new Store(path);
            store.Init();
            store.Init();
            var history=store.History();
            if(history.Count!=17 || history.Sum(m=>m.Players.Length)!=63)
                throw new Exception("Importação divergente: "+history.Sum(m=>m.Players.Length));
            void Reject(Action action){
                try{action();}catch(InvalidDataException){return;}
                throw new Exception("Validação de cadastro ausente");
            }
            var imported=history.SelectMany(m=>m.Players).Select(p=>Profile.Key(p.Alias)).Distinct().Count();
            if(store.Profiles().Count!=imported)throw new Exception("Cadastro histórico divergente");
            store.SaveProfile("Teste","Mario");
            Reject(()=>store.SaveProfile(" TESTE ",""));
            Reject(()=>store.SaveProfile(" ",""));
            store.SaveProfile("Teste","Yoshi",true);
            store.Init();
            if(store.Profiles().Single(p=>p.Name=="Teste").Favorite!="Yoshi")throw new Exception("Preferência perdida");
            var four=Ranking.Calculate(history.Single(m=>m.Title.EndsWith("26 04 04")).Players);
            if(four[0].Fourth!=1 || four[0].Points!=115 || four.Sum(s=>s.Fourth)!=20)
                throw new Exception("Quarto lugar incorreto");
            foreach(var file in Directory.GetFiles("Material","*.heic").Concat(Directory.GetFiles(".","sample.*"))){
                var original=await File.ReadAllBytesAsync(file);
                var id=store.Add(original,file);
                if(!original.SequenceEqual(store.Photo(id)))throw new Exception("Foto alterada");
                var players=await PhotoReader.Read(await PhotoReader.Decode(original));
                var ranking=Ranking.Calculate(players);
                if(!ranking.Select(s=>s.Player.Name).SequenceEqual(["Yoshi","Toad","Wario"]) ||
                   !ranking.Select(s=>s.Points).SequenceEqual([42,36,30]))throw new Exception("Leitura divergente "+file);
                players[0]=players[0] with {Alias="Teste"};
                Reject(()=>store.Save(id,players));
                players[1]=players[1] with {Alias="Teste"};
                players[2]=players[2] with {Alias=store.Profiles()[0].Name};
                Reject(()=>store.Save(id,players));
                players[1]=players[1] with {Alias=store.Profiles()[1].Name};
                store.Save(id,players);
                if(!store.History().First().Players.SequenceEqual(players))throw new Exception("Erro ao salvar");
            }
            File.WriteAllText("test.log","OK");
        }finally{
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(path);
        }
    }
}

