using System.Collections.Generic;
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
if (Environment.GetEnvironmentVariable("SIDTEST") == "1")
{
    var ssv = BlankSaveFile.Get(GameVersion.US, "ANGEL", LanguageID.Korean);
    foreach (var w in EncounterEvent.MGDB_G6.Where(x => x.Species == 493 || x.CardID is 123 or 1053).Take(12))
    {
        var pk = w.ConvertToPKM(ssv);
        var conv = EntityConverter.ConvertToType(pk, ssv.PKMType, out _) ?? pk;
        if (w.CardID == 81) { var t = conv.Clone(); t.SID16 = 47465; var la1 = new LegalityAnalysis(conv); var la2 = new LegalityAnalysis(t); Console.WriteLine($"   PIDType={((WC6)w).PIDType} 원본 SID81 적법 {la1.Valid} / SID47465 적법 {la2.Valid} {(la2.Valid ? "" : la2.Report("ko").Split('\n').FirstOrDefault(l => l.Contains("SID") || l.Contains("ID") || l.Contains("이상한")))}"); }
        Console.WriteLine($"#{w.CardID} shiny={w.IsShiny} {w.CardTitle} OT={w.OriginalTrainerName} TID16={w.TID16} SID16={w.SID16} | 변환 {conv.GetType().Name} 출신 {conv.Generation} fmt {conv.TrainerIDDisplayFormat} Display {conv.DisplayTID}/{conv.DisplaySID} TID16={conv.TID16} SID16={conv.SID16}");
    }
    return;
}

if (Environment.GetEnvironmentVariable("Q4TEST") == "1")
{
    foreach (var g in new[] { GameVersion.YW, GameVersion.RD, GameVersion.GD, GameVersion.C })
    {
        var qs = BlankSaveFile.Get(g, "ANGEL", LanguageID.English);
        var mons = qs.GenerateLivingDex(qs.Personal).Where(x => new LegalityAnalysis(x).Valid).ToList();
        int keep = 0, bad4 = 0;
        foreach (var m in mons)
        {
            var c = m.Clone(); Span<int> e = stackalloc int[6]; e.Fill(c.MaxEV); c.SetEVs(e);
            c.CurrentFriendship = 255;
            if (new LegalityAnalysis(c).Valid) keep++; else bad4++;
        }
        Console.WriteLine($"[{g}] 노력치 65535 + 친밀도 255: 적법 {keep} / 부적법 {bad4}");
    }
    foreach (var g in new[] { GameVersion.RD, GameVersion.C, GameVersion.E, GameVersion.HG, GameVersion.B2, GameVersion.OR, GameVersion.US, GameVersion.SW, GameVersion.BD, GameVersion.PLA, GameVersion.SL, GameVersion.ZA })
    {
        var qs = BlankSaveFile.Get(g, "ANGEL", LanguageID.English);
        int mh = qs.Generation <= 2 ? 255 : 999;
        if (Environment.GetEnvironmentVariable("NOPT") != "1") { qs.PlayedHours = mh; qs.PlayedMinutes = 59; qs.PlayedSeconds = 59; }
        string back;
        try { var re = SaveUtil.GetSaveFile(qs.Write().ToArray()); back = re?.PlayTimeString ?? "(빈 세이브라 재인식 안 됨) 현재값 " + qs.PlayTimeString; }
        catch (Exception ex) { back = "예외 " + ex.Message + " / 현재값 " + qs.PlayTimeString; }
        Console.WriteLine($"[{g}] 플레이 시간 {mh}:59:59 → {back}");
    }
    return;
}

if (Environment.GetEnvironmentVariable("HPTEST") == "1")
{
    // 잠재파워 타입별 최대 개체값 표 (표시 순서 HP/공/방/특공/특방/스핏)
    foreach (var ctx in new[] { EntityContext.Gen2, EntityContext.Gen4, EntityContext.Gen7 })
    {
        int max = ctx == EntityContext.Gen2 ? 15 : 31;
        Console.WriteLine($"== {ctx}");
        for (int t = 0; t < 16; t++)
        {
            var v = EditorViewModel.BestHiddenPowerIVs(t, ctx, max);
            var got = HiddenPower.GetType(v, ctx);
            int pw;
            if (ctx == EntityContext.Gen2) { int x = ((v[4] >> 3) & 1) | (((v[3] >> 3) & 1) << 1) | (((v[2] >> 3) & 1) << 2) | (((v[1] >> 3) & 1) << 3); pw = ((5 * x) + (v[4] & 3)) / 2 + 31; }
            else { int sum = 0; for (int i = 0; i < 6; i++) sum |= ((v[i] >> 1) & 1) << i; pw = (sum * 40 / 63) + 30; }
            Console.WriteLine($"  {GameInfo.Strings.types[1 + t],-4} {v[0]}/{v[1]}/{v[2]}/{v[4]}/{v[5]}/{v[3]}  타입확인 {(got == t ? "OK" : "FAIL " + got)}  위력 {pw}");
        }
    }
    // 실제 포켓몬으로 적법성: 7세대 야생 / 4세대(PID 묶임) 
    foreach (var g in new[] { GameVersion.US, GameVersion.OR, GameVersion.B2, GameVersion.HG, GameVersion.E, GameVersion.C })
    {
        var hs = BlankSaveFile.Get(g, "ANGEL", LanguageID.English);
        var mons = hs.GenerateLivingDex(hs.Personal).Where(x => new LegalityAnalysis(x).Valid).Take(40).ToList();
        int hok = 0, illegal = 0;
        foreach (var m in mons)
        {
            var c = m.Clone();
            c.SetIVs(EditorViewModel.BestHiddenPowerIVs(13, c.Context, c.MaxIV));
            if (new LegalityAnalysis(c).Valid) hok++; else illegal++;
        }
        Console.WriteLine($"[{g}] 잠재파워 얼음 적용 {mons.Count}마리: 적법 유지 {hok}, 부적법(앱은 되돌림) {illegal}");
    }
    return;
}

if (Environment.GetEnvironmentVariable("VERTEST") == "1")
{
    var v = ALMVersion.Versions;
    Console.WriteLine($"Core {v.CoreVersionCurrent} / ALM {v.AlmVersionCurrent} → 불일치(기기에서 최신 확인 시): {ALMVersion.GetIsMismatch(v.CoreVersionCurrent, v.AlmVersionCurrent, v.CoreVersionCurrent)}");
    return;
}

if (Environment.GetEnvironmentVariable("ECTEST") == "1")
{
    // 암호화 상수 다시 뽑기 적법성 (앱과 같은 로직)
    foreach (var g in new[] { GameVersion.ZA, GameVersion.SL, GameVersion.PLA, GameVersion.BD, GameVersion.SW, GameVersion.US, GameVersion.OR })
    {
        var esav = BlankSaveFile.Get(g, "앤젤", LanguageID.Korean);
        var mons = esav.GenerateLivingDex(esav.Personal).Where(x => new LegalityAnalysis(x).Valid).ToList();
        var gifts = EncounterEvent.GetAllEvents().Where(e => e.Context == esav.Context).Take(150)
            .Select(e => { try { return e.ConvertToPKM(esav); } catch { return null; } })
            .Where(p => p is not null && new LegalityAnalysis(p!).Valid).Select(p => p!).ToList();
        int okc = 0, kept = 0, broke = 0;
        foreach (var m in mons.Concat(gifts))
        {
            var c = m.Clone(); var old = c.EncryptionConstant;
            c.SetRandomEC();
            for (int i = 0; i < 8 && !new LegalityAnalysis(c).Valid; i++) c.SetRandomEC();
            if (!new LegalityAnalysis(c).Valid) { c.EncryptionConstant = old; kept++; }
            else okc++;
            if (!new LegalityAnalysis(c).Valid) broke++;
        }
        Console.WriteLine($"[{g}] 도감 {mons.Count} + 소포 {gifts.Count}: 다시 뽑기 적법 {okc}, 고정이라 유지 {kept}, 결과 부적법 {broke}");
    }
    return;
}

if (Environment.GetEnvironmentVariable("HTTEST") == "1")
{
    // 대단한 특훈 적법성 확인
    foreach (var g in new[] { GameVersion.SL, GameVersion.ZA, GameVersion.SW, GameVersion.BD, GameVersion.US, GameVersion.GP })
    {
        var hsav = BlankSaveFile.Get(g, "앤젤", LanguageID.Korean);
        var mon = hsav.GenerateLivingDex(hsav.Personal).First(x => new LegalityAnalysis(x).Valid && x is IHyperTrain);
        foreach (var lv in new byte[] { 100, 60, 40 })
        {
            var c = mon.Clone(); c.CurrentLevel = lv; c.IV_HP = 3; c.IV_SPE = 5; c.Heal();
            var before = new LegalityAnalysis(c).Valid;
            var min = c.Context.GetHyperTrainMinLevel();
            if (lv >= min) c.SetSuggestedHyperTrainingData(); else ((IHyperTrain)c).HT_HP = true;
            c.SetStats(c.GetStats(c.PersonalInfo));
            var la = new LegalityAnalysis(c);
            Console.WriteLine($"[{g}] {c.GetType().Name} Lv{lv} (최소 {min}) 특훈전 {before} → 특훈 {((IHyperTrain)c).HyperTrainFlags:X2} 적법 {la.Valid}{(la.Valid ? "" : " : " + la.Report("ko").Split('\n').FirstOrDefault(l => l.Contains("특훈") || l.Contains("Hyper")))}");
        }
    }
    return;
}

if (Environment.GetEnvironmentVariable("DEXTEST") == "1")
{
    // 적법성 회귀 검사: 게임별 살아있는 도감 + 개별 세트
    var games = (Environment.GetEnvironmentVariable("GAMES") ?? "ZA,SL,PLA,BD,SW,US,OR,B2,HG,E,C").Split(',');
    foreach (var g in games)
    {
        var ver = Enum.Parse<GameVersion>(g);
        var lang = ver is GameVersion.C or GameVersion.RD or GameVersion.BU or GameVersion.GN or GameVersion.YW ? LanguageID.English : LanguageID.Korean;
        var dsav = BlankSaveFile.Get(ver, "ANGEL", lang);
        PKHeXRuntime.OnSaveLoaded(dsav);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var dex = dsav.GenerateLivingDex(dsav.Personal, new LivingDexConfig { TransferVersion = ver }).ToList();
        var illegal = dex.Where(p => !new LegalityAnalysis(p).Valid).ToList();
        Console.WriteLine($"[{g}] LivingDex {dex.Count} generated, {dex.Count - illegal.Count} legal, {sw.Elapsed.TotalSeconds:F0}s" +
            (illegal.Count > 0 ? "  ILLEGAL: " + string.Join(", ", illegal.Take(10).Select(p => $"{(Species)p.Species}-{p.Form}")) : ""));
    }
    var zsets = new[]
    {
        "Vivillon-Pokeball\nAbility: Shield Dust\n- Bug Buzz",
        "Vivillon-Pokeball\nShiny: Yes\n- Bug Buzz",
        "Spewpa\n- Tackle",
        "Gengar @ Gengarite\nShiny: Yes\n- Shadow Ball",
        "Garchomp @ Garchompite\n- Earthquake",
    };
    var za = BlankSaveFile.Get(GameVersion.ZA, "앤젤", LanguageID.Korean);
    PKHeXRuntime.OnSaveLoaded(za);
    foreach (var t in zsets)
    {
        var set = new ShowdownSet(t);
        var res = za.GetLegalFromSet(set);
        var la = new LegalityAnalysis(res.Created);
        Console.WriteLine($"[ZA set] wantForm={set.Form} {t.Split('\n')[0]}{(set.Shiny ? " (shiny)" : "")}: {res.Status} legal={la.Valid} shiny={res.Created.IsShiny} form={res.Created.Form}");
    }
    // 직접 만든 이로치 몬스터볼 비비용(폼 19)이 부적법으로 잡히는지
    var viv = (PKM)za.BlankPKM; viv.Species = (ushort)Species.Vivillon; viv.Form = 19; viv.CurrentLevel = 30;
    var vres = za.Legalize(viv);
    Console.WriteLine($"[ZA] Legalize Vivillon form19 -> form={vres.Form} shiny={vres.IsShiny} legal={new LegalityAnalysis(vres).Valid}");
    vres.SetIsShiny(true);
    var vla = new LegalityAnalysis(vres);
    Console.WriteLine($"[ZA] same but forced shiny -> legal={vla.Valid} : {vla.Report("ko").Split('\n').FirstOrDefault(l => l.Contains("이로치") || l.Contains("색") ) }");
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


async Task Shot(string name, double w, double h, Action<MainViewModel> setup, ThemeVariant? theme = null, int tab = -1, SaveFile? useSav = null)
{
    var vm = new MainViewModel();
    while (!vm.IsReady) await Task.Delay(50);
    vm.SetSave(useSav ?? sav, null, useSav is null ? "main (스칼렛)" : "Pokemon - Gold Version (K).sav");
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
    for (int i = 0; i < 300 && (vm.Gifts.IsLoading || vm.Encounters.IsSearching); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(50); }
    for (int i = 0; i < 10; i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(40); }
    AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    var frame = window.CaptureRenderedFrame();
    frame?.Save(Path.Combine(outDir, name + ".png"));
    Console.WriteLine($"saved {name} ({w}x{h})");
    window.Close();
    Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
}

void Pick(MainViewModel vm, int idx) => vm.Box.TapCommand.Execute(vm.Box.Slots[idx]);

async Task DexTest()
{
    var games = new[] { GameVersion.ZA, GameVersion.SL, GameVersion.BD, GameVersion.SW, GameVersion.GP, GameVersion.US, GameVersion.OR, GameVersion.X, GameVersion.B2, GameVersion.HG, GameVersion.Pt, GameVersion.E, GameVersion.FR, GameVersion.GD, GameVersion.YW };
    var dvm = new MainViewModel();
    while (!dvm.IsReady) { Dispatcher.UIThread.RunJobs(); await Task.Delay(30); }
    foreach (var g in games)
    {
        try
        {
            var lang = g is GameVersion.YW ? LanguageID.English : LanguageID.Korean;
            var dsav = BlankSaveFile.Get(g, "ANGEL", lang);
            dvm.SetSave(dsav, null, g.ToString());
            var d = dvm.Dex;
            if (!d.HasDex) { Console.WriteLine($"[{g}] 도감 없음"); continue; }
            d.CompleteAllCommand.Execute(null);
            var full = d.Summary;
            d.ClearAllCommand.Execute(null);
            var cleared = d.Summary;
            var row = d.Rows.First(r => r.Species == 25 || r.Species == d.Rows[0].Species);
            row.Caught = true;
            Console.WriteLine($"[{g}] 완성 → {full} | 지우기 → {cleared} | {row.Name} 잡음 → seen={dsav.GetSeen(row.Species)} caught={dsav.GetCaught(row.Species)} | 이로치완성지원={d.SupportsShiny}");
        }
        catch (Exception ex) { Console.WriteLine($"[{g}] ERROR {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace?.Split('\n')[0]}"); }
    }
}

async Task EncTest()
{
    var games = (Environment.GetEnvironmentVariable("GAMES") ?? "ZA,SL,PLA,BD,SW,GP,US,OR,B2,HG,E,C").Split(',');
    ushort[] species = [25, 133, 280, 6, 445, 150, 666, 908, 129];
    var evm = new MainViewModel();
    while (!evm.IsReady) { Dispatcher.UIThread.RunJobs(); await Task.Delay(30); }
    int tot = 0, tl = 0, mism = 0;
    foreach (var g in games)
    {
        var ver = Enum.Parse<GameVersion>(g);
        var lang = ver is GameVersion.C ? LanguageID.English : LanguageID.Korean;
        SaveFile esav;
        try { esav = BlankSaveFile.Get(ver, "ANGEL", lang); } catch { continue; }
        evm.SetSave(esav, null, g);
        var db = evm.Encounters;
        db.LegalOnly = false;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int n = 0, legal = 0, mm = 0;
        var byType = new SortedDictionary<string, (int ok, int all)>();
        var bad = new List<string>();
        foreach (var sp in species)
        {
            var item = db.SpeciesList.FirstOrDefault(x => x.Value == sp);
            if (item is null) continue;
            db.Species = item;
            await db.SearchCommand.ExecuteAsync(null);
            foreach (var r in db.Results)
            {
                n++;
                if (r.IsLegal) legal++;
                var cur = byType.GetValueOrDefault(r.TypeName);
                byType[r.TypeName] = (cur.ok + (r.IsLegal ? 1 : 0), cur.all + 1);
                if (r.IsLegal)
                {
                    var pk = db.CreateBest(r.Encounter, true, out _);
                    if (pk is null || !new LegalityAnalysis(pk).Valid) mm++;
                }
                else if (bad.Count < 12 && (Environment.GetEnvironmentVariable("ALLBAD") == "1" || r.Encounter.Context == esav.Context) && !bad.Any(b => b.Contains(r.Line2)))
                {
                    var pk = db.CreateBest(r.Encounter, false, out var msg);
                    var rep = pk is null ? msg : string.Join(" / ", new LegalityAnalysis(pk).Report("ko").Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).Take(2));
                    bad.Add($"{r.Title} {r.Line1} [{r.Line2}] : {rep}");
                }
            }
        }
        // 기술 검색 1건 (기술만으로)
        db.Species = null;
        db.Move1 = db.MoveList.FirstOrDefault(m => m.Value == (int)Move.Surf);
        await db.SearchCommand.ExecuteAsync(null);
        var surf = db.Results.Count;
        db.Move1 = null;
        tot += n; tl += legal; mism += mm;
        Console.WriteLine($"[{g}] 만남 {n}건 → 적법 {legal} ({(n == 0 ? 0 : legal * 100 / n)}%), 적법표시→재생성 불일치 {mm} | 파도타기 기술 검색 {surf}건 ({sw.Elapsed.TotalSeconds:F0}s)");
        Console.WriteLine("     " + string.Join("  ", byType.Select(kv => $"{kv.Key} {kv.Value.ok}/{kv.Value.all}")));
        foreach (var b in bad) Console.WriteLine("     - " + b);
    }
    Console.WriteLine($"TOTAL {tot}, legal {tl}, mismatch {mism}");
}

async Task GiftTest()
{
    var games = (Environment.GetEnvironmentVariable("GAMES") ?? "ZA,SL,PLA,BD,SW,GP,US,SN,OR,X,B2,W,HG,Pt,D").Split(',');
    var gvm = new MainViewModel();
    while (!gvm.IsReady) { Dispatcher.UIThread.RunJobs(); await Task.Delay(30); }
    int totalAll = 0, illegalAll = 0, failAll = 0;
    foreach (var g in games)
    {
        var ver = Enum.Parse<GameVersion>(g);
        SaveFile gsav;
        try { gsav = BlankSaveFile.Get(ver, "ANGEL", LanguageID.Korean); }
        catch (Exception ex) { Console.WriteLine($"[{g}] 빈 세이브 실패 {ex.Message}"); continue; }
        gvm.SetSave(gsav, null, g);
        var db = gvm.Gifts;
        await db.EnsureLoadedAsync();
        db.LegalOnly = false;
        int flaggedLegal = db.Results.Count(r => r.IsLegal), mismatch = 0;
        int legal = 0, illegal = 0, fail = 0;
        var bad = new List<string>();
        var byGen = new SortedDictionary<string, (int ok, int ng)>();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        foreach (var row in db.Results)
        {
            PKM? pk;
            string msg;
            try { pk = db.CreateBest(row.Gift, out msg); }
            catch (Exception ex) { pk = null; msg = ex.GetType().Name; }
            if (pk is null) { fail++; if (bad.Count < 6) bad.Add($"변환실패:{row.Title}({msg})"); continue; }
            var la = new LegalityAnalysis(pk);
            if (la.Valid != row.IsLegal) mismatch++;
            var key = row.Gift.Context == gsav.Context ? "같은세대" : $"{row.Gift.Generation}세대→";
            var cur = byGen.GetValueOrDefault(key);
            byGen[key] = la.Valid ? (cur.ok + 1, cur.ng) : (cur.ok, cur.ng + 1);
            if (la.Valid) legal++;
            else
            {
                illegal++;
                if (row.Gift.Context == gsav.Context && bad.Count < 4)
                {
                    var line = string.Join(" / ", la.Report("ko").Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).Take(2));
                    bad.Add($"[같은세대] {row.Title}[{row.Gift.Extension}#{row.Gift.CardID}]: {line}");
                }
            }
        }
        totalAll += db.Results.Count; illegalAll += illegal; failAll += fail;
        Console.WriteLine($"[{g}] 이벤트 {db.Results.Count}개 → 적법 {legal}, 부적법 {illegal}, 변환실패 {fail} | '적법만 보기' 표시 {flaggedLegal}, 재생성 불일치 {mismatch} ({sw.Elapsed.TotalSeconds:F0}s)");
        Console.WriteLine("     " + string.Join("  ", byGen.Select(kv => $"{kv.Key} {kv.Value.ok}/{kv.Value.ok + kv.Value.ng}")));
        foreach (var b in bad) Console.WriteLine("     - " + b);
    }
    Console.WriteLine($"TOTAL {totalAll}, illegal {illegalAll}, fail {failAll}");
}

async Task BagTest()
{
    // 가방 편집 왕복 테스트: BagViewModel 로 편집 → sav.Write() → 다시 읽어서 확인
    var games = new[] { GameVersion.ZA, GameVersion.SL, GameVersion.PLA, GameVersion.BD, GameVersion.SW, GameVersion.GP, GameVersion.US, GameVersion.OR, GameVersion.X, GameVersion.B2, GameVersion.HG, GameVersion.Pt, GameVersion.E, GameVersion.FR, GameVersion.GD, GameVersion.YW }.Where(x => Environment.GetEnvironmentVariable("GAMES") is not { } gg || gg.Split(",").Contains(x.ToString())).ToArray();
    var bvm = new MainViewModel();
    while (!bvm.IsReady) { Dispatcher.UIThread.RunJobs(); await Task.Delay(30); }
    foreach (var g in games)
    {
        try
        {
            var lang = g is GameVersion.YW ? LanguageID.English : LanguageID.Korean;
            var bsav = BlankSaveFile.Get(g, "ANGEL", lang);
            bvm.SetSave(bsav, null, g.ToString());
            var bag = bvm.Bag;
            if (!bag.HasBag) { try { _ = bsav.Inventory; Console.WriteLine($"[{g}] 가방 없음"); } catch (Exception e2) { Console.WriteLine($"[{g}] Inventory 예외 {e2.Message}\n{e2.StackTrace?.Split("\n")[0]}"); } continue; }
            var p = bag.Pouches.First(x => x.Choices.Count > 0);
            var choice = p.Choices[p.Choices.Count / 2];
            p.AddRowCommand.Execute(null);
            var row = p.Rows[0];
            row.Item = choice;
            row.Count = 5;
            // 모두 넣기 (다른 주머니)
            var p2 = bag.Pouches.LastOrDefault(x => x != p && x.Choices.Count > 0);
            p2?.GiveAllCommand.Execute(null);
            var rbag = bsav.Inventory; // 세이브 데이터에서 새로 읽기 (CopyTo 가 실제로 썼는지)
            var rp = rbag.Pouches.First(x => x.Type == p.Pouch.Type);
            var got = rp.Items.FirstOrDefault(i => i.Index == choice.Value);
            var rp2 = p2 is null ? null : rbag.Pouches.First(x => x.Type == p2.Pouch.Type);
            var illegal = p.Rows.Concat(p2?.Rows ?? []).Count(r => !r.IsLegal); foreach (var br in p.Rows.Concat(p2?.Rows ?? []).Where(r => !r.IsLegal)) Console.WriteLine($"    부적법: {br.ItemId} {br.Name} x{br.Count}");
            Console.WriteLine($"[{g}] {p.Name}: {choice.Text} x{got?.Count} {(got?.Count == 5 ? "OK" : "FAIL")}  |  {p2?.Name} 모두 넣기: {p2?.Rows.Count}종 → 다시 읽기 {rp2?.Items.Count(i => i.Index != 0 && i.Count > 0)}종, 부적법 표시 {illegal}");
            // 개수 지정 모두 넣기 (50개, 777개) → 저장된 개수 확인
            foreach (var want in new[] { 50, 777 })
            {
                var pm = bag.Pouches.FirstOrDefault(x => x.Pouch.Type is InventoryType.Medicine or InventoryType.Items && x.Choices.Count > 0) ?? p;
                pm.GiveCount = want;
                pm.GiveAllCommand.Execute(null);
                var rr = bsav.Inventory.Pouches.First(x => x.Type == pm.Pouch.Type).Items.Where(i => i.Index != 0 && i.Count > 0).ToList();
                var bad = rr.Count(i => i.Count != Math.Min(want, Math.Max(1, bsav.Inventory.GetMaxCount(pm.Pouch.Type, i.Index))));
                Console.WriteLine($"    {pm.Name} {want}개 지정: {rr.Count}종, 개수 {string.Join("/", rr.Select(i => i.Count).Distinct().Take(3))}, 틀린 개수 {bad}, 부적법 {pm.Rows.Count(r => !r.IsLegal)}, 안내 '{pm.GiveCountHint}'");
                pm.GiveCount = 0;
            }
            var pc = bag.Pouches.First(x => x.Rows.Count > 0);
            pc.ClearCommand.Execute(null);
            if (pc.Pouch.Type == InventoryType.KeyItems) pc.ClearCommand.Execute(null);
            { var left = bsav.Inventory.Pouches.First(x => x.Type == pc.Pouch.Type).Items.Where(i => i.Index != 0 && i.Count > 0).ToList(); Console.WriteLine($"    {pc.Name} 모두 삭제 → 다시 읽기 {left.Count}종 {string.Join(",", left.Select(i => $"{i.Index}x{i.Count}"))}"); }
        }
        catch (Exception ex) { Console.WriteLine($"[{g}] ERROR {ex.GetType().Name}: {ex.Message}\n{string.Join("\n", ex.StackTrace!.Split("\n").Take(4))}"); }
    }
}

var done = new System.Threading.CancellationTokenSource();
Dispatcher.UIThread.Post(async () =>
{
    try
    {
        if (Environment.GetEnvironmentVariable("BAGTEST") == "1") { await BagTest(); return; }
        if (Environment.GetEnvironmentVariable("DEXEDIT") == "1") { await DexTest(); return; }
        if (Environment.GetEnvironmentVariable("GIFTTEST") == "1") { await GiftTest(); return; }
        if (Environment.GetEnvironmentVariable("ENCTEST") == "1") { await EncTest(); return; }
        // 폰 (세로, 약 412x915dp)
        var gsav = BlankSaveFile.Get(GameVersion.GD, "앤젤", LanguageID.Korean);
        PKHeXRuntime.OnSaveLoaded(gsav);
        var gdex = gsav.GenerateLivingDex(gsav.Personal, new LivingDexConfig { TransferVersion = GameVersion.GD }).Take(20).ToList();
        for (int i = 0; i < gdex.Count; i++) gsav.SetBoxSlotAtIndex(gdex[i], 0, i);
        PKHeXRuntime.OnSaveLoaded(sav);
        void BagSetup(MainViewModel vm)
        {
            vm.Page = AppPage.Bag;
            var med = vm.Bag.Pouches.First(x => x.Pouch.Type == InventoryType.Medicine);
            vm.Bag.Selected = med;
            med.GiveAllCommand.Execute(null);
        }
        if (Environment.GetEnvironmentVariable("FOLD") == "1")
        {
            // 갤럭시 Z 폴드2 접힘 화면 (약 320dp 폭)
            double fw = 320, fh = 860;
            await Shot("fold_box", fw, fh, vm => Pick(vm, 1), useSav: gsav);
            await Shot("fold_editor", fw, fh, vm => { Pick(vm, 1); vm.Page = AppPage.Editor; }, useSav: gsav);
            await Shot("fold_stats", fw, fh, vm => { Pick(vm, 1); vm.Page = AppPage.Editor; }, useSav: gsav, tab: 1);
            await Shot("fold_moves", fw, fh, vm => { Pick(vm, 1); vm.Page = AppPage.Editor; }, useSav: gsav, tab: 2);
            await Shot("fold_trainer", fw, fh, vm => { Pick(vm, 1); vm.Page = AppPage.Editor; }, tab: 3);
            await Shot("fold_stats9", fw, fh, vm => { Pick(vm, 1); vm.Page = AppPage.Editor; }, tab: 1);
            await Shot("fold_bag", fw, fh, vm => { vm.Page = AppPage.Bag; vm.Bag.Selected!.GiveAllCommand.Execute(null); }, useSav: gsav);
            await Shot("fold_dex", fw, fh, vm => { vm.Page = AppPage.Bag; vm.IsDexSub = true; }, useSav: gsav);
            await Shot("fold_tools", fw, fh, vm => vm.Page = AppPage.Tools);
            await Shot("fold_live", fw, fh, vm => vm.Page = AppPage.LiveHex);
            return;
        }
        async Task EncShot(string n, double w, double h)
        {
            await Shot(n, w, h, vm =>
            {
                vm.Page = AppPage.Tools; vm.ToolsSub = 2;
                vm.Encounters.Species = vm.Encounters.SpeciesList.First(x => x.Value == 280);
                _ = vm.Encounters.SearchCommand.ExecuteAsync(null);
            });
        }
        await EncShot("phone_enc", 412, 915);
        await EncShot("s8u_enc", 924, 1480);
        await Shot("phone_gift", 412, 915, vm => { vm.Page = AppPage.Tools; vm.ToolsSub = 1; });
        await Shot("s8u_gift", 924, 1480, vm => { vm.Page = AppPage.Tools; vm.ToolsSub = 1; vm.Gifts.ShowFilters = true; });
        await Shot("phone_dex", 412, 915, vm => { vm.Page = AppPage.Bag; vm.IsDexSub = true; vm.Dex.Rows[3].Caught = true; vm.Dex.Rows[6].Seen = true; });
        await Shot("s8u_dex", 924, 1480, vm => { vm.Page = AppPage.Bag; vm.IsDexSub = true; vm.Dex.SeenAllCommand.Execute(null); vm.Dex.Rows[0].Caught = true; });
        await Shot("phone_bag", 412, 915, BagSetup);
        await Shot("s8u_bag", 924, 1480, BagSetup);
        await Shot("s8u_gen2", 924, 1480, vm => { Pick(vm, 3); vm.Page = AppPage.Editor; }, useSav: gsav);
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
