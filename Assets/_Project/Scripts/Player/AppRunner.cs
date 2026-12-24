using System;
using System.Collections.Generic;
using GanimiKava.Content;
using GanimiKava.Core;
using GanimiKava.Meta;
using GanimiKava.Services;
using GanimiKava.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace GanimiKava.Player
{
    /// <summary>Moves between the menus and levels. Each has its own runtime scene, so leaving clears it.</summary>
    public static class AppRunner
    {
        private static GameServices services;
        private static Scene current;
        private static int screens;
        private static bool switching;
        private static string difficulty = "normal";
        private static string hero;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            current = default;
            switching = false;
            GameBootstrap.Ready -= Begin;
            GameBootstrap.Ready += Begin;
        }

        private static void Begin(GameServices ready)
        {
            services = ready;
            SettingsMenu.Apply(services);
            AudioDirector.Create(services);
            Page.Clicked = () => AudioDirector.Instance.Play(SoundId.Tap);
            OpenMenu(Menu.Main);
        }

        private enum Menu { Main, Map }

        public static void OpenMap() => OpenMenu(Menu.Map);

        public static void Play(PlayRequest request) => Switch(() =>
            new GameObject("LevelRunner").AddComponent<LevelRunner>().Build(services, request));

        private static void OpenMenu(Menu menu) => Switch(() =>
        {
            if (Camera.main == null)
            {
                var camera = new GameObject("MenuCamera") { tag = "MainCamera" }.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
            }
            AudioDirector.Instance.Music(SoundId.MusicCalm);
            var root = GameUI.CreateRoot(new GameObject("Menu"));
            if (menu == Menu.Map) ShowMap(root);
            else ShowMain(root);
        });

        private static void Switch(Action build)
        {
            // A second tap while the old screen is still unloading is ignored.
            if (switching) return;
            switching = true;
            Time.timeScale = 1f;

            var old = current;
            current = SceneManager.CreateScene($"Screen_{++screens}_{Time.frameCount}");
            SceneManager.SetActiveScene(current);

            void Done()
            {
                switching = false;
                build();
            }

            // Build only once the old screen (and its camera) is gone.
            if (old.IsValid()) SceneManager.UnloadSceneAsync(old).completed += _ => Done();
            else Done();
        }

        private static string Say(string key) => services.Content.Text(key, services.Save.Data.settings.language);

        private static void ShowMain(VisualElement root)
        {
            var page = new Page(root, Say("menu.title"));
            var data = services.Save.Data;
            var content = services.Content;
            var next = Progression.NextRank(content, data.xp);
            var progress = next == null ? data.xp.ToString() : $"{data.xp} / {next.xpRequired}";
            page.Text($"{Say("rank.label")}: {Say(Progression.RankFor(content, data.xp).nameKey)}    "
                      + $"{Say("result.xp")}: {progress}    {Say("result.hons")}: {data.hons}");
            page.Add(Say("menu.campaign"), () =>
            {
                page.Close();
                ShowMap(root);
            });
            page.Add(Say("menu.daily"), () =>
            {
                page.Close();
                MetaMenus.ShowDaily(root, services, () => ShowMain(root));
            });
            page.Add(Say("menu.upgrades"), () =>
            {
                page.Close();
                MetaMenus.ShowUpgrades(root, services, () => ShowMain(root));
            });
            page.Add(Say("menu.achievements"), () =>
            {
                page.Close();
                MetaMenus.ShowAchievements(root, services, () => ShowMain(root));
            });
            page.Add(Say("menu.settings"), () =>
            {
                page.Close();
                SettingsMenu.Show(root, services, true, () => ShowMain(root));
            });
            page.Add(Say("menu.quit"), Application.Quit);
        }

        private static void ShowMap(VisualElement root)
        {
            var content = services.Content;
            var page = new Page(root, Say("menu.campaign"), Say("menu.back"), () =>
            {
                root.Clear();
                ShowMain(root);
            });

            var columns = page.Row();
            foreach (var chapter in Campaign.Chapters(content))
            {
                var column = new VisualElement();
                column.style.alignItems = Align.Center;
                column.style.width = 440;
                columns.Add(column);
                page.Text(Say(chapter.nameKey), 36, column);

                if (chapter.levelIds.Count == 0) page.Text(Say("menu.coming_soon"), 28, column);
                foreach (var id in chapter.levelIds)
                {
                    var open = Campaign.IsOpen(content, services.Save.Data, id);
                    var stars = Campaign.BestStars(services.Save.Data, id);
                    var detail = open ? $"{Say("result.stars")} {stars}/3" : Say("menu.locked");
                    page.Add($"{Say(content.Levels[id].nameKey)}\n{detail}", () =>
                    {
                        page.Close();
                        ShowStory(root, id);
                    }, 400, open, parent: column);
                }
            }
        }

        // The story card, with the difficulty choice.
        private static void ShowStory(VisualElement root, string levelId)
        {
            var content = services.Content;
            var data = services.Save.Data;
            var level = content.Levels[levelId];
            if (!data.IsDifficultyUnlocked(levelId, content.Difficulties[difficulty].unlockAfter)) difficulty = "normal";

            var page = new Page(root, Say(level.nameKey), Say("menu.back"), () =>
            {
                root.Clear();
                ShowMap(root);
            });
            page.Text(Say(content.Chapters[level.chapterId].nameKey), 30);
            page.Text(Say(level.storyKey), 38);
            page.Text(Say("menu.difficulty"), 30);

            var row = page.Row();
            var locked = false;
            var profiles = new List<DifficultyProfile>(content.Difficulties.Values);
            profiles.Sort((a, b) => a.order.CompareTo(b.order));
            foreach (var profile in profiles)
            {
                var open = data.IsDifficultyUnlocked(levelId, profile.unlockAfter);
                locked |= !open;
                var detail = open ? $"{Say("result.stars")} {Campaign.Stars(data, levelId, profile.id)}/3" : Say("menu.locked");
                page.Add($"{Say(profile.nameKey)}\n{detail}", () =>
                {
                    difficulty = profile.id;
                    services.Analytics.Log(AnalyticsEvents.DifficultySelected,
                        new Dictionary<string, object> { { "level", levelId }, { "difficulty", profile.id } });
                    page.Close();
                    ShowStory(root, levelId);
                }, 340, open, profile.id == difficulty, row);
            }
            if (locked) page.Text(Say("menu.hard_locked"), 26);

            // A choice only where the level offers more than one hero.
            if (!level.heroIds.Contains(hero) || !Progression.IsUnlocked(content, data, content.Units[hero]))
                hero = level.heroIds[0];
            if (level.heroIds.Count > 1)
            {
                page.Text(Say("story.hero"), 30);
                var heroes = page.Row();
                foreach (var id in level.heroIds)
                {
                    var unit = content.Units[id];
                    var open = Progression.IsUnlocked(content, data, unit);
                    var detail = open ? "" : $"\n{MetaMenus.Requirement(services, unit)}";
                    page.Add(Say(unit.nameKey) + detail, () =>
                    {
                        hero = id;
                        page.Close();
                        ShowStory(root, levelId);
                    }, 340, open, id == hero, heroes);
                }
            }
            page.Add(Say("menu.start"), () =>
                Play(new PlayRequest { levelId = levelId, difficultyId = difficulty, heroId = hero })).style.backgroundColor = Page.Accent;
        }
    }
}
