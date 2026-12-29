using System;
using UnityEngine;
using UnityEngine.UI;

namespace Altaius.Demo02.UI
{
    public enum NativeRowKind { Text, Action, Input }
    public sealed class NativeRow : MonoBehaviour
    {
        public NativeUiStyle Style;
        public NativeRowKind Kind;
        public Text Caption;
        public Text Body;
        public InputField Input;
        public Button Action;
        public LayoutElement InputLayout;
        public LayoutElement ActionLayout;
        public string ControlId;
        public ulong BindingGeneration { get; private set; }
        string latestDraft;
        bool cancellationHandled;
        public void BindText(string title, string body, float scale)
        { BindingGeneration++;Caption.supportRichText=false;Body.supportRichText=false;Caption.text = title; Body.text = body; ApplyScale(scale); }
        public void BindAction(string title, Action action, float scale, bool available = true)
        {
            BindingGeneration++;
            Caption.supportRichText=false;Caption.text = title; Action.onClick.RemoveAllListeners(); Action.interactable = available;
            if (action != null) Action.onClick.AddListener(() => action()); ApplyScale(scale);
        }
        public void BindInput(string title, string value, Action<string> changed, float scale, bool multiline, string placeholder = null)
        {
            BindingGeneration++;
            Caption.supportRichText=false;Caption.text = title; Input.onValueChanged.RemoveAllListeners(); Input.onEndEdit.RemoveAllListeners();
            // A pooled row may now represent another field with a different line mode.
            // End the previous native edit before rebinding its value and caret geometry.
            Input.DeactivateInputField();Input.caretPosition=0;
            Input.lineType = multiline ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;
            Input.textComponent.supportRichText=false;
            if(Input.placeholder is Text prompt){prompt.supportRichText=false;prompt.text=placeholder??InputPrompts.For(ControlId);}
            latestDraft=value??"";cancellationHandled=Input.wasCanceled;
            Input.SetTextWithoutNotify(latestDraft);
            Input.onValueChanged.AddListener(v =>
            {
                // uGUI rolls back to its activation text during Escape deactivation.
                // That rollback is not a learner edit and must not overwrite the latest draft.
                if(Input.wasCanceled && !cancellationHandled)
                {cancellationHandled=true;Input.SetTextWithoutNotify(latestDraft);return;}
                cancellationHandled=Input.wasCanceled;latestDraft=v;changed(v);
            });
            Input.onEndEdit.AddListener(_=>
            {
                if(!Input.wasCanceled)return;
                cancellationHandled=true;Input.SetTextWithoutNotify(latestDraft);Input.ForceLabelUpdate();
            });
            if (InputLayout) InputLayout.preferredHeight = (multiline ? (Style?Style.MultilineHeight:76) : (Style?Style.InputHeight:34)) * scale;
            ApplyScale(scale);
        }
        public void ApplyScale(float scale)
        {
            if (Caption) Caption.fontSize = Mathf.RoundToInt((Style?Style.BodyFont:14) * scale);
            if (Body) Body.fontSize = Mathf.RoundToInt((Style?Style.BodyFont:14) * scale);
            if (Input) { Input.textComponent.fontSize = Mathf.RoundToInt((Style?Style.BodyFont:14) * scale); if (Input.placeholder is Text p) p.fontSize = Mathf.RoundToInt((Style?Style.BodyFont:14) * scale); }
            if (Input && InputLayout) InputLayout.preferredHeight=(Input.lineType==InputField.LineType.MultiLineNewline?(Style?Style.MultilineHeight:76):(Style?Style.InputHeight:34))*scale;
            if(ActionLayout)
            {
                float minimum=(Style?Style.ControlHeight:32)*scale;
                if(Caption && Caption.text.Length>32)
                {
                    var options=Caption.GetGenerationSettings(new Vector2(Mathf.Max(280,((RectTransform)transform).rect.width-34),0));
                    minimum=Mathf.Max(minimum,Caption.cachedTextGeneratorForLayout.GetPreferredHeight(Caption.text,options)/Caption.pixelsPerUnit+14*scale);
                }
                ActionLayout.minHeight=minimum;
            }
        }
    }
}
