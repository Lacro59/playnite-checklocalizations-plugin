using CheckLocalizations.Controls;
using CheckLocalizations.Models;
using CheckLocalizations.Services;
using CheckLocalizations.Views;
using CommonPluginsControls.Views;
using CommonPluginsShared;
using CommonPluginsShared.PlayniteExtended;
using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace CheckLocalizations
{
    /// <summary>
    /// Playnite generic plugin for game localization metadata.
    /// </summary>
    public class CheckLocalizations : PluginExtended<CheckLocalizationsSettingsViewModel, LocalizationsDatabase>
    {
        /// <inheritdoc/>
        public override Guid Id { get; } = Guid.Parse("7ce83cfe-7894-4ad9-957d-7249c0fb3e7d");

        private bool PreventLibraryUpdatedOnStart { get; set; } = true;

        /// <summary>
        /// Initializes a new instance of the <see cref="CheckLocalizations"/> class.
        /// </summary>
        /// <param name="api">Playnite API.</param>
        public CheckLocalizations(IPlayniteAPI api) : base(api, "CheckLocalizations")
        {
            // Custom theme button
            EventManager.RegisterClassHandler(typeof(Button), Button.ClickEvent, new RoutedEventHandler(OnCustomThemeButtonClick));

            // Custom elements integration
            AddCustomElementSupport(new AddCustomElementSupportArgs
            {
                ElementList = new List<string> { "PluginButton", "PluginViewItem", "PluginListLanguages", "PluginFlags" },
                SourceName = PluginDatabase.PluginName
            });

            // Settings integration
            AddSettingsSupport(new AddSettingsSupportArgs
            {
                SourceName = PluginDatabase.PluginName,
                SettingsRoot = $"{nameof(PluginSettingsViewModel)}.{nameof(PluginSettingsViewModel.Settings)}"
            });
        }

        #region Custom event

        /// <summary>
        /// Opens the localization view from a custom theme button.
        /// </summary>
        /// <param name="sender">Event source.</param>
        /// <param name="e">Routed event args.</param>
        public void OnCustomThemeButtonClick(object sender, RoutedEventArgs e)
        {
            try
            {
                string ButtonName = ((Button)sender).Name;
                if (ButtonName == "PART_CustomCheckLocButton")
                {
                    OpenLocalizationsView();
                }
            }
            catch (Exception ex)
            {
                Common.LogError(ex, false, true, PluginDatabase.PluginName);
            }
        }

        #endregion

        #region Theme integration

        /// <inheritdoc/>
        public override IEnumerable<TopPanelItem> GetTopPanelItems()
        {
            yield break;
        }

        /// <inheritdoc/>
        public override Control GetGameViewControl(GetGameViewControlArgs args)
        {
            if (args.Name == "PluginButton")
            {
                return new PluginButton();
            }

            if (args.Name == "PluginViewItem")
            {
                return new PluginViewItem();
            }

            if (args.Name == "PluginListLanguages")
            {
                return new PluginListLanguages();
            }

            if (args.Name == "PluginFlags")
            {
                return new PluginFlags();
            }

            return null;
        }

        #endregion

        #region Menus

        /// <inheritdoc/>
        public override IEnumerable<GameMenuItem> GetGameMenuItems(GetGameMenuItemsArgs args)
        {
            Game gameMenu = args.Games.First();
            List<Guid> ids = args.Games.Select(x => x.Id).ToList();
            GameLocalizations gameLocalizations = PluginDatabase.Get(gameMenu, true);

            List<GameMenuItem> gameMenuItems = new List<GameMenuItem>();

            if (gameLocalizations.HasData)
            {
                gameMenuItems.Add(new GameMenuItem
                {
                    MenuSection = ResourceProvider.GetString("LOCCheckLocalizations"),
                    Description = ResourceProvider.GetString("LOCCheckLocalizationsGameMenuPluginView"),
                    Action = (gameMenuItem) =>
                    {
                        OpenLocalizationsView();
                    }
                });

                gameMenuItems.Add(new GameMenuItem
                {
                    MenuSection = ResourceProvider.GetString("LOCCheckLocalizations"),
                    Description = "-"
                });
            }

            if (PluginSettingsViewModel.Settings.UpdateWhenHasManual || !gameLocalizations.HasManual())
            {
                gameMenuItems.Add(new GameMenuItem
                {
                    MenuSection = ResourceProvider.GetString("LOCCheckLocalizations"),
                    Description = ResourceProvider.GetString("LOCCommonRefreshGameData"),
                    Action = (gameMenuItem) =>
                    {
                        if (ids.Count == 1)
                        {
                            PluginDatabase.Refresh(gameMenu.Id);
                        }
                        else
                        {
                            PluginDatabase.Refresh(ids);
                        }
                    }
                });
            }

            gameMenuItems.Add(new GameMenuItem
            {
                MenuSection = ResourceProvider.GetString("LOCCheckLocalizations"),
                Description = ResourceProvider.GetString("LOCCheckLocalizationsGameMenuAddLanguage"),
                Action = (mainMenuItem) =>
                {
                    CheckLocalizationsEditManual ViewExtension = new CheckLocalizationsEditManual(gameMenu);
                    WindowOptions windowOptions = new WindowOptions
                    {
                        ShowMinimizeButton = false,
                        ShowMaximizeButton = false,
                        ShowCloseButton = true,
                        WindowPersistenceKey = "CheckLocalizations.EditManual"
                    };
                    Window windowExtension = PlayniteUiHelper.CreateExtensionWindow(PluginDatabase.PluginName, ViewExtension, windowOptions);
                    _ = windowExtension.ShowDialog();
                }
            });

            if (gameLocalizations.HasData)
            {
                gameMenuItems.Add(new GameMenuItem
                {
                    MenuSection = ResourceProvider.GetString("LOCCheckLocalizations"),
                    Description = ResourceProvider.GetString("LOCCommonDeleteGameData"),
                    Action = (mainMenuItem) =>
                    {
                        _ = ids.Count == 1 ? PluginDatabase.RemoveWithManual(gameMenu.Id) : PluginDatabase.RemoveWithManual(ids);
                    }
                });
            }

#if DEBUG
            gameMenuItems.Add(new GameMenuItem
            {
                MenuSection = ResourceProvider.GetString("LOCCheckLocalizations"),
                Description = "-"
            });
            gameMenuItems.Add(new GameMenuItem
            {
                MenuSection = ResourceProvider.GetString("LOCCheckLocalizations"),
                Description = "Test",
                Action = (mainMenuItem) =>
                {
                }
            });
#endif

            return gameMenuItems;
        }

        /// <inheritdoc/>
        public override IEnumerable<MainMenuItem> GetMainMenuItems(GetMainMenuItemsArgs args)
        {
            string MenuInExtensions = string.Empty;
            if (PluginSettingsViewModel.Settings.MenuInExtensions)
            {
                MenuInExtensions = "@";
            }

            List<MainMenuItem> mainMenuItems = new List<MainMenuItem>
            {
                new MainMenuItem
                {
                    MenuSection = MenuInExtensions + ResourceProvider.GetString("LOCCheckLocalizations"),
                    Description = ResourceProvider.GetString("LOCCommonDownloadPluginData"),
                    Action = (mainMenuItem) =>
                    {
                        PluginDatabase.GetSelectData();
                    }
                }
            };

            if (PluginDatabase.PluginSettings.EnableTag)
            {
                mainMenuItems.Add(new MainMenuItem
                {
                    MenuSection = MenuInExtensions + ResourceProvider.GetString("LOCCheckLocalizations"),
                    Description = "-"
                });

                mainMenuItems.Add(new MainMenuItem
                {
                    MenuSection = MenuInExtensions + ResourceProvider.GetString("LOCCheckLocalizations"),
                    Description = ResourceProvider.GetString("LOCCommonAddTPlugin"),
                    Action = (mainMenuItem) =>
                    {
                        PluginDatabase.AddTagSelectData();
                    }
                });
                mainMenuItems.Add(new MainMenuItem
                {
                    MenuSection = MenuInExtensions + ResourceProvider.GetString("LOCCheckLocalizations"),
                    Description = ResourceProvider.GetString("LOCCommonAddAllTags"),
                    Action = (mainMenuItem) =>
                    {
                        PluginDatabase.AddTagAllGames();
                    }
                });
                mainMenuItems.Add(new MainMenuItem
                {
                    MenuSection = MenuInExtensions + ResourceProvider.GetString("LOCCheckLocalizations"),
                    Description = ResourceProvider.GetString("LOCCommonRemoveAllTags"),
                    Action = (mainMenuItem) =>
                    {
                        PluginDatabase.RemoveTagAllGames();
                    }
                });
            }

            mainMenuItems.Add(new MainMenuItem
            {
                MenuSection = MenuInExtensions + ResourceProvider.GetString("LOCCheckLocalizations"),
                Description = "-"
            });
            mainMenuItems.Add(new MainMenuItem
            {
                MenuSection = MenuInExtensions + ResourceProvider.GetString("LOCCheckLocalizations"),
                Description = ResourceProvider.GetString("LOCCommonViewNoData"),
                Action = (mainMenuItem) =>
                {
                    WindowOptions windowOptions = new WindowOptions
                    {
                        ShowMinimizeButton = false,
                        ShowMaximizeButton = false,
                        ShowCloseButton = true,
                        EnableWindowPersistence = false
                    };

                    ListWithNoData ViewExtension = new ListWithNoData(PluginDatabase);
                    Window windowExtension = PlayniteUiHelper.CreateExtensionWindow(ResourceProvider.GetString("LOCCheckLocalizations"), ViewExtension, windowOptions);
                    _ = windowExtension.ShowDialog();
                }
            });

            mainMenuItems.Add(new MainMenuItem
            {
                MenuSection = MenuInExtensions + ResourceProvider.GetString("LOCCheckLocalizations"),
                Description = "-"
            });

            mainMenuItems.Add(new MainMenuItem
            {
                MenuSection = MenuInExtensions + ResourceProvider.GetString("LOCCheckLocalizations"),
                Description = ResourceProvider.GetString("LOCCommonDeletePluginData"),
                Action = (mainMenuItem) =>
                {
                    _ = PluginDatabase.ClearDatabase()
                        ? PlayniteApi.Dialogs.ShowMessage(ResourceProvider.GetString("LOCCommonDataRemove"), PluginDatabase.PluginName)
                        : PlayniteApi.Dialogs.ShowErrorMessage(ResourceProvider.GetString("LOCCommonDataErrorRemove"), PluginDatabase.PluginName);
                }
            });

#if DEBUG
            mainMenuItems.Add(new MainMenuItem
            {
                MenuSection = MenuInExtensions + ResourceProvider.GetString("LOCCheckLocalizations"),
                Description = "-"
            });
            mainMenuItems.Add(new MainMenuItem
            {
                MenuSection = MenuInExtensions + ResourceProvider.GetString("LOCCheckLocalizations"),
                Description = "Test",
                Action = (mainMenuItem) =>
                {
                }
            });
#endif

            return mainMenuItems;
        }

        #endregion

        #region Game event

        /// <inheritdoc/>
        public override void OnGameSelected(OnGameSelectedEventArgs args)
        {
            try
            {
                if (args.NewValue?.Count == 1)
                {
                    PluginDatabase.GameContext = args.NewValue[0];
                    PluginDatabase.SetThemesResources(PluginDatabase.GameContext);
                }
            }
            catch (Exception ex)
            {
                Common.LogError(ex, false, true, PluginDatabase.PluginName);
            }
        }

        /// <inheritdoc/>
        public override void OnGameInstalled(OnGameInstalledEventArgs args)
        {
        }

        /// <inheritdoc/>
        public override void OnGameUninstalled(OnGameUninstalledEventArgs args)
        {
        }

        /// <inheritdoc/>
        public override void OnGameStarting(OnGameStartingEventArgs args)
        {
        }

        /// <inheritdoc/>
        public override void OnGameStarted(OnGameStartedEventArgs args)
        {
        }

        /// <inheritdoc/>
        public override void OnGameStopped(OnGameStoppedEventArgs args)
        {
        }

        #endregion

        #region Application event

        /// <inheritdoc/>
        public override void OnApplicationStarted(OnApplicationStartedEventArgs args)
        {
            _ = Task.Run(() =>
            {
                Thread.Sleep(10000);
                PreventLibraryUpdatedOnStart = false;
            });
        }

        /// <inheritdoc/>
        public override void OnApplicationStopped(OnApplicationStoppedEventArgs args)
        {
        }

        #endregion

        /// <inheritdoc/>
        public override void OnLibraryUpdated(OnLibraryUpdatedEventArgs args)
        {
            if (PluginSettingsViewModel.Settings.AutoImport && !PreventLibraryUpdatedOnStart)
            {
                PluginDatabase.RefreshRecent();
                PluginSettingsViewModel.Settings.LastAutoLibUpdateAssetsDownload = DateTime.Now;
                SavePluginSettings(PluginSettingsViewModel.Settings);
            }
        }

        #region Settings

        /// <inheritdoc/>
        public override ISettings GetSettings(bool firstRunSettings)
        {
            return PluginSettingsViewModel;
        }

        /// <inheritdoc/>
        public override UserControl GetSettingsView(bool firstRunSettings)
        {
            return new CheckLocalizationsSettingsView();
        }

        #endregion

        private static void OpenLocalizationsView()
        {
            CheckLocalizationsView ViewExtension = new CheckLocalizationsView();
            WindowOptions windowOptions = new WindowOptions
            {
                ShowMinimizeButton = false,
                ShowMaximizeButton = true,
                ShowCloseButton = true,
                WindowPersistenceKey = "CheckLocalizations.View"
            };
            Window windowExtension = PlayniteUiHelper.CreateExtensionWindow(PluginDatabase.PluginName, ViewExtension, windowOptions);
            _ = windowExtension.ShowDialog();
        }
    }
}
