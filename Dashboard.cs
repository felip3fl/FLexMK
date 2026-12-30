using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Pickers;
using Windows.UI;

namespace Placar;

sealed partial class Dashboard : Window
{
    readonly Store store;
    readonly StackPanel root=new(){Orientation=Orientation.Horizontal,Spacing=32,Padding=new(28)};
    readonly StackPanel panel=new(){Spacing=15,Width=650};
    readonly ListView history=new(){Width=295,Height=540};
    readonly TextBlock status=Label("",15);
    readonly StackPanel result=new(){Spacing=7};
    readonly StackPanel inputs=new(){Spacing=7};
    readonly Image photo=new(){MaxHeight=295,Stretch=Stretch.Uniform};

    readonly ComboBox count=new(){ItemsSource=new[]{"2 jogadores","3 jogadores","4 jogadores"},SelectedIndex=2};
    long current;
    bool loading;

    static TextBlock Label(string text,int size=16)=>new(){Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap};
    static Button ActionButton(string text,RoutedEventHandler handler){
        var button=new Button{Content=text,Padding=new(18,9,18,9)};
        button.Click+=handler;
        return button;
    }
    public Dashboard(){
        Title="Mario Kart 64  •  Placar local";
        ExtendsContentIntoTitleBar=true;
        SystemBackdrop=new DesktopAcrylicBackdrop();
        AppWindow.Resize(new(1120,880));
        var project=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../.."));
        var dir=File.Exists(Path.Combine(project,"Placar.csproj")) ? Path.Combine(project,"Dados") :
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PlacarKart");
        Directory.CreateDirectory(dir);
        store=new(Path.Combine(dir,"placar.db"));
        var layout=new Grid{
            RequestedTheme=ElementTheme.Dark,
            Background=new SolidColorBrush(Color.FromArgb(255,17,23,36)){Opacity=0.5}
        };
        layout.RowDefinitions.Add(new(){Height=GridLength.Auto});
        layout.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});
        var titleBar=new TitleBar{Title=Title};
        var scroll=new ScrollViewer{Content=root,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};
        Grid.SetRow(scroll,1);
        layout.Children.Add(titleBar);
        layout.Children.Add(scroll);
        Content=layout;
        SetTitleBar(titleBar);
        var sidebar=new StackPanel{Spacing=16};
        root.Children.Add(sidebar);
        root.Children.Add(panel);
        sidebar.Children.Add(Label("KART   /   64",30));
        sidebar.Children.Add(ActionButton("+   Abrir foto ou print",async (_,_)=>await Run(Pick)));
        sidebar.Children.Add(ActionButton("Cadastrar jogador",async (_,_)=>await Run(Register)));
        sidebar.Children.Add(Label("Histórico",21));
        sidebar.Children.Add(history);
        sidebar.Children.Add(Label("Dados salvos neste computador",13));
        panel.Children.Add(Label("Placar da partida",30));
        panel.Children.Add(result);
        panel.Children.Add(status);
        panel.Children.Add(photo);
        panel.Children.Add(inputs);
        history.SelectionChanged+=async (_,_)=>{
            if(!loading && history.SelectedItem is Match match) await Run(()=>Show(match));
        };
        count.SelectionChanged+=(_,_)=>{
            for(int i=0;i<fields.Count;i++)
                fields[i].Row.Visibility=i<count.SelectedIndex+2?Visibility.Visible:Visibility.Collapsed;
        };
        root.Loaded+=async (_,_)=>await Run(async ()=>{
            await Task.Run(store.Init);
            profiles=await Task.Run(store.Profiles);
            await Refresh(0);
        });
    }
    async Task Run(Func<Task> action){
        if(loading)return;
        loading=true;
        root.IsHitTestVisible=false;
        history.IsEnabled=false;
        try{await action();}
        catch(Exception ex){status.Text="Não foi possível concluir. "+ex.Message;}
        finally{loading=false;root.IsHitTestVisible=true;history.IsEnabled=true;}
    }
    async Task Refresh(long id){
        var list=await Task.Run(store.History);
        history.ItemsSource=list;
        var match=list.FirstOrDefault(m=>m.Id==id)??list.First();
        history.SelectedItem=match;
        history.ScrollIntoView(match);
        await Show(match);
    }
    async Task Pick(){
        var picker=new FileOpenPicker();
        WinRT.Interop.InitializeWithWindow.Initialize(picker,WinRT.Interop.WindowNative.GetWindowHandle(this));
        foreach(var ext in new[]{".png",".jpg",".jpeg",".jpge",".heic"})picker.FileTypeFilter.Add(ext);
        var file=await picker.PickSingleFileAsync();
        if(file==null)return;
        if(new Uri(file.Path).IsUnc)throw new InvalidDataException("Selecione um arquivo local.");
        var data=await File.ReadAllBytesAsync(file.Path);
        var name=file.Name;
        await Refresh(await Task.Run(()=>store.Add(data,name)));
    }
    async Task Show(Match match){
        current=match.Id;
        result.Children.Clear();
        inputs.Children.Clear();
        fields.Clear();
        photo.Source=null;
        status.Text=match.Title;
        var players=match.Players;
        if(players!=null) Display(players);
        if(!match.HasPhoto)return;
        status.Text="Abrindo imagem local…";
        var data=await Task.Run(()=>PhotoReader.Decode(store.Photo(match.Id)));
        var bitmap=new BitmapImage{DecodePixelWidth=1200};
        using(var stream=new MemoryStream(data).AsRandomAccessStream())await bitmap.SetSourceAsync(stream);
        photo.Source=bitmap;
        bool valid=players!=null;
        if(players==null){
            status.Text="Lendo as colocações…";
            try{
                players=await Task.Run(()=>PhotoReader.Read(data));
                Display(players);
                valid=true;
            }catch{players??=[];}
        }
        status.Text=valid?"Selecione os jogadores e confira as colocações antes de salvar.":"Leitura incompleta. Tire outra foto de frente, com o placar inteiro, ou preencha os campos abaixo.";
        count.SelectedIndex=players.Length>=2?players.Length-2:2;
        inputs.Children.Add(count);
        for(int i=0;i<4;i++){
            var p=players.ElementAtOrDefault(i)??new("","",-1,-1,-1);
            AddRow(i,p);
        }
        inputs.Children.Add(ActionButton("Salvar placar",async (_,_)=>await Run(Save)));
    }
    async Task Save(){
        var players=fields.Take(count.SelectedIndex+2).Select(entry=>{
            int Number(int j)=>int.TryParse(entry.Counts[j].Text,out int n)&&n>=0?n:throw new InvalidDataException("Preencha as colocações com números inteiros.");
            return new Player((string)entry.Character.SelectedItem,(string)entry.Person.SelectedItem??"",Number(0),Number(1),count.SelectedIndex==0?0:Number(2));
        }).ToArray();
        Ranking.Calculate(players);
        await Task.Run(()=>store.Save(current,players));
        await Refresh(current);
        status.Text="Placar salvo neste computador.";
    }
    void Display(Player[] players){
        var scores=Ranking.Calculate(players);
        result.Children.Clear();
        var winners=scores.Where(s=>s.Points==scores[0].Points).Select(s=>s.Player.Name).ToArray();
        var title=Label((winners.Length>1?"Empate  ·  ":"Vitória  ·  ")+string.Join(" e ",winners)+"   /   "+scores[0].Points+" pts",25);
        title.Foreground=new SolidColorBrush(Color.FromArgb(255,255,208,87));
        result.Children.Add(title);
        result.Children.Add(Label($"{players.Sum(p=>p.First)} corridas     •     1º × 9      2º × 6      3º × 3      4º × 1",14));
        foreach(var s in scores){
            var p=s.Player;
            var name=p.Name+(p.Alias==""?"":"  ("+p.Character+")");
            result.Children.Add(Label($"{s.Points,3} pts     {name}     ·     1º   {p.First}      2º   {p.Second}      3º   {p.Third}      4º   {s.Fourth}"));
        }
    }
}


