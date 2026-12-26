using System;
using System.Collections.Generic;
using System.Linq;
using ModTheDice.Config;
using ModTheDice.Modding;
using ModTheDice.UI;
using UnityEngine;

namespace ModMenu
{
    [ModInitializer("Initialize")]
    public static class ModMenuEntry
    {
        public static ModMenuUI? UI { get; private set; }
        public static ModContext? Context { get; private set; }
        public static ModMenuConfig? Config { get; private set; }

        public static void Initialize(ModContext ctx)
        {
            Context = ctx;
            Config = ModConfigRegistry.Get<ModMenuConfig>(ctx.ModId)
                     ?? ModConfigRegistry.Register<ModMenuConfig>(ctx.ModId);

            // Hand off F8 Mods Manager + Config UI from Core's IMGUI overlay to ModMenu
            ModOverlayUI.ExternalModsMenuActive = true;

            var host = new GameObject("ModTheDice_ModMenuHost");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.hideFlags = HideFlags.HideAndDontSave;

            UI = host.AddComponent<ModMenuUI>();
            UI.Initialize(ctx, Config);

            ModOverlayUI.OnOpenModsMenuRequested = () => UI?.Open();

            // Inject native hand-drawn "模组 / Mods" button into DICEOMANCER's Main Menu
            MainMenuButtonInjector.Install(ctx, Config);

            // Register console command for quick access & automated verification
            ConsoleCommands.RegisterCommand(
                "modmenu",
                "modmenu [open|close|toggle|select <modId>|install [githubUrl]]",
                "Open, close, toggle, jump to a mod, or open the GitHub Mod Downloader inside ModMenu.",
                HandleModMenuCommand,
                CompleteModMenuCommand);

            ctx.Log.Info("Storybook ModMenu active! Click 'Mods' in Main Menu or press F8 anytime.");
        }

        private static string HandleModMenuCommand(string[] args)
        {
            if (UI == null) return "ModMenu UI is not initialized.";
            if (args.Length == 0 || string.Equals(args[0], "toggle", StringComparison.OrdinalIgnoreCase))
            {
                UI.Toggle();
                return $"ModMenu -> {(UI.IsOpen ? "OPEN" : "CLOSED")}";
            }

            var sub = args[0].ToLowerInvariant();
            switch (sub)
            {
                case "open":
                    UI.Open(args.Length > 1 ? args[1] : null);
                    return "ModMenu -> OPEN";
                case "close":
                    UI.Close();
                    return "ModMenu -> CLOSED";
                case "select":
                    if (args.Length < 2)
                    {
                        return "Usage: modmenu select <modId>";
                    }
                    UI.SelectMod(args[1]);
                    return $"ModMenu -> OPEN (selected '{args[1]}')";
                case "install":
                    UI.OpenGitHubInstaller(args.Length > 1 ? args[1] : null);
                    return "ModMenu -> GitHub Downloader OPEN";
                default:
                    return "Usage: modmenu [open|close|toggle|select <modId>|install [githubUrl]]";
            }
        }

        private static IEnumerable<CompletionItem> CompleteModMenuCommand(string[] argsSoFar, int argIndex)
        {
            if (argIndex == 0)
            {
                return new[]
                {
                    new CompletionItem("open", "Open Mod Menu"),
                    new CompletionItem("close", "Close Mod Menu"),
                    new CompletionItem("toggle", "Toggle Mod Menu"),
                    new CompletionItem("select", "Open and select a mod by ID"),
                    new CompletionItem("install", "Open GitHub Mod Downloader panel")
                };
            }

            if (argIndex == 1 && argsSoFar.Length > 0 &&
                (string.Equals(argsSoFar[0], "select", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(argsSoFar[0], "open", StringComparison.OrdinalIgnoreCase)))
            {
                return ModManager.GetAllMods()
                    .Select(m => new CompletionItem(m.Id, m.Name));
            }

            return Enumerable.Empty<CompletionItem>();
        }
    }
}
