using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Placar;

sealed partial class Dashboard
{
    List<Profile> profiles=[];
    record Entry(Border Preview,ComboBox Person,ComboBox Character,TextBox[] Counts);
    readonly List<Entry> fields=[];

    async Task Register(){
        var form=new StackPanel{Spacing=14,MinWidth=310};
        var mode=new ComboBox{Header="Cadastro",HorizontalAlignment=HorizontalAlignment.Stretch,
            ItemsSource=profiles.Select(p=>p.Name).Prepend("+ Novo jogador").ToArray(),SelectedIndex=0};
        var name=new TextBox{Header="Nome ou apelido",PlaceholderText="Como aparecerá no placar",MaxLength=32};
        var favorite=new ComboBox{Header="Personagem preferido (opcional)",HorizontalAlignment=HorizontalAlignment.Stretch,
            ItemsSource=Profile.Characters.Prepend("Sem preferência").ToArray(),SelectedIndex=0};
        var error=Label("",14);
        form.Children.Add(mode);
        form.Children.Add(name);
        form.Children.Add(favorite);
        form.Children.Add(error);
        var dialog=new ContentDialog{XamlRoot=root.XamlRoot,RequestedTheme=ElementTheme.Dark,Title="Jogadores",
            Content=form,PrimaryButtonText="Cadastrar",CloseButtonText="Cancelar"};
        mode.SelectionChanged+=(_,_)=>{
            var existing=profiles.ElementAtOrDefault(mode.SelectedIndex-1);
            name.IsReadOnly=existing!=null;
            name.Text=existing?.Name??"";
            favorite.SelectedIndex=Array.IndexOf(Profile.Characters,existing?.Favorite)+1;
            dialog.PrimaryButtonText=existing==null?"Cadastrar":"Salvar preferência";
            error.Text="";
        };
        dialog.PrimaryButtonClick+=async (_,args)=>{
            var deferral=args.GetDeferral();
            try{
                string input=name.Text,choice=favorite.SelectedIndex>0?(string)favorite.SelectedItem:"";
                bool edit=mode.SelectedIndex>0;
                await Task.Run(()=>store.SaveProfile(input,choice,edit));
            }catch(Exception ex){args.Cancel=true;error.Text=ex.Message;}
            finally{deferral.Complete();}
        };
        if(await dialog.ShowAsync()!=ContentDialogResult.Primary)return;
        profiles=await Task.Run(store.Profiles);
        foreach(var entry in fields) BindPlayers(entry,(string)entry.Person.SelectedItem??"");
        if(history.SelectedItem is Match {Players: not null} match)Display(match.Players);
        status.Text="Cadastro salvo. O jogador está disponível na lista do placar.";
    }

    void BindPlayers(Entry entry,string alias){
        entry.Person.ItemsSource=profiles.Select(p=>p.Name).ToArray();
        entry.Person.SelectedIndex=profiles.FindIndex(p=>Profile.Key(p.Name)==Profile.Key(alias));
    }

    void ArrangeInputs(){
        if(fields.Count==0 || count.SelectedIndex<0)return;
        int players=count.SelectedIndex+2;
        columns.MinWidth=104+144*players;
        panel.MinWidth=Math.Max(columns.MinWidth,result.MinWidth);
        SetupTable(columns,players,"","Personagem","Jogador","1º lugar","2º lugar",players==2?"":"3º lugar");
        for(int i=0;i<players;i++){
            var entry=fields[i];
            Cell(columns,entry.Preview,0,i+1);
            Cell(columns,entry.Character,1,i+1);
            Cell(columns,entry.Person,2,i+1);
            for(int j=0;j<Math.Min(players,3);j++)
                Cell(columns,entry.Counts[j],j+3,i+1);
        }
    }
    void AddColumn(Player p){
        var person=new ComboBox{HorizontalAlignment=HorizontalAlignment.Stretch,PlaceholderText="Jogador"};
        var character=new ComboBox{HorizontalAlignment=HorizontalAlignment.Stretch,PlaceholderText="Personagem",
            ItemsSource=Profile.Characters.Prepend("Não identificado").ToArray()};
        character.SelectedIndex=Array.IndexOf(Profile.Characters,CharacterName(p.Character))+1;
        var preview=new Border{Child=Portrait(CharacterName(p.Character))};
        character.SelectionChanged+=(_,_)=>preview.Child=Portrait(CharacterName((string)character.SelectedItem));
        int[] values=[p.First,p.Second,p.Third];
        var numbers=new TextBox[3];
        for(int j=0;j<3;j++){
            numbers[j]=new TextBox{TextAlignment=TextAlignment.Center,MaxLength=3,Text=values[j]<0?"":values[j].ToString()};
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(numbers[j],$"Jogador {fields.Count+1}, {j+1}º lugar");
        }
        var entry=new Entry(preview,person,character,numbers);
        BindPlayers(entry,p.Alias);
        int suggested=0;
        person.SelectionChanged+=(_,_)=>{
            if(loading || person.SelectedIndex<0)return;
            if(character.SelectedIndex==0 || character.SelectedIndex==suggested){
                suggested=Array.IndexOf(Profile.Characters,profiles[person.SelectedIndex].Favorite)+1;
                character.SelectedIndex=suggested;
            }
        };
        fields.Add(entry);
    }
}
