using Microsoft.Win32;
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
        yield return new Tweak("telemetry.policy", group, "Minimum diagnostic data",
            "Sets the diagnostic data policy to the lowest level and turns off feedback notifications. On Windows Pro, the lowest level that is honored is 'Required'.",
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0),
             Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "DoNotShowFeedbackNotifications", 1),
             Dword(User, @"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0)]);
        yield return new Tweak("telemetry.services", group, "Disable telemetry services",
            "Disables the Connected User Experiences and Telemetry service (DiagTrack) and the WAP push message routing service.",
            [Service("DiagTrack"), Service("dmwappushservice")]);
        yield return new Tweak("telemetry.tasks", group, "Disable telemetry scheduled tasks",
            "Disables tasks that collect compatibility, usage and disk data and send it to Microsoft.",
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
        yield return new Tweak("telemetry.advertising-id", group, "Disable advertising ID",
            "Stops apps from using a per-user advertising ID.",
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\AdvertisingInfo", "DisabledByGroupPolicy", 1),
             Dword(User, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0)]);
        yield return new Tweak("telemetry.activity-history", group, "Disable activity history",
            "Stops Windows from collecting and uploading the apps and files you use.",
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\System", "EnableActivityFeed", 0),
             Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", 0),
             Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\System", "UploadUserActivities", 0)]);
        yield return new Tweak("telemetry.tailored-experiences", group, "Disable tailored experiences",
            "Stops Microsoft from using diagnostic data for personal tips and ads.",
            [Dword(User, @"Software\Policies\Microsoft\Windows\CloudContent", "DisableTailoredExperiencesWithDiagnosticData", 1),
             Dword(User, @"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0)]);
        yield return new Tweak("telemetry.recall", group, "Disable Recall snapshots",
            "Stops Windows Recall from saving screenshots of your activity.",
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1)]);
        yield return new Tweak("telemetry.inking-typing", group, "Disable inking and typing data",
            "Stops Windows from collecting what you type and write by hand, and your contacts, to improve recognition.",
            [Dword(User, @"Software\Microsoft\InputPersonalization", "RestrictImplicitInkCollection", 1),
             Dword(User, @"Software\Microsoft\InputPersonalization", "RestrictImplicitTextCollection", 1),
             Dword(User, @"Software\Microsoft\InputPersonalization\TrainedDataStore", "HarvestContacts", 0),
             Dword(User, @"Software\Microsoft\Input\TIPC", "Enabled", 0)]);
        yield return new Tweak("telemetry.online-speech", group, "Disable online speech recognition",
            "Voice input no longer sends your voice to Microsoft. Voice typing may stop working.",
            [Dword(User, @"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 0)]);
        yield return new Tweak("telemetry.app-launch-tracking", group, "Disable app launch tracking",
            "Windows stops tracking which apps you start. The 'Most used' list in Start becomes empty.",
            [Dword(User, ExplorerAdvanced, "Start_TrackProgs", 0)]);
        yield return new Tweak("telemetry.app-compat", group, "Disable application telemetry",
            "Turns off the Application Impact Telemetry agent, which reports how apps are used.",
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\AppCompat", "AITEnable", 0)]);
        yield return new Tweak("telemetry.edge", group, "Disable Edge diagnostic data",
            "Edge stops sending diagnostic data and browsing data for personal ads. Edge shows 'Managed by your organization'.",
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Edge", "DiagnosticData", 0),
             Dword(Machine, @"SOFTWARE\Policies\Microsoft\Edge", "PersonalizationReportingEnabled", 0)]);
        yield return new Tweak("telemetry.defender-samples", group, "Disable Defender sample submission",
            "Defender no longer sends your files to Microsoft for analysis. Protection still works.",
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows Defender\Spynet", "SubmitSamplesConsent", 2)]);
        yield return new Tweak("telemetry.powershell", group, "Disable PowerShell 7 telemetry",
            "Sets POWERSHELL_TELEMETRY_OPTOUT=1 for all users. Takes effect after sign-out.",
            [new RegistryStringAction(registry, store, Machine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment", "POWERSHELL_TELEMETRY_OPTOUT", "1")]);
        yield return new Tweak("telemetry.error-reporting", group, "Disable Windows Error Reporting",
            "Crash reports are no longer sent to Microsoft.",
            [Service("WerSvc"),
             Task(@"\Microsoft\Windows\Windows Error Reporting\QueueReporting")]);
    }

    private IEnumerable<Tweak> PopupAndAdTweaks()
    {
        const TweakGroup group = TweakGroup.PopupsAndAds;
        yield return new Tweak("ads.auto-install", group, "Stop automatic app installs",
            "Stops Windows from installing suggested and sponsored apps by itself.",
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures", 1),
             Dword(User, ContentDelivery, "SilentInstalledAppsEnabled", 0),
             Dword(User, ContentDelivery, "OemPreInstalledAppsEnabled", 0),
             Dword(User, ContentDelivery, "PreInstalledAppsEnabled", 0),
             Dword(User, ContentDelivery, "ContentDeliveryAllowed", 0)]);
        yield return new Tweak("ads.tips-suggestions", group, "Disable tips and suggestions",
            "Turns off tips, the welcome experience, and suggestions in Start and Settings.",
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
        yield return new Tweak("ads.account-nags", group, "Stop Microsoft account reminders",
            "Turns off 'Finish setting up your device' and the sign-in reminders in Start and Settings.",
            [Dword(User, @"Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement", "ScoobeSystemSettingEnabled", 0),
             Dword(User, ExplorerAdvanced, "Start_AccountNotifications", 0),
             Dword(User, @"Software\Microsoft\Windows\CurrentVersion\SystemSettings\AccountNotifications", "EnableAccountNotifications", 0)]);
        yield return new Tweak("ads.lock-screen", group, "Disable lock screen ads",
            "Turns off Spotlight pictures, fun facts and tips on the lock screen.",
            [Dword(User, ContentDelivery, "RotatingLockScreenEnabled", 0),
             Dword(User, ContentDelivery, "RotatingLockScreenOverlayEnabled", 0),
             Dword(User, ContentDelivery, "SubscribedContent-338387Enabled", 0)]);
        yield return new Tweak("ads.start-recommendations", group, "Disable Start menu recommendations",
            "Hides recommended apps and websites in the Start menu.",
            [Dword(User, ExplorerAdvanced, "Start_IrisRecommendations", 0)]);
        yield return new Tweak("ads.web-search", group, "Disable Bing in Start search",
            "Start search shows only local results.",
            [Dword(User, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1),
             Dword(User, @"Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", 0)]);
        yield return new Tweak("ads.widgets", group, "Disable Widgets",
            "Removes the Widgets board and news feed from the taskbar.",
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0)]);
        yield return new Tweak("ads.copilot", group, "Disable Copilot",
            "Turns off Windows Copilot and hides its taskbar button.",
            [Dword(User, @"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1),
             Dword(User, ExplorerAdvanced, "ShowCopilotButton", 0)]);
        yield return new Tweak("ads.explorer-sync", group, "Disable File Explorer ads",
            "Hides OneDrive and Microsoft 365 suggestions in File Explorer.",
            [Dword(User, ExplorerAdvanced, "ShowSyncProviderNotifications", 0)]);
        yield return new Tweak("ads.onedrive", group, "Disable OneDrive",
            "Blocks OneDrive sync and its sign-in prompts. Files already in OneDrive stay online.",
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
            $"Removes {app.Package} for all users. Reinstall from the Microsoft Store if needed.",
            [new AppxRemovalAction(inventory, runner, app.Package)]));
    }

    private IEnumerable<Tweak> PerformanceTweaks()
    {
        const TweakGroup group = TweakGroup.Performance;
        yield return new Tweak("perf.ultimate-power-plan", group, "Ultimate Performance power plan",
            "Creates and activates the Ultimate Performance plan. Uses more power at idle.",
            [new UltimatePowerPlanAction(runner, store)]);
        yield return new Tweak("perf.game-mode", group, "Game Mode on",
            "Windows gives priority to the game you are playing.",
            [Dword(User, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1)]);
        yield return new Tweak("perf.gpu-scheduling", group, "Hardware GPU scheduling on",
            "Lets the GPU manage its own memory. Needs a restart. Needs a supported GPU and driver.",
            [Dword(Machine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2)]);
        yield return new Tweak("perf.game-dvr", group, "Disable background game recording",
            "Turns off Game DVR, which records gameplay in the background.",
            [Dword(User, @"System\GameConfigStore", "GameDVR_Enabled", 0),
             Dword(User, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0)]);
        yield return new Tweak("perf.background-apps", group, "Disable background Store apps",
            "Store apps can't run in the background. Desktop programs are not affected.",
            [Dword(Machine, @"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsRunInBackground", 2)]);
        yield return new Tweak("perf.search-indexing", group, "Disable search indexing",
            "Stops the Windows Search indexer. Start and File Explorer search become slower.",
            [Service("WSearch")]);
    }

    private RegistryDwordAction Dword(RegistryHive hive, string keyPath, string valueName, int value) =>
        new(registry, store, hive, keyPath, valueName, value);

    private ServiceDisableAction Service(string serviceName) => new(registry, runner, store, serviceName);

    private ScheduledTaskDisableAction Task(string taskPath) => new(runner, store, taskPath);
}
