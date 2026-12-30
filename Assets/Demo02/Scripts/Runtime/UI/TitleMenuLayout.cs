using UnityEngine;
using UnityEngine.UI;

namespace Altaius.Demo02.UI
{
    /// <summary>Saved title-only composition. Gameplay panels retain their compact authored geometry.</summary>
    [DisallowMultipleComponent]
    public sealed class TitleMenuLayout : MonoBehaviour
    {
        public PresentationSurface Surface;
        public RectTransform Plaque,Crest,ViewBorder,MenuShade;
        public Text Subtitle;
        public NativeRow PresenterRow;
        public RectTransform Companion;
        public Image CompanionPortrait;
        public RawImage LivePortrait;
        public Text CompanionIdentity,CompanionStatus;
        public Button CompanionHelp;
        public NativeEnglishStringTable Catalogue;
        public float MenuWidth=462;
        public void RefreshLabels(){Subtitle.text=Catalogue.Get("title.subtitle");CompanionIdentity.text=Catalogue.Get("title.leena.identity");CompanionStatus.text=Catalogue.Get("title.leena.status");}
        public void Apply(float scale)
        {
            var owner=Surface.GetComponentInParent<Canvas>();var canvas=owner?(RectTransform)owner.transform:null;float width=canvas?canvas.rect.width:1280,height=canvas?canvas.rect.height:720;
            bool large=scale>=1.5f;float menuWidth=large?Mathf.Min(620,width*.53f):MenuWidth;
            var frame=Surface.Frame;Stretch(frame);Stretch(ViewBorder,10);if(ViewBorder.GetSiblingIndex()<MenuShade.GetSiblingIndex())ViewBorder.SetSiblingIndex(MenuShade.GetSiblingIndex());
            float drift=Mathf.Max(0,width*.18f-230);
            Place(MenuShade,0,0,menuWidth+80+drift,height);
            float left=large?38:Mathf.Max(0, width*.18f-menuWidth*.5f);
            float top=large?34:Mathf.Max(19,height*.395f-224);
            bool split=large || height<665;
            Place(Plaque,left,top,menuWidth,large?176:142);Place(Crest,left+menuWidth*.5f-74,top-5,148,64);
            var heading=Surface.Heading;heading.color=new Color(1,.857f,.55f);heading.alignment=TextAnchor.MiddleCenter;heading.fontSize=large?Mathf.RoundToInt(24*scale):Mathf.RoundToInt(43*Mathf.Min(scale,1.08f));heading.horizontalOverflow=HorizontalWrapMode.Wrap;heading.verticalOverflow=VerticalWrapMode.Overflow;
            Place(heading.rectTransform,left+18,top+56,menuWidth-36,large?110:58);
            Subtitle.fontSize=large?Mathf.RoundToInt(14*scale):Mathf.RoundToInt(19*scale);Subtitle.alignment=TextAnchor.MiddleCenter;Subtitle.fontStyle=FontStyle.Italic;
            Place(Subtitle.rectTransform,left,top+(large?190:143),menuWidth,large?84:59);
            float surplus=Mathf.Max(0,height-720);
            float actionTop=top+(large?286:216);
            float buttonHeight=large?54:Mathf.Min(56,46+.038f*surplus);
            float gap=large?10:Mathf.Min(15,9+.021f*surplus);
            float actionWidth=menuWidth-(large?8:124),actionLeft=left+(menuWidth-actionWidth)*.5f;
            var buttons=new[]{Surface.Primary,PresenterRow.Action,Surface.Secondary,Surface.Tertiary};
            for(int i=0;i<buttons.Length;i++)
            {
                var b=buttons[i];var rt=(RectTransform)b.transform;
                if(b==PresenterRow.Action){Place((RectTransform)PresenterRow.transform,actionLeft,actionTop+i*(buttonHeight+gap),actionWidth,buttonHeight);Stretch(rt);}
                else Place(rt,actionLeft,actionTop+i*(buttonHeight+gap),actionWidth,buttonHeight);
                var label=b.GetComponentInChildren<Text>();label.fontSize=large?Mathf.RoundToInt(15*scale):Mathf.RoundToInt(20*scale);label.alignment=TextAnchor.MiddleCenter;Stretch(label.rectTransform,4);
                var tile=b.GetComponentInChildren<NativeFrame>(true);
                if(tile)
                {
                    tile.TitleAction=i;
                    tile.SetVerticesDirty();
                    label.color=i<2?new Color(1,.964f,.808f):new Color(.196f,.118f,.067f);
                    if(b.image){b.image.color=Color.clear;var outline=b.GetComponent<Outline>();if(outline)outline.enabled=false;}
                }
                foreach(var icon in b.GetComponentsInChildren<NativeIcon>(true))icon.gameObject.SetActive(false);
            }
            Surface.Status.fontSize=large?Mathf.RoundToInt(10*scale):Mathf.RoundToInt(14*scale);Surface.Status.alignment=TextAnchor.MiddleCenter;Surface.Status.color=new Color(1,.97f,.88f);
            // Reserve a full row above the portrait including its overhang.
            // With large type or a short viewport the rail occupies its own column.
            float railWidth=large?362:365;
            float railLeft=split?width-railWidth-37:left+73;
            float actionBottom=actionTop+4*buttonHeight+3*gap;
            float railTop=split?height-(large?128:133):Mathf.Min(height-133,actionBottom+117+surplus*.11f);
            float disclosureY=split?Mathf.Min(height-58,actionTop+4*(buttonHeight+gap)+6):Mathf.Min(railTop-72,actionBottom+9);
            Place(Surface.Status.rectTransform,left,disclosureY,menuWidth,44);
            Place(Companion,railLeft,railTop,railWidth,large?96:68);
            CompanionIdentity.fontSize=large?22:17;
            CompanionStatus.fontSize=large?18:14;
            Place(CompanionIdentity.rectTransform,large?69:111,large?9:9,large?281:217,large?35:24);
            Place(CompanionStatus.rectTransform,large?69:111,large?44:33,large?281:222,large?46:24);
            Place(CompanionPortrait.rectTransform,0,0,1,1);
            LeenaHudProjection.FramePortrait(LivePortrait,large?0:4,large?39:34,large?148:142);
            // Keep the labels editable. Give the serif strokes two samples per
            // display pixel. Place() has assigned the unscaled bounds above.
            Typeset(heading);Typeset(Subtitle);Typeset(Surface.Status);
            Typeset(CompanionIdentity);Typeset(CompanionStatus);
            Surface.Scroll.gameObject.SetActive(false);Surface.Paper.gameObject.SetActive(false);Surface.Icon.gameObject.SetActive(false);Surface.Close.gameObject.SetActive(false);
            Surface.Primary.transform.SetAsLastSibling();PresenterRow.transform.SetAsLastSibling();Surface.Secondary.transform.SetAsLastSibling();Surface.Tertiary.transform.SetAsLastSibling();Companion.SetAsLastSibling();
        }
        static void Typeset(Text text)
        {
            var rect=text.rectTransform;
            rect.localScale=new Vector3(.5f,.5f,1);
            rect.sizeDelta*=2;
            text.fontSize*=2;
        }
        public static void Place(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        public static void Stretch(RectTransform r,float inset=0){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.pivot=new Vector2(.5f,.5f);r.offsetMin=new Vector2(inset,inset);r.offsetMax=new Vector2(-inset,-inset);}
    }
}
