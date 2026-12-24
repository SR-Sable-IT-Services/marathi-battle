using System;
using System.Collections.Generic;
using System.Linq;
using GanimiKava.Content;
using GanimiKava.Core;
using GanimiKava.Meta;
using GanimiKava.Services;
using GanimiKava.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace GanimiKava.Player
{
    /// <summary>The settings page, from the main menu or from pause. Each button steps to the next value.</summary>
    public static class SettingsMenu
    {
        public static void Show(VisualElement root, GameServices services, bool layoutEditor, Action back)
        {
            var content = services.Content;
            var options = content.Options;
            var settings = services.Save.Data.settings;
            string Say(string key) => content.Text(key, settings.language);
            string Switch(bool on) => Say(on ? "settings.on" : "settings.off");
            string Percent(float value) => $"{Mathf.RoundToInt(value * 100f)}%";

            var page = new Page(root, Say("menu.settings"));
            void Again()
            {
                page.Close();
                Show(root, services, layoutEditor, back);
            }
            void Choice(string text, Action change) => page.Add(text, () =>
            {
                change();
                services.Save.Save();
                Apply(services);
                Again();
            });

            Choice(Say("settings.language"), () =>
            {
                settings.language = settings.language == ContentRegistry.Marathi ? ContentRegistry.English : ContentRegistry.Marathi;
                services.Analytics.Log(AnalyticsEvents.LanguageChanged,
                    new Dictionary<string, object> { { "language", settings.language } });
            });
            Choice($"{Say("settings.sensitivity")}: {settings.sensitivity:0.0}", () => settings.sensitivity =
                SettingsRules.Step(settings.sensitivity, options.sensitivityMin, options.sensitivityMax, options.sensitivityStep));
            Choice($"{Say("settings.aim_assist")}: {Switch(settings.aimAssist)}", () => settings.aimAssist = !settings.aimAssist);
            var preset = options.graphics.FirstOrDefault(g => g.id == settings.graphics) ?? options.graphics[0];
            Choice($"{Say("settings.graphics")}: {Say(preset.nameKey)}", () =>
                settings.graphics = SettingsRules.Next(options.graphics.Select(g => g.id).ToList(), settings.graphics));
            Choice($"{Say("settings.fps")}: {settings.targetFps}", () =>
                settings.targetFps = SettingsRules.Next(options.frameRates, settings.targetFps));
            Choice($"{Say("settings.music")}: {Percent(settings.musicVolume)}", () =>
                settings.musicVolume = SettingsRules.Step(settings.musicVolume, 0f, 1f, options.volumeStep));
            Choice($"{Say("settings.sfx")}: {Percent(settings.sfxVolume)}", () =>
                settings.sfxVolume = SettingsRules.Step(settings.sfxVolume, 0f, 1f, options.volumeStep));
            Choice($"{Say("settings.kill_cam")}: {Switch(settings.killCam)}", () => settings.killCam = !settings.killCam);
            Choice($"{Say("settings.haptics")}: {Switch(settings.haptics)}", () => settings.haptics = !settings.haptics);

            if (layoutEditor)
                page.Add(Say("settings.layout"), () =>
                {
                    page.Close();
                    new LayoutEditor(root, content, settings, () =>
                    {
                        services.Save.Save();
                        Show(root, services, true, back);
                    });
                });
            page.Add(Say("test.open"), () => TextTest.Build(root, content));
            page.Add(Say("menu.back"), () =>
            {
                page.Close();
                back();
            });
        }

        /// <summary>Settings that act on the engine as a whole.</summary>
        public static void Apply(GameServices services)
        {
            var settings = services.Save.Data.settings;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = settings.targetFps;

            var preset = services.Content.Options.graphics.FirstOrDefault(g => g.id == settings.graphics);
            if (preset != null && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
            {
                pipeline.renderScale = preset.renderScale;
                pipeline.shadowDistance = preset.shadowDistance;
                pipeline.msaaSampleCount = preset.msaa;
            }
        }
    }
}
