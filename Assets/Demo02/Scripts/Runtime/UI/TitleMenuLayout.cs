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
            float drift=Mathf.Clamp((width-1280)*.175f,0,148);
            Place(MenuShade,0,0,menuWidth+215+drift,height);
            float left=large?38:48+drift,top=large?40:Mathf.Max(44,height*.42f-209);
            Place(Plaque,left,top,menuWidth,large?176:142);Place(Crest,left+menuWidth*.5f-55,top+6,110,54);
            var heading=Surface.Heading;heading.color=new Color(1,.857f,.55f);heading.alignment=TextAnchor.MiddleCenter;heading.fontSize=large?Mathf.RoundToInt(24*scale):Mathf.RoundToInt(37*scale);heading.horizontalOverflow=HorizontalWrapMode.Wrap;heading.verticalOverflow=VerticalWrapMode.Truncate;
            Place(heading.rectTransform,left+18,top+56,menuWidth-36,large?110:58);
            Subtitle.fontSize=large?Mathf.RoundToInt(14*scale):Mathf.RoundToInt(16*scale);Subtitle.alignment=TextAnchor.MiddleCenter;
            Place(Subtitle.rectTransform,left,top+(large?190:136),menuWidth,large?84:52);
            float actionTop=top+(large?286:212),buttonHeight=large?54:41,gap=large?10:11;
            float actionWidth=menuWidth-(large?8:130),actionLeft=left+(menuWidth-actionWidth)*.5f;
            var buttons=new[]{Surface.Primary,PresenterRow.Action,Surface.Secondary,Surface.Tertiary};
            for(int i=0;i<buttons.Length;i++)
            {
                var b=buttons[i];var rt=(RectTransform)b.transform;
                if(b==PresenterRow.Action){Place((RectTransform)PresenterRow.transform,actionLeft,actionTop+i*(buttonHeight+gap),actionWidth,buttonHeight);Stretch(rt);}
                else Place(rt,actionLeft,actionTop+i*(buttonHeight+gap),actionWidth,buttonHeight);
                var label=b.GetComponentInChildren<Text>();label.fontSize=large?Mathf.RoundToInt(15*scale):Mathf.RoundToInt(18*scale);label.alignment=TextAnchor.MiddleCenter;Stretch(label.rectTransform,4);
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
            Surface.Status.fontSize=large?Mathf.RoundToInt(10*scale):Mathf.RoundToInt(12*scale);Surface.Status.alignment=TextAnchor.MiddleCenter;Surface.Status.color=new Color(1,.97f,.88f);
            // Leena stands in front of the rail. Keep her head clear of the rim
            // and align the disclosure with the text side of the composition.
            Surface.Status.alignment=TextAnchor.MiddleLeft;
            Place(Surface.Status.rectTransform,large?left:129,height-(large?104:132),large?menuWidth:389,large?44:28);
            float railWidth=large?362:365;
            Place(Companion,large?width-397:73,height-(large?128:101),railWidth,large?96:68);
            CompanionIdentity.fontSize=large?22:16;
            CompanionStatus.fontSize=large?18:13;
            Place(CompanionIdentity.rectTransform,large?69:111,large?9:9,large?281:217,large?35:24);
            Place(CompanionStatus.rectTransform,large?69:111,large?44:33,large?281:222,large?46:24);
            Place(CompanionPortrait.rectTransform,0,0,1,1);
            LeenaHudProjection.FramePortrait(LivePortrait,0,large?39:46,large?148:154);
            Surface.Scroll.gameObject.SetActive(false);Surface.Paper.gameObject.SetActive(false);Surface.Icon.gameObject.SetActive(false);Surface.Close.gameObject.SetActive(false);
            Surface.Primary.transform.SetAsLastSibling();PresenterRow.transform.SetAsLastSibling();Surface.Secondary.transform.SetAsLastSibling();Surface.Tertiary.transform.SetAsLastSibling();Companion.SetAsLastSibling();
        }
        public static void Place(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        public static void Stretch(RectTransform r,float inset=0){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.pivot=new Vector2(.5f,.5f);r.offsetMin=new Vector2(inset,inset);r.offsetMax=new Vector2(-inset,-inset);}
    }
}
