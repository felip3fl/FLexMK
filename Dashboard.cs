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
    readonly Grid root=new(){ColumnSpacing=24,Padding=new(24,16,24,20)};
    readonly StackPanel panel=new(){Spacing=15};
    readonly ListView history=new();
    readonly TextBlock status=Label("",15);
    readonly StackPanel result=new(){Spacing=7};
    readonly StackPanel inputs=new(){Spacing=7};
    readonly Grid columns=new(){ColumnSpacing=8,RowSpacing=6};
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
        Grid.SetRow(root,1);
        layout.Children.Add(titleBar);
        layout.Children.Add(root);
        Content=layout;
        SetTitleBar(titleBar);
        root.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star),MinWidth=212,MaxWidth=340});
        root.ColumnDefinitions.Add(new(){Width=new GridLength(3,GridUnitType.Star)});
        var sidebar=new Grid{RowSpacing=12};
        sidebar.RowDefinitions.Add(new(){Height=GridLength.Auto});
        sidebar.RowDefinitions.Add(new());
        sidebar.RowDefinitions.Add(new(){Height=GridLength.Auto});
        var actions=new StackPanel{Spacing=10};
        var footer=Label("Dados salvos neste computador",13);
        Grid.SetRow(history,1);
        Grid.SetRow(footer,2);
        sidebar.Children.Add(actions);
        sidebar.Children.Add(history);
        sidebar.Children.Add(footer);
        var scroll=new ScrollViewer{Content=panel,HorizontalContentAlignment=HorizontalAlignment.Stretch,
            HorizontalScrollMode=ScrollMode.Enabled,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};
        Grid.SetColumn(scroll,1);
        scroll.SizeChanged+=(_,e)=>panel.Width=e.NewSize.Width;
        root.Children.Add(sidebar);
        root.Children.Add(scroll);
        actions.Children.Add(Label("KART   /   64",30));
        void AddAction(string text,RoutedEventHandler handler){
            var button=ActionButton(text,handler);
            button.HorizontalAlignment=HorizontalAlignment.Stretch;
            button.Height=42;
            button.CornerRadius=new(8);
            actions.Children.Add(button);
        }
        AddAction("Abrir foto ou print",async (_,_)=>await Run(Pick));
        AddAction("Cadastrar jogador",async (_,_)=>await Run(Register));
        actions.Children.Add(Label("Histórico",21));
        root.SizeChanged+=(_,e)=>{
            bool compact=e.NewSize.Width<980;
            root.Padding=compact?new(12):new(24,16,24,20);
            root.ColumnSpacing=compact?12:24;
            photo.MaxHeight=Math.Clamp(e.NewSize.Height*0.35,180,480);
        };
        panel.Children.Add(Label("Placar da partida",30));
        panel.Children.Add(result);
        panel.Children.Add(status);
        panel.Children.Add(photo);
        panel.Children.Add(inputs);
        history.SelectionChanged+=async (_,_)=>{
            if(!loading && history.SelectedItem is Match match) await Run(()=>Show(match));
        };
        count.SelectionChanged+=(_,_)=>ArrangeInputs();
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
        columns.Children.Clear();
        columns.ColumnDefinitions.Clear();
        fields.Clear();
        panel.MinWidth=result.MinWidth=columns.MinWidth=0;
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
        status.Text=valid?"Confira os jogadores, personagens e colocações antes de salvar.":"Leitura incompleta. Tire outra foto de frente, com o placar inteiro, ou preencha os campos abaixo.";
        count.SelectedIndex=players.Length>=2?players.Length-2:2;
        inputs.Children.Add(count);
        inputs.Children.Add(columns);
        for(int i=0;i<4;i++){
            var p=players.ElementAtOrDefault(i)??new("","",-1,-1,-1);
            bool uniqueRead=match.Players==null && CharacterName(p.Character) is string detected &&
                players.Count(x=>CharacterName(x.Character)==detected)==1;
            AddColumn(p,uniqueRead);
        }
        ArrangeInputs();
        inputs.Children.Add(ActionButton("Salvar placar",async (_,_)=>await Run(Save)));
    }
    async Task Save(){
        var players=fields.Take(count.SelectedIndex+2).Select(entry=>{
            int Number(int j){
                double value=entry.Counts[j].Value;
                if(!double.IsInteger(value) || value<0 || value>999)
                    throw new InvalidDataException("Preencha as colocações com números inteiros de 0 a 999.");
                return (int)value;
            }
            return new Player(CharacterName((string)entry.Character.SelectedItem)??"Não identificado",SelectedProfile(entry)?.Name??"",Number(0),Number(1),count.SelectedIndex==0?0:Number(2));
        }).ToArray();
        Ranking.Calculate(players);
        await Task.Run(()=>store.Save(current,players));
        await Refresh(current);
        status.Text="Placar salvo neste computador.";
    }
    static void Cell(Grid grid,FrameworkElement element,int row,int column){
        Grid.SetRow(element,row);
        Grid.SetColumn(element,column);
        grid.Children.Add(element);
    }
    static void SetupTable(Grid grid,int players,params string[] labels){
        grid.Children.Clear();
        grid.RowDefinitions.Clear();
        grid.ColumnDefinitions.Clear();
        grid.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        for(int i=0;i<players;i++)grid.ColumnDefinitions.Add(new());
        for(int i=0;i<labels.Length;i++){
            grid.RowDefinitions.Add(new(){Height=GridLength.Auto});
            if(labels[i]=="")continue;
            var label=Label(labels[i],14);
            label.VerticalAlignment=VerticalAlignment.Center;
            label.Opacity=0.8;
            Cell(grid,label,i,0);
        }
    }
    void Display(Player[] players){
        var scores=Ranking.Calculate(players);
        result.Children.Clear();
        var winners=scores.Where(s=>s.Points==scores[0].Points).Select(s=>s.Player.Name).ToArray();
        var title=Label((winners.Length>1?"Empate  ·  ":"Vitória  ·  ")+string.Join(" e ",winners)+"   /   "+scores[0].Points+" pts",25);
        title.Foreground=new SolidColorBrush(Color.FromArgb(255,255,208,87));
        result.Children.Add(title);
        string[] medals=["🥇","🥈","🥉","🔴"];
        var weights=scores[0].Placements.Select((place,i)=>$"{medals[i]} × {place.Weight}");
        result.Children.Add(Label($"{players.Sum(p=>p.First)} corridas     •     "+string.Join("      ",weights),14));
        Color[] colors=[
            Color.FromArgb(255,255,208,87), Color.FromArgb(255,207,216,228),
            Color.FromArgb(255,232,161,100), Color.FromArgb(255,255,113,113)
        ];
        var grid=new Grid{ColumnSpacing=8,RowSpacing=5};
        result.MinWidth=158*scores.Length;
        panel.MinWidth=Math.Max(columns.MinWidth,result.MinWidth);
        for(int i=0;i<4+colors.Length;i++)grid.RowDefinitions.Add(new(){Height=GridLength.Auto});
        result.Children.Add(grid);
        bool usesFavorite=false;
        foreach(var s in scores){
            int column=grid.ColumnDefinitions.Count;
            grid.ColumnDefinitions.Add(new());
            var p=s.Player;
            var name=CharacterName(p.Character);
            bool favorite=name==null && !string.IsNullOrWhiteSpace(p.Alias);
            if(favorite)name=CharacterName(profiles.FirstOrDefault(x=>Profile.Key(x.Name)==Profile.Key(p.Alias))?.Favorite);
            usesFavorite|=favorite && name!=null;
            var card=new Border{CornerRadius=new(10),
                Background=new SolidColorBrush(Color.FromArgb(155,17,23,36))};
            Grid.SetRowSpan(card,grid.RowDefinitions.Count);
            Cell(grid,card,0,column);
            void Line(int row,string text,int size,bool highlight=false){
                var label=Label(text,size);
                label.TextAlignment=TextAlignment.Center;
                label.VerticalAlignment=VerticalAlignment.Center;
                label.Margin=new(4,3,4,3);
                if(highlight)label.Foreground=title.Foreground;
                Cell(grid,label,row,column);
            }
            var portrait=Portrait(name);
            portrait.Margin=new(6,12,6,0);
            portrait.SizeChanged+=(_,e)=>portrait.Height=Math.Clamp(e.NewSize.Width*0.75,80,180);
            Cell(grid,portrait,0,column);
            Line(1,name==null?"Não identificado":name+(favorite?" *":""),16);
            Line(2,string.IsNullOrWhiteSpace(p.Alias)?"Sem jogador":p.Name,15);
            Line(3,$"{s.Points} pts",22,s.Points==scores[0].Points);
            for(int i=0;i<s.Placements.Length;i++){
                var place=s.Placements[i];
                var unit=place.Points==1?"ponto":"pontos";
                var text=Label($"{medals[i]}   {place.Points} {unit}  ({place.Count}×)",14);
                Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(text,$"{i+1}º lugar, {place.Points} {unit}, {place.Count} ocorrências");
                text.TextAlignment=TextAlignment.Center;
                text.Foreground=new SolidColorBrush(colors[i]);
                text.Margin=new(4,3,4,i==3?12:3);
                Cell(grid,text,4+i,column);
            }
        }
        if(usesFavorite)result.Children.Add(Label("* Personagem preferido. A partida não informa qual foi usado.",13));
    }
    static string CharacterName(string value)=>Profile.CharacterName(value);
    static Grid Portrait(string name){
        var frame=new Grid{Height=94};
        if(name==null)frame.Children.Add(new SymbolIcon(Symbol.Contact));
        else{
            var path=Path.Combine(AppContext.BaseDirectory,"Personagens",name+".png");
            frame.Children.Add(new Image{Source=new BitmapImage(new Uri(path)),Stretch=Stretch.Uniform});
        }
        return frame;
    }
}


