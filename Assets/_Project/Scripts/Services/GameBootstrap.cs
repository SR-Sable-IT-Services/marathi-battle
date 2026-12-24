using System;
using System.Collections.Generic;
using GanimiKava.Content;
using GanimiKava.Core;
using GanimiKava.Meta;
using UnityEngine;

namespace GanimiKava.Services
{
    /// <summary>Loads content and the save at app start. The on-screen text is a temporary debug readout.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        public static GameServices Services { get; private set; }

        private string status = "Loading content...";
        private GUIStyle style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => DontDestroyOnLoad(new GameObject("GameBootstrap").AddComponent<GameBootstrap>().gameObject);

        private async void Start()
        {
            try
            {
                Services = new GameServices();
                var result = await new ContentLoader(Services.ContentSource).LoadAsync();

                if (!result.Success)
                {
                    foreach (var error in result.Errors) Debug.LogError($"[content] {error}");
                    Services.Analytics.Log(AnalyticsEvents.ContentError,
                        new Dictionary<string, object> { { "count", result.Errors.Count }, { "first", result.Errors[0] } });
                    status = $"Content rejected: {result.Errors.Count} error(s)\n{result.Errors[0]}";
                    return;
                }

                Services.Content = result.Registry;
                Services.Save = new SaveManager(new FileSaveStorage(Application.persistentDataPath),
                    result.Registry.Economy.startingHons);
                var saveStatus = Services.Save.Load();
                Services.Save.Save();

                var c = result.Registry;
                status = $"Ganimi Kava content v{c.ContentVersion} OK\n" +
                         $"Units {c.Units.Count}, weapons {c.Weapons.Count}, traps {c.Traps.Count}, " +
                         $"levels {c.Levels.Count}, texts {c.Texts.Count}\nSave: {saveStatus}";
                Debug.Log(status);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                status = "Startup failed: " + e.Message;
            }
        }

        private void OnGUI()
        {
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(16, Screen.height / 30), wordWrap = true };
            GUI.Label(new Rect(40, 20, Screen.width - 80, Screen.height - 40), status, style);
        }
    }
}
