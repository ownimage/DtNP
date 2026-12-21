using UnityEngine;

public sealed partial class NorthPoleMenuUI
{
    void BuildResult()
    {
        BackgroundScreen();
        var match = NorthPoleMatch.Instance;
        Heading(match.Title);
        float width = Mathf.Min(800,Width-48);
        var list = Scroll(content,new Rect((Width-width)/2,120,width,Height-140),480,"Match result");
        Label(list,new Rect(24,12,width-64,130),match.Reason,28);
        if (match.WasNetwork && NorthPoleNetwork.InMatch)
        {
            var button = Button(list,new Rect(24,166,width-64,78),"Request rematch",NorthPoleNetwork.VoteRematch,enabled:()=>!NorthPoleNetwork.RematchRequested);
            BindButtonText(button,()=>NorthPoleNetwork.RematchRequested ? "Waiting for the other player's rematch vote…" : "Request rematch");
            Label(list,new Rect(24,256,width-64,76),"A fresh match starts when both players agree.",22);
        }
        else if (!match.WasNetwork)
            Button(list,new Rect(24,166,width-64,78),"Play again",home.Restart);
        Button(list,new Rect(24,356,width-64,78),"Return Home",NorthPoleNetwork.ReturnHome);
    }
}
