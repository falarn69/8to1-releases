using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace LauncherLab;

public record SkinEntry(string Name, byte[] Pixels)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public string Key => Convert.ToHexString(SHA256.HashData(Pixels));
}

public partial class MainWindow
{
    static IEnumerable<SkinEntry> Collection()
    {
        yield return new("Пилот", PilotSkin());
        foreach (var (name,main,trim,eyes) in new (string,uint,uint,uint)[]{
            ("Полярник",0xc6eaff,0xffffff,0x7affae),("Вулкан",0xb6383a,0xff9347,0xffdf83),
            ("Мята",0x25a898,0x85f8be,0xc0ff73),("Пульсар",0x7655bb,0xfb9fe3,0xff8ad4),
            ("Шахтёр",0xd49d22,0xffed81,0xd3faff)})
        {
            var p=PilotSkin();
            for(int i=0;i<p.Length;i+=4)
            {
                var pixel=p.AsSpan(i,4);
                uint c=BinaryPrimitives.ReadUInt32LittleEndian(pixel);
                BinaryPrimitives.WriteUInt32LittleEndian(pixel,c switch {
                    0xfffd8633=>0xff000000|main, 0xffffbb60=>0xff000000|trim,
                    0xff46dfeb=>0xff000000|eyes, _=>c });
            }
            yield return new(name,p);
        }
    }

    void RememberSkin(string name, byte[] pixels)
    {
        var entry=new SkinEntry(name[..Math.Min(name.Length,40)],pixels);
        if (!cfg.Wardrobe.Any(x=>x.Key==entry.Key) && cfg.Wardrobe.Count>=48)
            throw new InvalidDataException("Уже 48 своих скинов. Удали один из библиотеки.");
        cfg.Wardrobe.RemoveAll(x=>x.Key==entry.Key);
        cfg.Wardrobe.Insert(0,entry);
        previewPixels=pixels;
        thinArms=false;
        outerLayer=true;
        Save();
    }

    void Wardrobe(Action draw)
    {
        var body=Dialog("Библиотека скинов",760);
        var search=Field("", "Поиск по названию или нику");
        search.Width=360;
        var filters=Line();
        body.Children.Add(Line(search,Gap(filters,10)));
        body.Children.Add(Gap(Text("Поиск по названию или нику  /  Нажми на скин для примерки",15,muted),0,8,0,12));
        var list=List(body,302);
        bool stars=false;
        var presets=Collection().ToList();
        void Refresh()
        {
            filters.Children.Clear();
            filters.Children.Add(ActionButton("Все",()=>{stars=false;Refresh();},!stars));
            filters.Children.Add(Gap(ActionButton("Избранное",()=>{stars=true;Refresh();},stars),8));
            list.Children.Clear();
            foreach(var item in cfg.Wardrobe.Concat(presets).DistinctBy(x=>x.Key))
            {
                bool saved=cfg.SkinStars.Contains(item.Key);
                if ((stars&&!saved)||!item.Name.Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)) continue;
                var chosen=item.Pixels.SequenceEqual(previewPixels??PilotSkin());
                var face=Portrait(item.Pixels,86,chosen&&thinArms);
                var label=Text(item.Name,16);
                label.Width=202;
                label.Height=24;
                var caption=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
                caption.Children.Add(label);
                caption.Children.Add(Text(chosen?"Выбран":cfg.Wardrobe.Contains(item)?"Мой скин":"8to1",14,chosen?Good:muted));
                var select=ButtonFor(Line(face,Gap(caption,14)),()=>{
                    previewPixels=item.Pixels;thinArms=false;outerLayer=true;Dismiss();draw();
                },item.Name,surface);
                select.ToolTip=item.Name;
                var row=Line(select,Gap(ActionButton(saved?"В избранном":"В избранное",()=>{
                    if(!cfg.SkinStars.Remove(item.Key))cfg.SkinStars.Add(item.Key);
                    Save();Refresh();
                },saved),8));
                if(cfg.Wardrobe.Contains(item))
                    row.Children.Add(Gap(ActionButton("Убрать",()=>{
                        cfg.Wardrobe.Remove(item);cfg.SkinStars.Remove(item.Key);Save();Refresh();
                    }),8));
                list.Children.Add(Gap(row,0,0,0,8));
            }
            if(list.Children.Count==0) list.Children.Add(Explain(stars?"Нет подходящих скинов в избранном.":"Такого скина пока нет. Добавь PNG или найди ник через Ely.by."));
        }
        body.Children.Add(Gap(ActionButton("Закрыть", Dismiss), 0, 12));
        search.TextChanged+=(_,_)=>Refresh();
        Refresh();
    }

    static readonly HttpClient ElyClient=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false})
    {DefaultRequestHeaders={{"User-Agent","8to1-Launcher/0.12.9"}}};

    static async Task<byte[]> ElySkin(string name)
    {
        if(!System.Text.RegularExpressions.Regex.IsMatch(name,@"\A[a-zA-Z0-9_.-]{2,16}\z") || name.StartsWith('.'))
            throw new InvalidDataException("Проверь ник Ely.by.");
        var uri=new Uri($"https://skinsystem.ely.by/skins/{name}.png");
        using var limit=new CancellationTokenSource(TimeSpan.FromSeconds(15));
        for(int i=0;i<4;i++)
        {
            using var response=await ElyClient.GetAsync(uri,HttpCompletionOption.ResponseHeadersRead,limit.Token);
            if((int)response.StatusCode is >=300 and <400 && response.Headers.Location is {} loc)
            {
                var target=new Uri(uri,loc);
                if(target.Scheme is not ("http" or "https") || !target.IsDefaultPort || target.UserInfo!="" ||
                   target.IdnHost is not ("ely.by" or "www.ely.by" or "skinsystem.ely.by" or "textures.minecraft.net")) break;
                uri=new UriBuilder(target){ Scheme="https",Port=-1 }.Uri;
                continue;
            }
            if((int)response.StatusCode==404) throw new InvalidDataException("Скин не найден. Проверь ник на Ely.by.");
            response.EnsureSuccessStatusCode();
            await response.Content.LoadIntoBufferAsync(1048576,limit.Token);
            using var stream=new MemoryStream(await response.Content.ReadAsByteArrayAsync(limit.Token));
            return DecodeSkin(stream);
        }
        throw new InvalidDataException("Ely.by вернул неизвестный адрес текстуры.");
    }

    void ElyDialog(Action draw)
    {
        var body=Dialog("Скин с Ely.by");
        var current=popup;
        var nick=Field("","Ник на Ely.by");
        body.Children.Add(Explain("Введи ник на Ely.by. Сохраним копию публичного скина в библиотеке на этом ПК."));
        body.Children.Add(Gap(nick,0,14,0,12));
        var status=Text("",15,muted);
        Button get=null!;
        get=ActionButton("Загрузить",async ()=>{
            string name=nick.Text.Trim();
            nick.IsEnabled=get.IsEnabled=false;
            status.Text="Загрузка…";
            try
            {
                var pixels=await ElySkin(name);
                if(current!=popup)return;
                RememberSkin(name,pixels);Dismiss();draw();SkinTarget(true);
            }
            catch(Exception e){status.Text=e is InvalidDataException?e.Message:"Не удалось скачать скин. Попробуй позже.";}
            finally{nick.IsEnabled=get.IsEnabled=true;}
        },true);
        body.Children.Add(Line(get, Gap(ActionButton("Отмена", Dismiss), 10)));
        body.Children.Add(Gap(status,0,10));
        nick.Focus();
    }
}
