using System.Windows.Controls;

namespace LauncherLab;

public partial class MainWindow
{
    Image VanillaDen(FoxSave f)
    {
        var p=new Pixels(112,76);
        const uint ink=0x21182F, beam=0x623343, wood=0xA3543B, oak=0xE98B49, gold=0xFFD072;
        bool Has(int slot)=>(f.Room & (1<<slot))!=0;
        bool Own(int id)=>Has(FoxSave.Slot(id));
        void R(int x,int y,int w,int h,uint color)=>p.Rect(x,y,w,h,color);
        p.Rect(0,0,112,76,ink);
        for(int y=2;y<75;y+=6)
        {
            bool floor=y>=50;
            uint tone=floor?FloorTones[f.Floor]:WallTones[f.Wall];
            int pitch=floor?33:f.Wall==3?14:23;
            for(int x=1-(y/6%2)*pitch/2;x<111;x+=pitch)
            {
                R(x,y,pitch-1,5,tone);
                R(x,y,pitch-1,1,Pixels.Mix(tone,0xFFC687,floor?.36:.18));
                R(x+3,y+3,4,1,Pixels.Mix(tone,ink,.23));
            }
        }
        foreach(int x in new[]{2,28,78,105}){
            R(x,2,5,51,ink);R(x+1,2,3,50,beam);R(x+1,2,1,49,wood);
            R(x,47,5,3,ink);R(x+2,48,1,1,gold);
        }
        R(1,1,110,3,beam);R(1,3,110,1,wood);
        R(31,5,50,36,ink);
        VanillaWindow(p,f);
        void Shelf(int x,int y,int w){
            p.Contact(x+w/2,y+3,w/2,2);
            R(x,y,w,4,ink);R(x+1,y+1,w-2,2,wood);R(x+1,y+1,w-2,1,oak);
            R(x+2,y+4,2,1,beam);R(x+w-4,y+4,2,1,beam);
        }
        Shelf(28,40,56);Shelf(5,32,24);Shelf(83,32,24);
        if(Has(0))
        {
            R(20,57,72,14,ink);R(21,58,70,12,0xA9344A);R(23,59,66,10,0xF9A85B);
            R(24,60,64,8,0x803047);
            for(int x=22;x<91;x+=4)R(x,71,2,1,gold);
            foreach(int x in new[]{25,86})
            {
                R(x-1,64,3,1,gold);
                R(x,63,1,3,gold);
            }
        }
        int bedX=f.AnchorX(2)/4,bedY=f.AnchorY(2)/4;
        LightRoom(p,f);
        if(f.HasBed){
            p.Contact(bedX,bedY+4,18,3);
            p.Oval(bedX,bedY,18,6,ink);p.Oval(bedX,bedY,16,5,0xB93C48);
            p.Oval(bedX,bedY-1,16,4,0xFF9562);p.Oval(bedX,bedY-1,14,3,0x812D3F);
            R(bedX-2,bedY+3,4,3,ink);R(bedX-1,bedY+3,2,2,gold);
        }
        if(Has(1)){
            R(18,3,1,9,ink);VanillaIcons.Item(21).Stamp(p,11,7,1);p.Glow(19,16,17,0xFFA936,.39);
        }
        if(Has(3)){
            for(int x=4;x<=107;x++){
                int y=3+Math.Min((x-4)%51,51-(x-4)%51)/6;
                R(x,y,1,1,ink);
                if(x%7==0){R(x-1,y+1,2,3,x%2==0?0xFB7C3Cu:0x20BEBCu);R(x-1,y+1,1,2,0xFFF9B2);}
            }
        }
        if (Has(2)) VanillaIcons.Shelf(0).Stamp(p,17,23,1);
        if (Own(7)) VanillaIcons.Shelf(7).Stamp(p,7,23,1);
        if (Has(4)) VanillaIcons.Shelf(2).Stamp(p,95,23,1);
        if (Has(5)) VanillaIcons.Shelf(3).Stamp(p,84,23,1);
        if (Own(8)) VanillaIcons.Find(8).Stamp(p,86,7,1);
        if (Own(9)) VanillaIcons.Shelf(9).Stamp(p,64,32,1);
        if (Own(10)) VanillaIcons.Shelf(10).Stamp(p,31,31,1);
        if(Own(11))p.Sprite(6,11,"#gpw",[ink,0x68AE67,0xEF6D51,0xFFDD91],
            "########","#wwwggg#","#ggwwwg#","#gggpww#","#wwwwww#","########");
        if (Own(12)) { p.Contact(10,73,8,1); VanillaIcons.Find(12).Stamp(p,2,60,1); }
        if (Own(13)) { p.Contact(24,72,4,1); VanillaIcons.Shelf(13).Stamp(p,19,64,1); }
        if (Own(14)) { p.Contact(101,73,8,1); VanillaIcons.Find(14).Stamp(p,93,60,1); }
        if (Own(15))
        {
            R(69,6,1,4,0xCC8455);
            VanillaIcons.Find(15).Stamp(p,61,7,1);
        }
        int seasonal=DateTime.Today.Month==10?31:Season switch{"Весна"=>26,"Лето"=>27,"Осень"=>28,_=>29};
        VanillaIcons.Shelf(seasonal).Stamp(p,54,seasonal==29?31:32,1);
        R(0,0,1,76,ink);R(111,0,1,76,ink);R(0,75,112,1,ink);
        return FoxScene(p.Image());
    }

    void VanillaWindow(Pixels p,FoxSave f)
    {
        bool night=Phase=="Ночь",dusk=Phase=="Закат",dawn=Phase=="Рассвет",wet=cfg.Weather is "Гроза" or "Дождь";
        uint top=wet?0x344263u:dawn?0x7169AAu:night?0x182451u:dusk?0x83568Bu:0x388ED0u;
        uint horizon=wet?0x8293AAu:dawn?0xFFCE94u:night?0x9775BDu:dusk?0xFFB66Eu:0xFFEAC1u;
        var view=new Pixels(46,33);
        for(int y=0;y<33;y++)view.Rect(0,y,46,1,Pixels.Mix(top,horizon,y/(dawn?16d:22d)));
        if (dawn && !wet)
        {
            view.Rect(4,8,6,1,0xFFC2AA);
            view.Rect(19,10,9,1,0xFFDCB8);
            view.Glow(13,14,10,0xFF995A,.54);
        }
        if(night)foreach(var (x,y) in new[]{(5,7),(9,3),(18,9),(24,4),(30,12),(37,6),(40,9),(3,13)})
            view.Rect(x,y,1,1,0xFFF0C9);
        if (!wet)
        {
            uint disc = night ? 0xD6FBFFu : 0xFFF1A4u;
            view.Sprite(9,dawn||dusk?10:5,"w",[disc],
                "  wwww", " wwwwww", "wwwwwwww", "wwwwwwww",
                "wwwwwwww", "wwwwwwww", " wwwwww", "  wwww");
        }
        uint rock=dawn?0x796389u:night?0x474471u:0x596993u;
        view.Shape(rock,(0,17),(8,23),(19,12),(29,21),(38,14),(46,21),(46,33),(0,33));
        view.Shape(dawn?0xE59B92u:0x8687B8u,(8,23),(19,12),(16,21),(11,24));
        view.Shape(dawn?0xFFE2BEu:0xE4ECFFu,(12,19),(19,12),(26,19),(20,16),(19,18),(17,16));
        view.Shape(0xCDD3F4,(33,18),(38,14),(43,18),(38,16));
        uint pine=night?0x202B4Cu:Season=="Осень"?0x9E4744u:0x205361u;
        view.Rect(0,28,46,5,pine);
        for(int x=0;x<48;x+=5){
            int h=6+(x<8||x>36?5:0)+x%3;
            for(int j=0;j<h;j++){
                int w=j/3;
                view.Rect(x-w,30-h+j,1+2*w,1,pine);
                if(Season=="Зима"&&j%3==0)view.Rect(x-w,30-h+j,1,1,0xACD1F3);
            }
        }
        if(wet||cfg.Weather=="Снег")for(int i=0;i<16;i++)
            view.Rect((i*17)%46,3+(i*7)%27,1,wet?2:1,wet?0x9BB3D2u:0xFFFFFFu);
        view.Stamp(p,33,7,1);
        if(f.WindowStyleId is 0 or 2){
            p.Rect(55,7,2,33,0x492637);p.Rect(33,22,46,2,0x492637);
            p.Rect(55,7,1,33,0xB66A45);p.Rect(33,22,46,1,0xB66A45);
        }
        if(f.WindowStyleId==3)for(int i=0;i<7;i++){
            int h=i switch{0=>7,1=>5,2=>3,3=>2,4=>2,_=>1};
            foreach(int u in new[]{33+i,78-i}){
                p.Rect(u,7,1,h,0x21182F);p.Rect(u,7+h,1,1,0xEA9956);
            }
        }
        if(f.WindowStyleId<2)for(int y=7;y<40;y++){
            int w=3+Math.Abs(y-29)/5;
            foreach(int x in new[]{31,81-w}){
                p.Rect(x,y,w,1,Drapes[f.Wall]);p.Rect(x+1,y,1,1,0xEFA25D);
                if(y==29)p.Rect(x-1,y,w+2,1,0xFFCD5E);
            }
        }
    }


}
