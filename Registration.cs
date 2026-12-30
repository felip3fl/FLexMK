using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Placar;

sealed partial class Dashboard
{
    List<Profile> profiles=[];
    record Entry(StackPanel Row,ComboBox Person,ComboBox Character,TextBox[] Counts);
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
        status.Text="Cadastro salvo. O jogador está disponível na lista do placar.";
    }

    void BindPlayers(Entry entry,string alias){
        entry.Person.ItemsSource=profiles.Select(p=>p.Name).ToArray();
        entry.Person.SelectedIndex=profiles.FindIndex(p=>Profile.Key(p.Name)==Profile.Key(alias));
    }

    void AddRow(int index,Player p){
        var row=new StackPanel{Orientation=Orientation.Horizontal,Spacing=8,
            Visibility=index<count.SelectedIndex+2?Visibility.Visible:Visibility.Collapsed};
        var person=new ComboBox{IsEditable=false,Width=195,PlaceholderText="Selecione"};
        var character=new ComboBox{IsEditable=false,Width=184,PlaceholderText="Personagem",
            ItemsSource=Profile.Characters.Prepend("Não identificado").ToArray()};
        string detected=p.Character.Trim();
        if(detected.Equals("DK",StringComparison.OrdinalIgnoreCase))detected="Donkey Kong";
        character.SelectedIndex=Array.FindIndex(Profile.Characters,c=>c.Equals(detected,StringComparison.OrdinalIgnoreCase))+1;
        if(index==0){person.Header="Jogador";character.Header="Personagem";}
        row.Children.Add(person);
        row.Children.Add(character);
        int[] values=[p.First,p.Second,p.Third];
        var numbers=new TextBox[3];
        for(int j=0;j<3;j++){
            numbers[j]=new TextBox{Width=74,MaxLength=3,Text=values[j]<0?"":values[j].ToString()};
            if(index==0)numbers[j].Header=$"{j+1}º";
            row.Children.Add(numbers[j]);
        }
        var entry=new Entry(row,person,character,numbers);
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
        inputs.Children.Add(row);
    }
}
