using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static BottegaUI;

public class UIKit : MonoBehaviour
{
    public static UIKit I { get; private set; }
    public static Font DefaultFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    public Canvas Canvas { get; private set; }
    Text toast;
    RectTransform message;
    Image messageBack;
    float previousScale;
    Action escape;
    float toastUntil;
    GameObject menu;
    Button[] shortcuts;
    int menuFrame;
    public static bool MenuOpen => I && I.menu;

    public static UIKit Ensure()
    {
        if(I) return I;
        var go=new GameObject("UIKit");
        I=go.AddComponent<UIKit>();
        FPSController.InputBlocked=false;
        I.Canvas=go.AddComponent<Canvas>();
        I.Canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        I.Canvas.sortingOrder=100;
        var scaler=go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1600,900);
        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        go.AddComponent<GraphicRaycaster>();
        if(!FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
        I.message=Rect(go.transform,"Avviso",0,-163,760,80,new Vector2(.5f,0));
        I.messageBack=Box(I.message,C(0x110e0a,.73f),0,0,760,80);
        I.toast=Shadowed(Print(I.message,"",26,Milk,24,10,712,60,TextAnchor.MiddleCenter,Serif));
        I.toast.lineSpacing=1.08f;
        I.message.gameObject.SetActive(false);
        return I;
    }

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if(!menu && !FPSController.InputBlocked && GameState.Current!=null) Pause();
            else if(menu && Time.frameCount>menuFrame) escape?.Invoke();
            return;
        }
        if (menu && Time.frameCount>menuFrame && Input.anyKeyDown)
        {
            for(int i=0;i<shortcuts.Length && i<9;i++)
                if(Input.GetKeyDown(KeyCode.Alpha1+i) || Input.GetKeyDown(KeyCode.Keypad1+i))
                {
                    shortcuts[i].onClick.Invoke();
                    break;
                }
        }
        if (message.gameObject.activeSelf && Time.unscaledTime>toastUntil)
        {
            message.gameObject.SetActive(false);
            toast.text="";
        }
    }

    public static void Toast(string msg,float seconds=4f,bool append=false)
    {
        var ui=Ensure();
        bool live=ui.toast.text.Length>0 && Time.unscaledTime<=ui.toastUntil;
        ui.toast.text=append && live ? ui.toast.text+"\n"+msg : msg;
        float width=Mathf.Clamp(ui.toast.preferredWidth+110,300,900);
        ui.toast.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width-48);
        float h=Mathf.Clamp(ui.toast.preferredHeight+38,68,240);
        ui.message.sizeDelta=ui.messageBack.rectTransform.sizeDelta=new Vector2(width,h);
        At(ui.toast.rectTransform,24,8,width-48,h-16);
        ui.toastUntil=Time.unscaledTime+seconds;
        ui.message.gameObject.SetActive(!MenuOpen && !string.IsNullOrWhiteSpace(ui.toast.text));
    }

    static void Pause()
    {
        var s=GameState.Current;
        int saved=MorningSave.LastSavedDay;
        string checkpoint=saved>0 ? $"Ultimo risveglio salvato   ·   giorno {saved}"
            : s.Day==1 ? "Il primo salvataggio avviene al prossimo risveglio." : "Nessun risveglio salvato.";
        Choices("Pausa",$"Risparmi   L. {HUD.Lire(s.Money.Savings)}\n{checkpoint}",
            new[]{"Riprendi","Comandi","Esci dal gioco","Rivedi il prologo"}, i=>{
                if(i==3) { CloseMenu(); Prologo.Vai(); return; }
                if(i==2) Choices("Esci dal gioco?",saved>0
                    ? $"Ripartirai dal mattino del giorno {saved}.\nI progressi successivi andranno persi."
                    : "Non hai ancora un salvataggio.\nUscendo perderai questa partita.",
                    new[]{"Annulla","Esci"},k=>{
                        if(k==0) { Pause(); return; }
#if UNITY_EDITOR
                        UnityEditor.EditorApplication.isPlaying=false;
#else
                        Application.Quit();
#endif
                    },Page.Book,Pause);
                if(i==1) Choices("Comandi","WASD    Cammina\nMaiusc  Corri\nE       Interagisci o prendi\nJ       Quaderno\nN       Apri o passa alla fase successiva\n\nCon un prodotto in mano\nSX      Posa     DX    Lancia\nR       Ruota    P     Prezzatrice\nFrecce e Invio    Regola e stampa\nCassa   E per incassare, 1–4 per il resto",
                    new[]{"Indietro"},_=>Pause(),Page.Book,Pause);
            },Page.Book,CloseMenu);
    }

    void OnDestroy()
    {
        if(I==this && shortcuts!=null) Time.timeScale=previousScale;
    }

    public enum Page { Letter, Book, Ledger, Dialogue, News }

    public static void Choices(string title,string body,string[] options,Action<int> onPick,
        Page style=Page.Letter,Action onEscape=null)
    {
        Ensure();
        CloseMenu();
        I.previousScale=Time.timeScale;
        Time.timeScale=0;
        I.escape=onEscape;
        I.message.gameObject.SetActive(false);
        bool dialogue=style==Page.Dialogue;
        bool news=style==Page.News;
        bool dark=dialogue||news;
        I.menu=Panel(I.Canvas.transform,C(0x0b0908,dialogue?.20f:.67f));
        I.toast.text="";
        I.menuFrame=Time.frameCount;
        I.shortcuts=new Button[options.Length];
        Place((RectTransform)I.menu.transform,Vector2.zero,Vector2.one);
        var s=GameState.Current;
        bool end=s?.Phase==GamePhase.Ending;
        bool journal=style==Page.Book;
        bool ledger=style==Page.Ledger;
        string head=end?"CANOLO NUOVA":ledger?"ALIMENTARI STILO":news?"TG   /   EDIZIONE LOCALE":"";
        // il riquadro del dialogo sta tutto a sinistra del centro: non copre il volto di chi parla, anche seduto
        float width=dialogue?660:936, pad=dialogue?40:68, inner=width-2*pad;
        float row=options.Length>6 ? 55 : 65;
        float choicesHeight=options.Length*row;
        if(dialogue) Shade(I.menu.transform,false,1200,1);
        var sheet=dialogue ? Rect(I.menu.transform,"Dialogo",16,-22,width,790,BL)
            : Rect(I.menu.transform,"Foglio",0,0,width,790,Center);
        Color text=dark?Milk:Ink, accent=dark?Gold:Red;
        if(!dark) Sheet(sheet,Paper,ledger);
        if(news) Box(sheet,C(0x101c27),0,0,width,790).rectTransform.name="Schermo";
        if(head.Length>0) Print(sheet,head,21,accent,pad,32,420,38,TextAnchor.MiddleLeft,BottegaUI.Type,true);
        if(!dialogue)
        {
            Print(sheet,HUD.Date(s),23,text,width-pad-390,32,390,38,TextAnchor.MiddleRight,BottegaUI.Type,true);
            Box(sheet,news?C(0x668aaa):Ink,pad,76,inner,2);
        }
        var heading=Print(sheet,title,43,dialogue?Gold:text,pad,93,inner,64,TextAnchor.MiddleLeft,Serif,true);
        if(dialogue) Shadowed(heading);
        Fit(heading,26,43);

        int baseSize=journal||ledger?25:28;
        var copy=Print(sheet,body,baseSize,text,pad,171,inner,430,TextAnchor.UpperLeft,journal||ledger?BottegaUI.Type:Serif);
        if(dialogue) Shadowed(copy);
        if(journal||ledger) copy.fontStyle=FontStyle.Bold;
        copy.lineSpacing=1.08f;
        const float maxHeight=838;
        float maxBody=maxHeight-236-choicesHeight;
        while(copy.preferredHeight>maxBody && copy.fontSize>21) copy.fontSize--;
        float height=Mathf.Clamp(copy.preferredHeight+8,78,maxBody);
        if(copy.preferredHeight>maxBody)
        {
            var viewport=Rect(sheet,"Testo scorrevole",pad,171,inner,height);
            var bg=viewport.gameObject.AddComponent<Image>(); bg.color=Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal=false; scroll.scrollSensitivity=32;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            scroll.content=copy.rectTransform;
            copy.rectTransform.SetParent(viewport,false);
            At(copy.rectTransform,0,0,inner,copy.preferredHeight+8);
            Print(sheet,"Scorri",18,accent,width-pad-130,171+height,130,24,TextAnchor.MiddleRight,BottegaUI.Type,true);
        }
        else At(copy.rectTransform,pad,171,inner,height);
        if(journal && body.StartsWith("La scritta sulle fronti") && !Endings.Decoded(s))
            InscriptionGlyphs.Notebook(copy,s.SymbolFragments>=2);

        float y=171+height+27;
        float total=y+choicesHeight+38;
        sheet.sizeDelta=new Vector2(width,total);
        if(news)
        {
            ((RectTransform)sheet.GetChild(0)).sizeDelta=sheet.sizeDelta;
            Box(sheet,C(0x4579a0),0,0,9,total);
        }
        if(journal)
        {
            Box(sheet,C(0xad5545,.55f),48,0,2,total);
            Box(sheet,C(0x583f30),0,0,10,total);
            for(int i=30;i<total-20;i+=50)
            {
                Box(sheet,C(0x47372b),16,i,11,11);
                Box(sheet,C(0x95836b),-6,i+3,28,5);
            }
        }
        UnityEngine.UI.Button first=null;
        for(int i=0;i<options.Length;i++)
        {
            int idx=i;
            var panel=Box(sheet,Color.white,pad,y+i*row,inner,row-7);
            panel.name="Scelta "+(i+1);
            panel.raycastTarget=true;
            var btn=panel.gameObject.AddComponent<UnityEngine.UI.Button>();
            I.shortcuts[i]=btn;
            btn.targetGraphic=panel;
            var colors=btn.colors;
            colors.normalColor=dark?C(0x080705,.46f):Color.clear;
            colors.highlightedColor=dark?C(0x67503a,.9f):C(0x77331c,.19f);
            colors.selectedColor=dark?C(0x554331,.86f):C(0x77331c,.12f);
            colors.pressedColor=dark?C(0x684230):C(0x77331c,.28f);
            colors.fadeDuration=.08f;
            btn.colors=colors;
            var owner=I.menu;
            btn.onClick.AddListener(() =>
            {
                if(I.menu!=owner) return;
                CloseMenu();
                if(options[idx].Contains("caffè")) Braccia.Fai(Gesto.Caffe); // il bar non si tocca: basta la scelta
                onPick?.Invoke(idx);
            });
            int labelSize=ledger?24:25;
            var label=Print(panel.transform,options[i],labelSize,text,58,0,inner-72,row-7,TextAnchor.MiddleLeft,ledger?BottegaUI.Type:Serif,true);
            Fit(label,17,labelSize);
            if(ledger) label.horizontalOverflow=HorizontalWrapMode.Overflow;
            Print(panel.transform,$"{i+1}",23,accent,0,0,50,row-7,TextAnchor.MiddleCenter,BottegaUI.Type,true);
            Box(panel.transform,dark?C(0xf1dfbc,.35f):C(0x736047,.53f),0,-3,inner,2);
            if(!first) first=btn;
        }
        if(first && EventSystem.current) EventSystem.current.SetSelectedGameObject(first.gameObject);
        FPSController.InputBlocked=true;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
    }

    static void Fit(Text t,int min,int max)
    {
        t.resizeTextForBestFit=true;
        t.resizeTextMinSize=min;
        t.resizeTextMaxSize=max;
        t.horizontalOverflow=HorizontalWrapMode.Wrap;
    }

    public static void CloseMenu()
    {
        if(!MenuOpen) return;
        I.menu.SetActive(false);
        Destroy(I.menu);
        I.menu=null;
        I.shortcuts=null;
        I.escape=null;
        Time.timeScale=I.previousScale;
        FPSController.InputBlocked=false;
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
    }

    public static Text Label(Transform parent,string text,int size,TextAnchor anchor)
    {
        var go=new GameObject("Text",typeof(RectTransform));
        go.transform.SetParent(parent,false);
        var t=go.AddComponent<Text>();
        t.font=DefaultFont; t.fontSize=size; t.alignment=anchor; t.color=Color.white; t.text=text;
        t.horizontalOverflow=HorizontalWrapMode.Wrap; t.verticalOverflow=VerticalWrapMode.Overflow;
        return t;
    }

    public static GameObject Panel(Transform parent,Color color)
    {
        var go=new GameObject("Panel",typeof(RectTransform));
        go.transform.SetParent(parent,false);
        go.AddComponent<Image>().color=color;
        return go;
    }

    public static void Place(RectTransform r,Vector2 min,Vector2 max)
    {
        r.anchorMin=min; r.anchorMax=max; r.offsetMin=r.offsetMax=Vector2.zero;
    }
}
