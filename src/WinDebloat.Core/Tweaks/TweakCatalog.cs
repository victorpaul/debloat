using Microsoft.Win32;
using WinDebloat.Core.Localization;
using WinDebloat.Core.State;
using WinDebloat.Core.SystemAccess;
using WinDebloat.Core.Tweaks.Actions;

namespace WinDebloat.Core.Tweaks;

public sealed class TweakCatalog
{
    private const RegistryHive Machine = RegistryHive.LocalMachine;
    private const RegistryHive User = RegistryHive.CurrentUser;
    private const string ContentDelivery = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
    private const string ExplorerAdvanced = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

    private readonly ISystemRegistry registry;
    private readonly ICommandRunner runner;
    private readonly TweakStateStore store;
    private readonly AppxPackageInventory inventory;

    private TweakCatalog(ISystemRegistry registry, ICommandRunner runner, TweakStateStore store, AppxPackageInventory inventory)
    {
        this.registry = registry;
        this.runner = runner;
        this.store = store;
        this.inventory = inventory;
    }

    public static IReadOnlyList<Tweak> Create(ISystemRegistry registry, ICommandRunner runner, TweakStateStore store, AppxPackageInventory inventory)
    {
        var catalog = new TweakCatalog(registry, runner, store, inventory);
        return [.. catalog.TelemetryTweaks(), .. catalog.PopupAndAdTweaks(), .. catalog.BloatwareTweaks(), .. catalog.PerformanceTweaks()];
    }

    private IEnumerable<Tweak> TelemetryTweaks()
    {
        const TweakGroup group = TweakGroup.Telemetry;
        yield return NewTweak("telemetry.policy", group,
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0),
             Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "DoNotShowFeedbackNotifications", 1),
             Dword(User, @"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0)]);
        yield return NewTweak("telemetry.services", group,
            [Service("DiagTrack"), Service("dmwappushservice")]);
        yield return NewTweak("telemetry.tasks", group,
            [Task(@"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser"),
             Task(@"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser Exp"),
             Task(@"\Microsoft\Windows\Application Experience\ProgramDataUpdater"),
             Task(@"\Microsoft\Windows\Autochk\Proxy"),
             Task(@"\Microsoft\Windows\Customer Experience Improvement Program\Consolidator"),
             Task(@"\Microsoft\Windows\Customer Experience Improvement Program\UsbCeip"),
             Task(@"\Microsoft\Windows\Device Information\Device"),
             Task(@"\Microsoft\Windows\Device Information\Device User"),
             Task(@"\Microsoft\Windows\DiskDiagnostic\Microsoft-Windows-DiskDiagnosticDataCollector"),
             Task(@"\Microsoft\Windows\Feedback\Siuf\DmClient"),
             Task(@"\Microsoft\Windows\Feedback\Siuf\DmClientOnScenarioDownload")]);
        yield return NewTweak("telemetry.advertising-id", group,
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\AdvertisingInfo", "DisabledByGroupPolicy", 1),
             Dword(User, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0)]);
        yield return NewTweak("telemetry.activity-history", group,
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\System", "EnableActivityFeed", 0),
             Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", 0),
             Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\System", "UploadUserActivities", 0)]);
        yield return NewTweak("telemetry.tailored-experiences", group,
            [Dword(User, @"Software\Policies\Microsoft\Windows\CloudContent", "DisableTailoredExperiencesWithDiagnosticData", 1),
             Dword(User, @"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0)]);
        yield return NewTweak("telemetry.recall", group,
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1)]);
        yield return NewTweak("telemetry.inking-typing", group,
            [Dword(User, @"Software\Microsoft\InputPersonalization", "RestrictImplicitInkCollection", 1),
             Dword(User, @"Software\Microsoft\InputPersonalization", "RestrictImplicitTextCollection", 1),
             Dword(User, @"Software\Microsoft\InputPersonalization\TrainedDataStore", "HarvestContacts", 0),
             Dword(User, @"Software\Microsoft\Input\TIPC", "Enabled", 0)]);
        yield return NewTweak("telemetry.online-speech", group,
            [Dword(User, @"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 0)]);
        yield return NewTweak("telemetry.app-launch-tracking", group,
            [Dword(User, ExplorerAdvanced, "Start_TrackProgs", 0)]);
        yield return NewTweak("telemetry.app-compat", group,
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\AppCompat", "AITEnable", 0)]);
        yield return NewTweak("telemetry.edge", group,
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Edge", "DiagnosticData", 0),
             Dword(Machine, @"SOFTWARE\Policies\Microsoft\Edge", "PersonalizationReportingEnabled", 0)]);
        yield return NewTweak("telemetry.defender-samples", group,
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows Defender\Spynet", "SubmitSamplesConsent", 2)]);
        yield return NewTweak("telemetry.powershell", group,
            [new RegistryStringAction(registry, store, Machine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment", "POWERSHELL_TELEMETRY_OPTOUT", "1")]);
        yield return NewTweak("telemetry.error-reporting", group,
            [Service("WerSvc"),
             Task(@"\Microsoft\Windows\Windows Error Reporting\QueueReporting")]);
    }

    private IEnumerable<Tweak> PopupAndAdTweaks()
    {
        const TweakGroup group = TweakGroup.PopupsAndAds;
        yield return NewTweak("ads.auto-install", group,
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures", 1),
             Dword(User, ContentDelivery, "SilentInstalledAppsEnabled", 0),
             Dword(User, ContentDelivery, "OemPreInstalledAppsEnabled", 0),
             Dword(User, ContentDelivery, "PreInstalledAppsEnabled", 0),
             Dword(User, ContentDelivery, "ContentDeliveryAllowed", 0)]);
        yield return NewTweak("ads.tips-suggestions", group,
            [Dword(User, ContentDelivery, "SubscribedContentEnabled", 0),
             Dword(User, ContentDelivery, "SystemPaneSuggestionsEnabled", 0),
             Dword(User, ContentDelivery, "SoftLandingEnabled", 0),
             Dword(User, ContentDelivery, "SubscribedContent-310093Enabled", 0),
             Dword(User, ContentDelivery, "SubscribedContent-338388Enabled", 0),
             Dword(User, ContentDelivery, "SubscribedContent-338389Enabled", 0),
             Dword(User, ContentDelivery, "SubscribedContent-338393Enabled", 0),
             Dword(User, ContentDelivery, "SubscribedContent-353694Enabled", 0),
             Dword(User, ContentDelivery, "SubscribedContent-353696Enabled", 0),
             Dword(User, @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.Suggested", "Enabled", 0)]);
        yield return NewTweak("ads.account-nags", group,
            [Dword(User, @"Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement", "ScoobeSystemSettingEnabled", 0),
             Dword(User, ExplorerAdvanced, "Start_AccountNotifications", 0),
             Dword(User, @"Software\Microsoft\Windows\CurrentVersion\SystemSettings\AccountNotifications", "EnableAccountNotifications", 0)]);
        yield return NewTweak("ads.lock-screen", group,
            [Dword(User, ContentDelivery, "RotatingLockScreenEnabled", 0),
             Dword(User, ContentDelivery, "RotatingLockScreenOverlayEnabled", 0),
             Dword(User, ContentDelivery, "SubscribedContent-338387Enabled", 0)]);
        yield return NewTweak("ads.start-recommendations", group,
            [Dword(User, ExplorerAdvanced, "Start_IrisRecommendations", 0)]);
        yield return NewTweak("ads.web-search", group,
            [Dword(User, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1),
             Dword(User, @"Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", 0)]);
        yield return NewTweak("ads.widgets", group,
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0)]);
        yield return NewTweak("ads.copilot", group,
            [Dword(User, @"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1),
             Dword(User, ExplorerAdvanced, "ShowCopilotButton", 0)]);
        yield return NewTweak("ads.explorer-sync", group,
            [Dword(User, ExplorerAdvanced, "ShowSyncProviderNotifications", 0)]);
        yield return NewTweak("ads.onedrive", group,
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\OneDrive", "DisableFileSyncNGSC", 1)]);
    }

    private IEnumerable<Tweak> BloatwareTweaks()
    {
        (string Package, string Name)[] apps =
        [
            ("Microsoft.MicrosoftOfficeHub", "Microsoft 365 (Office) hub"),
            ("Microsoft.OutlookForWindows", "Outlook (new)"),
            ("MSTeams", "Microsoft Teams"),
            ("MicrosoftTeams", "Microsoft Teams (personal)"),
            ("Microsoft.Copilot", "Copilot app"),
            ("Clipchamp.Clipchamp", "Clipchamp"),
            ("Microsoft.BingNews", "News"),
            ("Microsoft.BingWeather", "Weather"),
            ("Microsoft.BingSearch", "Bing Search"),
            ("Microsoft.GetHelp", "Get Help"),
            ("Microsoft.Getstarted", "Tips"),
            ("Microsoft.MicrosoftSolitaireCollection", "Solitaire Collection"),
            ("Microsoft.People", "People"),
            ("Microsoft.PowerAutomateDesktop", "Power Automate"),
            ("Microsoft.Todos", "Microsoft To Do"),
            ("Microsoft.WindowsFeedbackHub", "Feedback Hub"),
            ("Microsoft.WindowsMaps", "Maps"),
            ("Microsoft.YourPhone", "Phone Link"),
            ("Microsoft.549981C3F5F10", "Cortana"),
            ("Microsoft.Windows.DevHome", "Dev Home"),
        ];
        return apps.Select(app => new Tweak($"bloat.{app.Package}", TweakGroup.Bloatware, app.Name,
            LocalizedTexts.Tweaks.Format("bloat.Description", app.Package),
            [new AppxRemovalAction(inventory, runner, app.Package)]));
    }

    private IEnumerable<Tweak> PerformanceTweaks()
    {
        const TweakGroup group = TweakGroup.Performance;
        yield return NewTweak("perf.ultimate-power-plan", group,
            [new UltimatePowerPlanAction(runner, store)]);
        yield return NewTweak("perf.game-mode", group,
            [Dword(User, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1)]);
        yield return NewTweak("perf.gpu-scheduling", group,
            [Dword(Machine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2)]);
        yield return NewTweak("perf.game-dvr", group,
            [Dword(User, @"System\GameConfigStore", "GameDVR_Enabled", 0),
             Dword(User, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0)]);
        yield return NewTweak("perf.background-apps", group,
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsRunInBackground", 2)]);
        yield return NewTweak("perf.search-indexing", group,
            [Service("WSearch")]);
    }

    private static Tweak NewTweak(string id, TweakGroup group, IReadOnlyList<ITweakAction> actions) =>
        new(id, group, LocalizedTexts.Tweaks.Get($"{id}.Name"), LocalizedTexts.Tweaks.Get($"{id}.Description"), actions);

    private RegistryDwordAction Dword(RegistryHive hive, string keyPath, string valueName, int value) =>
        new(registry, store, hive, keyPath, valueName, value);

    private ServiceDisableAction Service(string serviceName) => new(registry, runner, store, serviceName);

    private ScheduledTaskDisableAction Task(string taskPath) => new(runner, store, taskPath);
}
