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
        scaler.referenceResolution=new Vector2(1600,900)/TextScale;
        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        go.AddComponent<GraphicRaycaster>();
        if(!FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
        I.message=Rect(go.transform,"Avviso",-44,92,520,80,TR);
        Sheet(I.message,Paper);
        I.toast=Print(I.message,"",22,Ink,28,18,464,44,TextAnchor.UpperLeft,BottegaUI.Type,true);
        I.toast.lineSpacing=1.08f;
        I.message.gameObject.SetActive(false);
        return I;
    }

    void Update()
    {
        if(Tasti.InAscolto) return; // si sta scegliendo un tasto nuovo
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if(!menu && (!FPSController.InputBlocked || Prologo.Pausabile) && GameState.Current!=null) Pause();
            else if(menu && Time.frameCount>menuFrame && escape!=null) { Suono.Ui("indietro"); escape(); }
            return;
        }
        TieniFuoco();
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

    /// <summary>C'è un avviso sullo schermo.</summary>
    public static bool Avviso => I && I.message.gameObject.activeSelf;

    public static void Toast(string msg,float seconds=4f,bool append=false)
    {
        if(append && Regia.InScena) return; // niente avvisi che si accumulano sopra le scene
        if(!string.IsNullOrEmpty(msg)) Suono.Ui("avviso");
        var ui=Ensure();
        bool mattina=msg.StartsWith("All'appello");
        string[] voci=null;
        if(mattina) { Mattina=msg; voci=msg.Split('\n'); msg=Livelli(voci,voci.Length); }
        bool live=ui.toast.text.Length>0 && Time.unscaledTime<=ui.toastUntil;
        ui.toast.text=append && live ? ui.toast.text+"\n- - - - - - - - - - - -\n"+msg : msg;
        float width=Mathf.Clamp(ui.toast.preferredWidth+56,320,520);
        At(ui.toast.rectTransform,28,18,width-56,400);
        // sei righe da 26: le voci in fondo restano nel quaderno
        for(int n=voci?.Length??0; n>2 && ui.toast.preferredHeight>6*27; )
            ui.toast.text=Livelli(voci,--n)+"\n<size=18>Il resto è nel quaderno ["+Tasti.Nome(Azione.Quaderno)+"].</size>";
        float h=Mathf.Min(ui.toast.preferredHeight+4,400);
        At(ui.toast.rectTransform,28,18,width-56,h);
        ui.message.sizeDelta=new Vector2(width,h+36);
        ui.toastUntil=Time.unscaledTime+seconds;
        ui.message.gameObject.SetActive(!MenuOpen && !string.IsNullOrWhiteSpace(ui.toast.text));
    }

    static float TextScale => Opzioni.TestoScala;

    internal static void ApplicaTesto()
    {
        if(I) I.Canvas.GetComponent<CanvasScaler>().referenceResolution=new Vector2(1600,900)/TextScale;
    }

    // Il fuoco resta sempre su qualcosa: un clic a vuoto non deve lasciare la tastiera senza appiglio.
    GameObject fuoco;
    void TieniFuoco()
    {
        var e=EventSystem.current;
        if(!menu || !e) return;
        var scelto=e.currentSelectedGameObject;
        if(scelto && scelto.transform.IsChildOf(menu.transform)) { fuoco=scelto; return; }
        if(fuoco && fuoco.transform.IsChildOf(menu.transform)) e.SetSelectedGameObject(fuoco);
        else if(menu.GetComponentInChildren<Selectable>() is Selectable primo) e.SetSelectedGameObject(primo.gameObject);
    }

    // a gioco finito (non nell'editor, dove le prove girano senza fuoco) perdere la finestra mette in pausa
    void OnApplicationFocus(bool davanti)
    {
        if(!davanti && !Application.isEditor && !menu && (!FPSController.InputBlocked || Prologo.Pausabile) && GameState.Current!=null) Pause();
    }

    /// <summary>Apre una schermata vuota a menu (tempo fermo, mouse libero): il contenuto lo mette chi chiama.</summary>
    internal static RectTransform Apri(Color velo,Action onEscape)
    {
        Ensure();
        CloseMenu();
        I.previousScale=Time.timeScale;
        Time.timeScale=0;
        I.escape=onEscape;
        I.message.gameObject.SetActive(false);
        I.toast.text="";
        I.menu=Panel(I.Canvas.transform,velo);
        I.menuFrame=Time.frameCount;
        I.shortcuts=new Button[0];
        Place((RectTransform)I.menu.transform,Vector2.zero,Vector2.one);
        FPSController.InputBlocked=true;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        return (RectTransform)I.menu.transform;
    }

    /// <summary>Evidenziazione, mouse che porta il fuoco e suono di scorrimento: uguali per ogni voce di menu.</summary>
    internal static void Stile(Selectable s,Graphic fondo,Color normale,Color acceso)
    {
        s.targetGraphic=fondo;
        fondo.canvasRenderer.SetColor(normale); // le righe nascono bianche: senza questo, a ogni clic lampeggia tutto il foglio
        var colors=s.colors;
        colors.normalColor=normale;
        colors.highlightedColor=normale;
        colors.selectedColor=acceso;
        colors.pressedColor=new Color(acceso.r,acceso.g,acceso.b,Mathf.Min(1,acceso.a+.1f));
        colors.fadeDuration=.08f;
        s.colors=colors;
        var trigger=s.gameObject.AddComponent<EventTrigger>();
        var passa=new EventTrigger.Entry { eventID=EventTriggerType.PointerEnter };
        passa.callback.AddListener(_=>s.Select());
        var scorre=new EventTrigger.Entry { eventID=EventTriggerType.Select };
        scorre.callback.AddListener(_=>{ if(I && Time.frameCount>I.menuFrame) Suono.Ui("scorri"); });
        trigger.triggers.Add(passa);
        trigger.triggers.Add(scorre);
    }

    /// <summary>Un tasto di menu: testo su carta, con la sua riga sotto.</summary>
    internal static Button Tasto(Transform p,string testo,float x,float y,float w,float h,Action azione,
        TextAnchor allinea=TextAnchor.MiddleLeft,int corpo=25,Color? inchiostro=null)
    {
        var fondo=Box(p,Color.white,x,y,w,h);
        fondo.raycastTarget=true;
        var btn=fondo.gameObject.AddComponent<Button>();
        Stile(btn,fondo,Color.clear,C(0x943c2e,.30f));
        var t=Print(fondo.transform,testo,corpo,inchiostro??Ink,14,0,w-28,h,allinea,BottegaUI.Type,true);
        Fit(t,16,corpo);
        Box(fondo.transform,C(0x736047,.53f),0,h-1,w,2);
        btn.onClick.AddListener(()=>{ Suono.Ui(testo=="Indietro"||testo=="Chiudi" ? "indietro" : "conferma"); azione(); });
        return btn;
    }

    internal static void Fuoco(Selectable s)
    {
        if(s && EventSystem.current) EventSystem.current.SetSelectedGameObject(s.gameObject);
    }

    /// <summary>L'ultimo appello intero: il quaderno lo riporta per esteso.</summary>
    public static string Mattina { get; private set; }

    // chi manca grande, il fatto del giorno normale, altoparlante e avvisi piccoli
    static string Livelli(string[] v,int quante)
    {
        string t="<size=26>"+v[0]+"</size>";
        for(int i=1;i<quante;i++) t+="\n"+(i==1?v[i]:"<size=18>"+v[i]+"</size>");
        return t;
    }

    static void Pause()
    {
        var s=GameState.Current;
        int saved=MorningSave.LastSavedDay;
        string checkpoint=saved>0 ? $"Ultimo risveglio salvato   ·   giorno {saved}"
            : s.Day==1 ? "Il primo salvataggio avviene al prossimo risveglio." : "Nessun risveglio salvato.";
        string perso=saved>0
            ? $"Ripartirai dal mattino del giorno {saved}.\nI progressi successivi andranno persi."
            : "Non hai ancora un salvataggio.\nUscendo perderai questa partita.";
        Suono.Ui("apri");
        Choices("Pausa",$"Risparmi   L. {HUD.Lire(s.Money.Savings)}\n{checkpoint}\n<size=14>{Canolo.Credit}</size>",
            new[]{"Riprendi","Opzioni","Rivedi il prologo","Torna al menu principale","Esci dal gioco"}, i=>{
                if(i==1) Opzioni.Apri(Pause);
                if(i==2) Prologo.Vai();
                if(i==3) Choices("Tornare al menu principale?",perso,new[]{"Annulla","Torna al menu"},k=>{
                    if(k==0) Pause(); else MenuPrincipale.Torna();
                },Page.Book,Pause);
                if(i==4) Choices("Esci dal gioco?",perso,new[]{"Annulla","Esci"},k=>{
                    if(k==0) Pause(); else MenuPrincipale.Esci();
                },Page.Book,Pause);
            },Page.Book,CloseMenu);
    }

    void OnDestroy()
    {
        if(I==this && shortcuts!=null) Time.timeScale=previousScale;
    }

    public enum Page { Letter, Book, Ledger, Dialogue, News, Notice }

    public static void Choices(string title,string body,string[] options,Action<int> onPick,
        Page style=Page.Letter,Action onEscape=null)
    {
        bool dialogue=style==Page.Dialogue;
        bool news=style==Page.News;
        bool dark=dialogue||news;
        Apri(C(0x0b0908,dialogue?.20f:.67f),onEscape);
        I.shortcuts=new Button[options.Length];
        var s=GameState.Current;
        bool end=s?.Phase==GamePhase.Ending;
        bool journal=style==Page.Book;
        bool ledger=style==Page.Ledger;
        bool notice=style==Page.Notice;
        string head=end?"SERRANIVERA":ledger?"ALIMENTARI DA ANNA":news?"TG   /   EDIZIONE LOCALE":notice?"COMUNE DI SERRANIVERA":"";
        // il riquadro del dialogo sta tutto a sinistra del centro: non copre il volto di chi parla, anche seduto
        float width=dialogue?660:936, pad=dialogue?40:68, inner=width-2*pad;
        float row=options.Length>6 ? 55 : 65;
        float choicesHeight=options.Length*row;
        if(dialogue) Shade(I.menu.transform,false,1200,1);
        var sheet=dialogue ? Rect(I.menu.transform,"Dialogo",16,-22,width,790,BL)
            : Rect(I.menu.transform,"Foglio",0,0,width,790,Center);
        Color text=dark?Milk:Ink, accent=news?C(0xffe600):dark?Gold:Red;
        if(!dark) Sheet(sheet,notice?C(0xe8e6dc):Paper,ledger);
        if(news) { Box(sheet,Color.black,0,0,width,790).rectTransform.name="Schermo"; Box(sheet,C(0x1a2fd0),pad-12,32,inner+24,38); }
        if(head.Length>0) Print(sheet,head,21,accent,pad,32,420,38,TextAnchor.MiddleLeft,BottegaUI.Type,true);
        if(!dialogue)
        {
            Print(sheet,news&&title.Contains("dicembre")?"":HUD.Date(s),23,text,width-pad-390,32,390,38,TextAnchor.MiddleRight,BottegaUI.Type,true);
            if(!news) Box(sheet,Ink,pad,76,inner,2);
        }
        var heading=Print(sheet,title,43,news?C(0x35e0e0):dialogue?Gold:text,pad,93,inner,64,TextAnchor.MiddleLeft,news||notice?BottegaUI.Type:Serif,true);
        if(dialogue) Shadowed(heading);
        Fit(heading,26,43);

        int baseSize=journal||ledger?25:28;
        var copy=Print(sheet,body,baseSize,text,pad,171,inner,430,TextAnchor.UpperLeft,journal||ledger||news||notice?BottegaUI.Type:Serif);
        if(dialogue) Shadowed(copy);
        if(journal||ledger||notice) copy.fontStyle=FontStyle.Bold;
        copy.lineSpacing=1.08f;
        float maxHeight=Mathf.Min(838,900/TextScale-30);
        float maxBody=maxHeight-236-choicesHeight-(notice?76:0);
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
        if(notice)
        {
            // protocollo e timbro del Comune, sotto il testo battuto a macchina
            Print(sheet,$"Prot. n. {117+7*(s?.Day??1)}/96",22,Ink,pad,total-12,360,60);
            var stamp=Rect(sheet,"Timbro",width-pad-280,total-20,260,76);
            stamp.localRotation=Quaternion.Euler(0,0,7);
            Color blu=C(0x39408a,.82f);
            Box(stamp,blu,0,0,260,4); Box(stamp,blu,0,72,260,4); Box(stamp,blu,0,0,4,76); Box(stamp,blu,256,0,4,76);
            Print(stamp,"IL SINDACO",28,blu,0,0,260,76,TextAnchor.MiddleCenter,BottegaUI.Type,true);
            total+=76;
        }
        sheet.sizeDelta=new Vector2(width,total);
        if(news)
        {
            ((RectTransform)sheet.GetChild(0)).sizeDelta=sheet.sizeDelta;
            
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
            Stile(btn,panel,dark?C(0x080705,.46f):Color.clear,news?C(0x1a2fd0):dialogue?C(0xd9c69c,.24f):C(0x943c2e,.30f));
            var owner=I.menu;
            btn.onClick.AddListener(() =>
            {
                if(I.menu!=owner) return;
                Suono.Ui(options[idx]=="Riprendi" ? "chiudi" : options[idx]=="Indietro"||options[idx]=="Annulla"||options[idx]=="Chiudi"||options[idx]=="Non ancora" ? "indietro" : "conferma");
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
        Fuoco(first);
    }

    static void Fit(Text t,int min,int max)
    {
        t.resizeTextForBestFit=true;
        t.resizeTextMinSize=min;
        t.resizeTextMaxSize=max;
        t.horizontalOverflow=HorizontalWrapMode.Wrap;
    }

    /// <summary>Il fotogramma in cui si è chiuso un menu: lo stesso tasto non deve valere anche nel gioco.</summary>
    internal static int ChiusoAl { get; private set; } = -1;

    public static void CloseMenu()
    {
        if(!MenuOpen) return;
        ChiusoAl=Time.frameCount;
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
        t.font=Serif; t.fontSize=size; t.alignment=anchor; t.color=Color.white; t.text=text;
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
