using System;
using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace FirstQuest;

internal sealed class QuestStory(bool victory,int discovered) : ModHdScreen
{
    public override bool MadeForTouch=>true;
    public override void Update(UiInput input)
    {
        if(Age>.35 && (input.Confirm || input.Click || input.Back || input.Select)) Close();
    }
    public override void Draw(UiPainter p)
    {
        p.Background();
        float s=p.S,cx=p.Width/2f,cy=p.Height/2f;
        int unit=Math.Max(2,(int)(s*5));
        for(int i=0;i<3;i++)
        {
            int x=(int)cx+(i==0?0:i==1?-8:8)*unit;
            int y=(int)(cy-178*s)+(i==0?0:8)*unit;
            for(int j=0;j<8;j++)
                p.Fill(new Rectangle(x-j*unit,y+j*unit,(j*2+1)*unit,unit),j==7?UiTheme.GoldDark:UiTheme.Gold);
        }
        p.TextCentered(victory?"Зельда спасена":"Легенда Хайрула",cx,cy-78*s,UiTheme.Gold,UiTextSize.Title);
        p.TextCentered(victory?"Ганон повержен. В Хайрул вернулся мир.":"Чтобы спасти Зельду, собери восемь осколков Трифорса.",cx,cy+4*s,UiTheme.Text);
        p.TextCentered(victory?$"Открыто областей   {discovered} / 128":"Загляни в пещеру у начала пути. Там тебя ждёт меч.",cx,cy+48*s,UiTheme.Text);
        p.TextCentered(victory?"A     Вернуться в Хайрул":"A     Начать путь",cx,cy+116*s,UiTheme.Gold);
    }
}
