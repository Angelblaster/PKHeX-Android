using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Styling;
using Avalonia.Threading;
using PKHeX.Core;
using PKHeX.Core.AutoMod;
using PKHeX.Mobile;
using PKHeX.Mobile.Services;
using PKHeX.Mobile.ViewModels;
using PKHeX.Mobile.Views;

var outDir = args.Length > 0 ? args[0] : "shots";
Directory.CreateDirectory(outDir);

await PKHeXRuntime.InitializeAsync();

if (Environment.GetEnvironmentVariable("DEXTEST") == "1")
{
    var dsav = BlankSaveFile.Get(GameVersion.SL, "앤젤", LanguageID.Korean);
    PKHeXRuntime.OnSaveLoaded(dsav);
    foreach (ushort sp in new ushort[] { 25, 1, 906, 445 })
    {
        var sw1 = System.Diagnostics.Stopwatch.StartNew();
        var okk = dsav.GetRandomEncounter(sp, 0, false, false, out var rpk);
        Console.WriteLine($"{sp}: {okk} {rpk?.Species} legal={(rpk is null ? false : new LegalityAnalysis(rpk).Valid)} {sw1.ElapsedMilliseconds}ms");
    }
    var sw = System.Diagnostics.Stopwatch.StartNew();
    var dex = dsav.GenerateLivingDex(dsav.Personal, new LivingDexConfig { TransferVersion = GameVersion.SL }).ToList();
    var legal = dex.Count(p => new LegalityAnalysis(p).Valid);
    Console.WriteLine($"LivingDex: {dex.Count} generated, {legal} legal, {sw.Elapsed.TotalSeconds:F0}s");
    return;
}

// 데모 세이브: 스칼렛 빈 세이브 + ALM 으로 몇 마리 생성
var sav = BlankSaveFile.Get(GameVersion.SL, "앤젤", LanguageID.Korean);
string[] sets =
[
    "Pikachu @ Light Ball\nAbility: Lightning Rod\nTera Type: Electric\nEVs: 252 Atk / 4 SpD / 252 Spe\nJolly Nature\n- Volt Tackle\n- Surf\n- Fake Out\n- Protect",
    "Garchomp @ Choice Scarf\nAbility: Rough Skin\nShiny: Yes\nTera Type: Ground\nEVs: 252 Atk / 4 SpD / 252 Spe\nJolly Nature\n- Earthquake\n- Outrage\n- Stone Edge\n- Poison Jab",
    "Gholdengo @ Choice Specs\nAbility: Good as Gold\nTera Type: Steel\nEVs: 252 SpA / 4 SpD / 252 Spe\nModest Nature\n- Make It Rain\n- Shadow Ball\n- Nasty Plot\n- Recover",
    "Meowscarada @ Focus Sash\nAbility: Protean\nTera Type: Grass\nJolly Nature\n- Flower Trick\n- Knock Off\n- U-turn\n- Sucker Punch",
    "Dragonite @ Heavy-Duty Boots\nAbility: Multiscale\nShiny: Yes\nTera Type: Normal\nAdamant Nature\n- Dragon Dance\n- Extreme Speed\n- Earthquake\n- Roost",
    "Kingambit @ Leftovers\nAbility: Supreme Overlord\nTera Type: Dark\nAdamant Nature\n- Kowtow Cleave\n- Sucker Punch\n- Iron Head\n- Swords Dance",
    "Eevee\nAbility: Adaptability\nTera Type: Normal\n- Tackle",
    "Sprigatito\nTera Type: Grass\n- Leafage",
    "Fuecoco\nTera Type: Fire\n- Ember",
    "Quaxly\nTera Type: Water\n- Water Gun",
    "Gardevoir @ Choice Scarf\nAbility: Trace\nTera Type: Fairy\nTimid Nature\n- Moonblast\n- Psychic\n- Mystical Fire\n- Trick",
    "Iron Valiant @ Booster Energy\nAbility: Quark Drive\nTera Type: Fairy\nNaive Nature\n- Moonblast\n- Close Combat\n- Knock Off\n- Encore",
];
PKHeXRuntime.OnSaveLoaded(sav);
int slot = 0, ok = 0;
foreach (var text in sets)
{
    var set = new ShowdownSet(text);
    var res = sav.GetLegalFromSet(set);
    var valid = new LegalityAnalysis(res.Created).Valid;
    Console.WriteLine($"{set.Species,5} {res.Status} legal={valid}");
    if (valid) ok++;
    sav.SetBoxSlotAtIndex(res.Created, 0, slot++);
}
Console.WriteLine($"ALM: {ok}/{sets.Length} legal");
// 일부러 부적법 1마리
var bad = sav.GetBoxSlotAtIndex(0, 0).Clone();
bad.IV_ATK = 31; bad.CurrentLevel = 1; bad.Move1 = (ushort)Move.Judgment;
sav.SetBoxSlotAtIndex(bad, 0, 14);
sav.SetPartySlotAtIndex(sav.GetBoxSlotAtIndex(0, 1), 0);

AppBuilder.Configure<App>()
    .UseSkia()
    .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
    .UsePKHeXFonts()
    .SetupWithoutStarting();


async Task Shot(string name, double w, double h, Action<MainViewModel> setup, ThemeVariant? theme = null, int tab = -1)
{
    var vm = new MainViewModel();
    while (!vm.IsReady) await Task.Delay(50);
    vm.SetSave(sav, null, "main (스칼렛)");
    var window = new Window { Width = w, Height = h, Content = new MainView(), DataContext = vm };
    if (theme is not null) Application.Current!.RequestedThemeVariant = theme;
    window.Show();
    setup(vm);
    if (tab >= 0)
    {
        for (int i = 0; i < 5; i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(40); }
        foreach (var tc in Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(window).OfType<TabControl>())
            tc.SelectedIndex = tab;
    }
    for (int i = 0; i < 20; i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(40); }
    AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    var frame = window.CaptureRenderedFrame();
    frame?.Save(Path.Combine(outDir, name + ".png"));
    Console.WriteLine($"saved {name} ({w}x{h})");
    window.Close();
    Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
}

void Pick(MainViewModel vm, int idx) => vm.Box.TapCommand.Execute(vm.Box.Slots[idx]);

var done = new System.Threading.CancellationTokenSource();
Dispatcher.UIThread.Post(async () =>
{
    try
    {
        // 폰 (세로, 약 412x915dp)
        await Shot("s8u_port", 924, 1480, vm => { Pick(vm, 0); vm.Page = AppPage.LiveHex; });
        await Shot("s8u_land", 1480, 924, vm => Pick(vm, 1));
        await Shot("s8u_port_dark", 924, 1480, vm => Pick(vm, 2), ThemeVariant.Dark);
        await Shot("phone_box", 412, 915, vm => Pick(vm, 1));
        await Shot("phone_editor", 412, 915, vm => { Pick(vm, 1); vm.Page = AppPage.Editor; });
        await Shot("phone_editor_bad", 412, 915, vm => { Pick(vm, 14); vm.Page = AppPage.Editor; });
        await Shot("phone_live", 412, 915, vm => vm.Page = AppPage.LiveHex);
        await Shot("phone_extra", 412, 915, vm => { Pick(vm, 1); vm.Page = AppPage.Editor; }, tab: 4);
        await Shot("phone_tools", 412, 915, vm => vm.Page = AppPage.Tools);
        await Shot("tablet_tools", 1280, 1000, vm => vm.Page = AppPage.Tools);
        await Shot("phone_box_dark", 412, 915, vm => Pick(vm, 4), ThemeVariant.Dark);
        // 태블릿 (가로, 1280x800dp) / 세로
        await Shot("tablet_land", 1280, 800, vm => Pick(vm, 2));
        await Shot("tablet_port", 800, 1280, vm => Pick(vm, 4));
        await Shot("tablet_dark_live", 1280, 800, vm => { Pick(vm, 1); vm.Page = AppPage.LiveHex; }, ThemeVariant.Dark);
        Console.WriteLine("done");
    }
    catch (Exception ex) { Console.WriteLine(ex); }
    finally { done.Cancel(); }
});
Dispatcher.UIThread.MainLoop(done.Token);
