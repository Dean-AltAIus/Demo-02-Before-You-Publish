using System;
using System.Collections.Generic;
using Altaius.Demo02.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Altaius.Demo02.Presenter
{
    /// <summary>Blocks laptop keyboard/navigation and background UI clicks while retaining native programmatic fields.</summary>
    public sealed class PresenterInputLease:IDisposable
    {
        readonly PresentationView ui;readonly EventSystem events;readonly bool navigation;readonly CanvasGroup canvas;
        readonly bool raycasts,added;readonly Dictionary<InputField,bool> fields=new Dictionary<InputField,bool>();
        readonly bool contextVisible,textSizeVisible;
        readonly List<InputField> currentFields=new List<InputField>();
        readonly List<GameObject> hiddenNavigation=new List<GameObject>();
        bool disposed;
        public PresenterInputLease(PresentationView ui)
        {
            this.ui=ui;events=EventSystem.current;if(events){navigation=events.sendNavigationEvents;events.sendNavigationEvents=false;}
            contextVisible=ui.Workbench.MarkContextButton&&ui.Workbench.MarkContextButton.gameObject.activeSelf;textSizeVisible=ui.Workbench.WorkspaceTextSizeButton&&ui.Workbench.WorkspaceTextSizeButton.gameObject.activeSelf;
            var root=ui.Workbench.GetComponentInParent<Canvas>();canvas=root.GetComponent<CanvasGroup>();if(!canvas){canvas=root.gameObject.AddComponent<CanvasGroup>();added=true;}
            foreach(var button in new[]{ui.Workbench.RoutesButton,ui.Workbench.NotebookButton,ui.Workbench.HistoryButton,ui.Workbench.TextSizeButton,ui.Workbench.PauseButton})
                if(button && button.gameObject.activeSelf){hiddenNavigation.Add(button.gameObject);button.gameObject.SetActive(false);}
            raycasts=canvas.blocksRaycasts;canvas.blocksRaycasts=false;Apply();
        }
        public void Apply()
        {
            if(disposed)return;if(events)events.sendNavigationEvents=false;canvas.blocksRaycasts=false;
            if(ui.Workbench.TextScale>1){if(ui.Workbench.MarkContextButton)ui.Workbench.MarkContextButton.gameObject.SetActive(false);if(ui.Workbench.WorkspaceTextSizeButton)ui.Workbench.WorkspaceTextSizeButton.gameObject.SetActive(false);}
            canvas.GetComponentsInChildren(true,currentFields);
            foreach(var field in currentFields)
            {if(!fields.ContainsKey(field))fields.Add(field,field.readOnly);field.readOnly=true;}
        }
        public void Dispose()
        {
            if(disposed)return;
            foreach(var item in hiddenNavigation)if(item)item.SetActive(true);
            disposed=true;foreach(var pair in fields)if(pair.Key)pair.Key.readOnly=pair.Value;
            if(events)events.sendNavigationEvents=navigation;if(canvas){canvas.blocksRaycasts=raycasts;if(added)UnityEngine.Object.DestroyImmediate(canvas);}
            if(ui.Workbench.MarkContextButton)ui.Workbench.MarkContextButton.gameObject.SetActive(contextVisible);if(ui.Workbench.WorkspaceTextSizeButton)ui.Workbench.WorkspaceTextSizeButton.gameObject.SetActive(textSizeVisible);
        }
    }
}
