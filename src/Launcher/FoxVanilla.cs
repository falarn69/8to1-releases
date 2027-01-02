using System.Windows.Media.Imaging;

namespace LauncherLab;

internal sealed partial class Pixels
{
    // Transparent spaces allow small sprites to share the same palette and grid.
    public void Sprite(int x,int y,string keys,ReadOnlySpan<uint> colors,params string[] rows)
    {
        for(int j=0;j<rows.Length;j++)
        for(int i=0;i<rows[j].Length;i++)
        {
            int k=keys.IndexOf(rows[j][i]);
            if(k>=0)Rect(x+i,y+j,1,1,colors[k]);
        }
    }
}

internal static partial class Camp
{
    internal static BitmapSource VanillaFox(FoxSave fox,bool awake,int look,int wag,bool blink)
    {
        var p=new Pixels(40,40);
        var (shade,coat,cream,light)=CoatPalette(fox.Coat);
        const uint ink=0x251A30, gold=0xFFC554;
        uint sand=Pixels.Mix(cream,shade,.33);
        int wear=fox.ExtraWear;
        p.Contact(20,31,16,1);
        p.Sprite(7,16,"#solcw",[ink,shade,coat,light,cream,sand],
            "          ########",
            "        ##lllllloo##",
            "       #loooooooooss#",
            "      #loooooooooooss#",
            "     #oooooooooooooss#",
            "    #coooooooooooosss#",
            "   #ccccccoooooosssss#",
            "  #ccccccwwooosssssss#",
            " #ccccccwwwwsssssssss#",
            " #cccccwwwwwwsssssss#",
            " #wcccwwwwwwwwwssss#",
            " #wwwwwwwwwwwwssss#",
            "  #wwwwwwwwwwsss##",
            "   #############");
        foreach(int x in new[]{7,14}){
            p.Rect(x,28,6,3,ink);p.Rect(x+1,28,4,2,shade);p.Rect(x+1,28,3,1,light);
        }

        bool comet=(wear&64)!=0;
        uint tail=comet?0x845FD6u:(wear&128)!=0?0xFF9A5Bu:coat;
        uint tip=comet?0xB4F7FFu:cream;
        uint dark=Pixels.Mix(tail,ink,.4);
        int flick=awake?Math.Sign(wag):1;
        p.Sprite(19,17+flick,"#solcw",[ink,dark,tail,comet?0x6FEDFFu:light,tip,sand],
            "                ##",
            "               #c#",
            "              #cc#",
            "             #ccc#",
            "            #cccc#",
            "          ##cccwc#",
            "       ###occcww#",
            "    ###lloocooww#",
            "  ##llooooooosw#",
            " #loooooooooss#",
            "#oooooooossss#",
            "#osssssssss##",
            " ##########");
        if(comet){p.Rect(31,15+flick,1,5,gold);p.Rect(29,17+flick,5,1,gold);}
        DrawFoxGear(p,wear&~192,0);
        int y=awake?7:10;
        void R(int x,int dy,int w,int h,uint color)=>p.Rect(x,y+dy,w,h,color);
        if(fox.Hat==2 || (wear&8)!=0){
            R(7,15,12,3,ink);R(8,16,10,1,fox.Hat==2?0x50D6CBu:0xDF4551u);
            if(fox.Hat==2){
                R(8,16,9,3,ink);R(9,17,7,1,0x50D6CB);
                R(15,16,4,5,ink);R(16,16,2,4,0x288B9C);
                R(16,19,2,1,0x95E3CC);R(17,20,1,2,0x288B9C);
            }
            if((wear&8)!=0){R(11,17,4,3,ink);R(12,17,2,2,gold);}
        }
        // Mirrored cheeks keep the expression readable at one pixel per highlight.
        string[] half=[
            "  ##",
            "  #l#",
            "  #lo#",
            "  #lso#",
            "  #lps####",
            "  #loollll",
            " #looooooo",
            " #oooooloo",
            "  #ooooooo",
            " #looooooo",
            "#ooooooooo",
            "##ccoooooc",
            " #cccccccc",
            "  ##cccccc",
            "    #ccccc",
            "     #####"];
        uint[] colors=[ink,light,shade,coat,cream,sand,0xFF957C];
        for(int j=0;j<half.Length;j++)
        for(int i=0;i<half[j].Length;i++)
        {
            int k="#lsocwp".IndexOf(half[j][i]);
            if(k<0)continue;
            R(2+i,j,1,1,colors[k]);R(21-i,j,1,1,colors[k]);
        }
        foreach(int x in new[]{7,15})
        {
            if(awake && !blink){
                R(x,8,2,3,ink);R(x+(look>0?1:0),8,1,1,0xFFFFFF);
            }
            else R(x-1,10,4,1,ink);
        }
        R(10,11,4,1,ink);R(11,12,2,1,ink);
        R(10,13,1,1,ink);R(13,13,1,1,ink);
        if((wear&32)!=0){R(5,6,14,1,0x564AA1);R(10,6,4,1,0xA6ECFF);}
        switch(fox.Hat)
        {
            case 1:
                R(7,3,10,3,0xB63848);R(9,1,6,3,0xF85145);R(11,-1,2,2,cream);
                R(5,5,14,2,ink);R(6,5,12,1,0xFFF2C9);break;
            case 3:
                R(6,4,12,3,ink);R(7,4,10,2,gold);
                foreach(int x in new[]{7,11,15})R(x,x==11?1:2,2,3,0xFFE976);
                R(11,4,2,2,0x48C7D2);break;
            case 4:
                R(5,5,14,2,0x357556);
                for(int i=0;i<4;i++){R(5+4*i,4,3,2,i%2==0?0xFA6475u:0xFFF8BEu);R(6+4*i,5,1,1,gold);}break;
            case 5:
                R(3,8,18,1,ink);
                foreach(int x in new[]{4,13}){
                    R(x,8,7,4,ink);R(x+1,9,5,2,0x245683);
                    R(x+2,9,2,1,0xB3F5FF);
                }break;
            case 6:
                R(4,5,16,2,ink);R(7,2,10,3,0x704696);R(9,0,6,3,0x985BC7);
                R(11,-2,7,2,0x985BC7);R(17,-2,2,2,gold);R(7,4,10,1,gold);break;
            case 7:
                R(4,-1,16,2,ink);R(6,-1,12,1,0x60D2CA);
                foreach(int x in new[]{2,19}){R(x+1,0,1,9,ink);R(x-1,7,5,6,ink);R(x,8,3,4,0x389EAC);R(x,8,1,3,0xACFFF2);}break;
        }
        if((wear&4)!=0){R(15,2,6,3,0xC6345D);R(15,2,2,2,0xFF8398);R(17,3,2,2,gold);}
        return p.Image();
    }
}
