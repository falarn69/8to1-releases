using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LauncherLab;

public partial class MainWindow
{
    void FriendsLogin(Social api,int page)
    {
        var root=Screen("Друзья");
        var form=new StackPanel{Width=474};
        var info=new StackPanel{Width=460};
        var left=Box(form,26);var right=Box(info,26);
        left.Height=right.Height=454;
        root.Children.Add(Line(left,Gap(right,14)));
        info.Children.Add(Logo(48));
        info.Children.Add(Gap(Type("Один аккаунт для друзей",24),0,14));
        info.Children.Add(Gap(Explain("Друзья увидят твой логин. Игровые ники хранятся на компьютере и меняются отдельно.",ink),0,14));
        info.Children.Add(Gap(Explain("Supabase хранит логин, связи, статус и чат. Вход запоминается до выхода."),0,16));
        info.Children.Add(Gap(Explain(api.Legacy?"Найден старый профиль. При регистрации код, друзья и чат сохранятся.":"Войди с тем же логином на другом компьютере, чтобы открыть свой список друзей и чат.",accent),0,14));
        info.Children.Add(Gap(Explain("Сохрани пароль. Восстановления по почте пока нет."),0,14));
        var name=Field("","Логин друзей");name.MaxLength=16;
        PasswordBox Password()=>new(){Height=42,PasswordChar='■',FontFamily=display,FontSize=16,VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(10,6,6,4),Foreground=ink,CaretBrush=ink,Background=name.Background,BorderBrush=muted,MaxLength=72};
        var pass=Password();var repeat=Password();
        var error=Explain("",accent);
        var tabs=Line();
        var footer=new StackPanel();
        var more=new StackPanel{Height=79};
        bool create=true,busy=false;
        async void Submit(){
            if(busy||socialBusy)return;
            error.Text="";
            if(create&&pass.Password!=repeat.Password){error.Text="Пароли не совпадают.";return;}
            busy=socialBusy=true;form.IsEnabled=false;
            try{
                error.Text=create?"Создаём аккаунт...":"Входим...";
                await api.SignIn(name.Text,pass.Password,create);
                pass.Clear();repeat.Clear();
                cfg.FriendsUsed=true;cfg.SocialEnabled=true;connected=true;nextPulse=DateTime.MinValue;selectedFriend=default;Save();
                if(generation==page)Go(13);
            }catch(Exception e){
                error.Text=e is System.IO.IOException?e.Message:"Проверь интернет и попробуй войти снова.";
            }finally{busy=socialBusy=false;form.IsEnabled=true;}
        }
        void Mode(bool reg){
            create=reg;error.Text="";repeat.Clear();
            tabs.Children.Clear();more.Children.Clear();footer.Children.Clear();
            tabs.Children.Add(ActionButton("Регистрация",()=>Mode(true),reg));
            tabs.Children.Add(Gap(ActionButton("Вход",()=>Mode(false),!reg),10));
            if(reg){more.Children.Add(Gap(Text("Повтори пароль"),0,10,0,6));more.Children.Add(repeat);}
            else more.Children.Add(Gap(Explain("Введи данные своего аккаунта 8to1. Регистрироваться повторно не нужно."),0,14));
            footer.Children.Add(ActionButton(reg?"Создать аккаунт":"Войти",Submit,true));
        }
        form.Children.Add(tabs);
        form.Children.Add(Gap(Text("Логин   /   3–16 букв a-z, цифр или _"),0,16,0,6));form.Children.Add(name);
        form.Children.Add(Gap(Text("Пароль   /   от 8 символов"),0,12,0,6));form.Children.Add(pass);
        form.Children.Add(more);form.Children.Add(Gap(footer,0,12));form.Children.Add(Gap(error,0,8));
        name.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)pass.Focus();};
        pass.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){if(create)repeat.Focus();else Submit();}};
        repeat.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)Submit();};
        Mode(!cfg.FriendsUsed);
    }
}