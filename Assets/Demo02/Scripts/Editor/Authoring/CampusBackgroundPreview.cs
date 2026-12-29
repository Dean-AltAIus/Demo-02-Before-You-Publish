using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Altaius.Demo02.EditorTools
{
    // When the Game is playing and the Scene view is unattended, keep the docked Scene view current without
    // rendering the entire courtyard twice for every Game view frame.
    [InitializeOnLoad]
    internal static class CampusBackgroundPreview
    {
        const string Campus = "Assets/Demo02/Scenes/BeforeYouPublish_Campus.unity";
        static SceneView suspended;
        static double lastGameFrame = -10;
        static double nextPreview;
        static bool monitoring;

        static CampusBackgroundPreview()
        {
            EditorApplication.playModeStateChanged += OnState;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting += Stop;
            if (EditorApplication.isPlaying) Start();
        }

        static void OnState(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode) Start();
            else Stop();
        }

        static void Start()
        {
            if (monitoring) return;
            monitoring = true;
            RenderPipelineManager.beginCameraRendering += OnCamera;
            EditorApplication.update += Tick;
            EditorApplication.pauseStateChanged += OnPause;
            EditorApplication.focusChanged += OnFocus;
        }

        static void Stop()
        {
            monitoring = false;
            RenderPipelineManager.beginCameraRendering -= OnCamera;
            EditorApplication.update -= Tick;
            EditorApplication.pauseStateChanged -= OnPause;
            EditorApplication.focusChanged -= OnFocus;
            Restore();
        }

        static void OnCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType == CameraType.Game && camera.CompareTag("MainCamera"))
                lastGameFrame = EditorApplication.timeSinceStartup;
        }

        static void OnPause(PauseState state) => Restore();
        static void OnFocus(bool focused) => Restore();

        static void Restore()
        {
            lastGameFrame = -10;
            var view = suspended;
            suspended = null;
            if (!view) return;
            view.autoRepaintOnSceneChange = true;
            view.Repaint();
        }

        static bool WantsSceneInput()
        {
            if (!InternalEditorUtility.isApplicationActive) return false;
            if (EditorWindow.mouseOverWindow is SceneView || GUIUtility.hotControl != 0) return true;
            var focused = EditorWindow.focusedWindow;
            return !focused || focused.GetType().Name != "GameView";
        }

        static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (!EditorApplication.isPlaying || EditorApplication.isPaused ||
                WantsSceneInput() || now - lastGameFrame > 1 ||
                SceneManager.GetActiveScene().path != Campus)
            {
                if (suspended) Restore();
                return;
            }

            var view = SceneView.lastActiveSceneView;
            if (suspended && suspended != view) { Restore(); return; }
            if (!view) return;
            if (!suspended)
            {
                if (!view.autoRepaintOnSceneChange || view.sceneViewState.alwaysRefresh) return;
                suspended = view;
                view.autoRepaintOnSceneChange = false;
                nextPreview = now + 2.5;
            }
            if (now < nextPreview) return;
            nextPreview = now + 2.5;
            view.Repaint();
        }
    }
}
