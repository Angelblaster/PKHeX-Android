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

// SHOTS=fold_box,s8u_land 처럼 이름을 주면 그것만 찍어요 (개발 중 빠르게 확인용)
var only = Environment.GetEnvironmentVariable("SHOTS")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();

async Task Pump(int n)
{
    for (int i = 0; i < n; i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(30); }
}

async Task Shot(string name, double w, double h, Func<MainViewModel, Task>? setup = null, ThemeVariant? theme = null, SaveFile? useSav = null, bool noSave = false)
{
    if (only is not null && !only.Contains(name) && !only.Any(o => o.EndsWith('*') && name.StartsWith(o.TrimEnd('*'))))
        return;
    var vm = new MainViewModel();
    while (!vm.IsReady) { Dispatcher.UIThread.RunJobs(); await Task.Delay(30); }
    if (!noSave)
        vm.SetSave(useSav ?? sav, null, useSav is null ? "main" : "Pokemon - Gold Version (K).sav");
    var window = new Window { Width = w, Height = h, Content = new MainView(), DataContext = vm };
    Application.Current!.RequestedThemeVariant = theme ?? ThemeVariant.Light;
    window.Show();
    await Pump(8);
    if (setup is not null) await setup(vm);
    await Pump(20);
    for (int i = 0; i < 400 && (vm.Gifts.IsLoading || vm.Encounters.IsSearching || vm.Tools.IsBusy || vm.Editor.IsBusy); i++) await Pump(1);
    await Pump(14);
    AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    var frame = window.CaptureRenderedFrame();
    frame?.Save(Path.Combine(outDir, name + ".png"));
    Console.WriteLine($"saved {name} ({w}x{h})");
    window.Close();
    Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
}

async Task Pick(MainViewModel vm, int idx)
{
    await vm.Box.TapCommand.ExecuteAsync(vm.Box.Slots[idx]);
    await Pump(3);
}

async Task Edit(MainViewModel vm, int idx, int tab)
{
    await Pick(vm, idx);
    vm.Editor.Tab = tab;
    vm.ShowEditor();
}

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


async Task FlowTest()
{
    // 새 UI 흐름 검사: 손에 들기 → 고치기 → 제자리 저장 / 바꿀 때 확인 / 놓기 / 박스 넘어 옮기기 / 지우기 / 2세대 무성
    var fvm = new MainViewModel();
    while (!fvm.IsReady) { Dispatcher.UIThread.RunJobs(); await Task.Delay(30); }
    var fsav = BlankSaveFile.Get(GameVersion.GD, "앤젤", LanguageID.Korean);
    PKHeXRuntime.OnSaveLoaded(fsav);
    var mons = fsav.GenerateLivingDex(fsav.Personal, new LivingDexConfig { TransferVersion = GameVersion.GD }).Take(12).ToList();
    for (int i = 0; i < mons.Count; i++) fsav.SetBoxSlotAtIndex(mons[i], 0, i);
    fvm.SetSave(fsav, null, "flow");
    var box = fvm.Box; var ed = fvm.Editor;
    int fails = 0;
    void Check(string what, bool ok) { Console.WriteLine($"{(ok ? "OK  " : "FAIL")} {what}"); if (!ok) fails++; }
    async Task Tap(int i) { var t = box.TapCommand.ExecuteAsync(box.Slots[i]); for (int k = 0; k < 10 && !t.IsCompleted; k++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } }

    await Tap(3);
    Check("칸 누르면 손에 듦", ed.Origin == new SlotRef(false, 0, 3) && !ed.IsModified && ed.Entity.Species == mons[3].Species);
    Check("원래 칸 표시", box.Slots[3].IsOrigin);
    ed.Level = 50;
    Check("고치면 '저장 전'", ed.IsModified);
    ed.SaveBackCommand.Execute(null);
    Check("제자리에 저장", fsav.GetBoxSlotAtIndex(0, 3).CurrentLevel == 50 && !ed.IsModified && fvm.IsDirty);
    await Tap(4);
    Check("안 고쳤으면 바로 바꿔 듦", ed.Origin == new SlotRef(false, 0, 4));
    ed.Level = 42;
    var pending = box.TapCommand.ExecuteAsync(box.Slots[5]);
    for (int k = 0; k < 10 && !fvm.Confirm.IsOpen; k++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
    Check("고친 채로 다른 칸 누르면 확인 창", fvm.Confirm.IsOpen && ed.Origin == new SlotRef(false, 0, 4));
    fvm.Confirm.PickCommand.Execute("0"); // 저장하고 바꾸기
    for (int k = 0; k < 20 && !pending.IsCompleted; k++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
    Check("저장하고 바꾸기 → 4번 칸 Lv42 저장, 5번 칸 듦", fsav.GetBoxSlotAtIndex(0, 4).CurrentLevel == 42 && ed.Origin == new SlotRef(false, 0, 5));
    fvm.BeginPlace();
    Check("놓기 모드", box.PlaceMode);
    await Tap(15);
    Check("빈 칸에 놓기", fsav.GetBoxSlotAtIndex(0, 15).Species == mons[5].Species && ed.Origin == new SlotRef(false, 0, 15) && !box.PlaceMode);
    // 박스 넘어 옮기기
    await Tap(0);
    box.ToggleMoveCommand.Execute(null);
    box.NextBoxCommand.Execute(null);
    await Tap(7);
    Check("다른 박스 칸과 맞바꾸기", fsav.GetBoxSlotAtIndex(1, 7).Species == mons[0].Species && fsav.GetBoxSlotAtIndex(0, 0).Species == 0 && ed.Origin == new SlotRef(false, 1, 7));
    // 지우기 (확인 창)
    var del = box.DeleteSelectedCommand.ExecuteAsync(null);
    for (int k = 0; k < 10 && !fvm.Confirm.IsOpen; k++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
    fvm.Confirm.PickCommand.Execute("0");
    for (int k = 0; k < 20 && !del.IsCompleted; k++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
    Check("지우기", fsav.GetBoxSlotAtIndex(1, 7).Species == 0);
    // 2세대 성별: 성별 있는 종에는 무성이 안 보이고, 강제로 넣어도 멈추지 않음
    box.PrevBoxCommand.Execute(null);
    await Tap(3);
    Check("2세대 파이리: 무성 선택지 없음", ed.ShowMale && ed.ShowFemale && !ed.ShowGenderless && ed.CanChangeGender);
    var sw = System.Diagnostics.Stopwatch.StartNew();
    ed.IsGenderless = true;
    Check($"2세대 무성 강제 → 무시 ({sw.ElapsedMilliseconds}ms)", ed.Gender != 2 && sw.ElapsedMilliseconds < 1000);
    ed.IsFemale = true;
    Check("2세대 암컷으로", ed.Gender == 1);
    // 손 비우기 대신 새 포켓몬 (출처 없음) → 빈칸에 저장
    ed.Load(mons[9]);
    ed.SaveBackCommand.Execute(null);
    Check("새로 만든 포켓몬 → 빈칸에 저장", ed.Origin is { Party: false } o && fsav.GetBoxSlotAtIndex(o.Box, o.Slot).Species == mons[9].Species);
    // 종류를 바꾸면 '고침'으로, ALM 적법화해도 꺼내 온 칸은 그대로
    await Tap(2);
    var other = ed.SpeciesList.First(x => x.Value == (int)Species.Pikachu);
    ed.Species = other;
    Check("종류 바꾸면 고친 것으로", ed.IsModified && ed.Origin == new SlotRef(false, 0, 2));
    await ed.LegalizeCommand.ExecuteAsync(null);
    Check("ALM 적법화 뒤에도 꺼내 온 칸 유지", ed.Origin == new SlotRef(false, 0, 2) && ed.IsModified);
    // 피커 검색: 초성
    var t2 = fvm.Picker.OpenAsync(new PKHeX.Mobile.Controls.PickerRequest("t", ed.SpeciesList, null, PKHeX.Mobile.Controls.PickerIcon.Species));
    fvm.Picker.Query = "ㄹㅈㅁ";
    Check($"초성 검색 ㄹㅈㅁ → {string.Join(",", fvm.Picker.Rows.Take(3).Select(r => r.Text))}", fvm.Picker.Rows.Any(r => r.Text == "리자몽"));
    fvm.Picker.Query = "리ㅈ";
    Check("섞어 검색 리ㅈ", fvm.Picker.Rows.Any(r => r.Text == "리자몽"));
    fvm.Picker.Query = "6";
    Check("번호 검색 6", fvm.Picker.Rows.Any(r => r.Text == "리자몽"));
    fvm.Picker.Cancel();
    Console.WriteLine(fails == 0 ? "FLOW ALL PASSED" : $"FLOW {fails} FAILED");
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
        if (Environment.GetEnvironmentVariable("FLOWTEST") == "1") { await FlowTest(); return; }
        if (Environment.GetEnvironmentVariable("TINYTEST") == "1")
        {
            // 안드로이드 시작 직후처럼 아주 작은 크기로 먼저 그려질 때 죽지 않는지 (크기 0 → 20 → 860)
            foreach (var (tw, th) in new[] { (320.0, 1.0), (320.0, 20.0), (40.0, 20.0), (320.0, 860.0), (1480.0, 24.0) })
            {
                try
                {
                    var tvm = new MainViewModel();
                    while (!tvm.IsReady) { Dispatcher.UIThread.RunJobs(); await Task.Delay(30); }
                    var tw2 = new Window { Width = tw, Height = th, Content = new MainView(), DataContext = tvm };
                    tw2.Show();
                    await Pump(6);
                    tw2.Close();
                    Console.WriteLine($"TINY OK {tw}x{th}");
                }
                catch (Exception ex) { Console.WriteLine($"TINY FAIL {tw}x{th}: {ex.GetType().Name} {ex.Message}"); }
            }
            return;
        }

        // 2세대 데모 세이브 (골드): 성별 버그 확인용 포함
        var gsav = BlankSaveFile.Get(GameVersion.GD, "앤젤", LanguageID.Korean);
        PKHeXRuntime.OnSaveLoaded(gsav);
        var gdex = gsav.GenerateLivingDex(gsav.Personal, new LivingDexConfig { TransferVersion = GameVersion.GD }).Take(20).ToList();
        for (int i = 0; i < gdex.Count; i++) gsav.SetBoxSlotAtIndex(gdex[i], 0, i);
        PKHeXRuntime.OnSaveLoaded(sav);

        Task Bag(MainViewModel vm)
        {
            vm.Space = Space.Save; vm.SaveTab = 1;
            var med = vm.Bag.Pouches.First(x => x.Pouch.Type == InventoryType.Medicine);
            vm.Bag.Selected = med;
            med.GiveAllCommand.Execute(null);
            return Task.CompletedTask;
        }
        async Task Enc(MainViewModel vm)
        {
            vm.Space = Space.Create; vm.CreateTab = 1;
            vm.Encounters.Species = vm.Encounters.SpeciesList.First(x => x.Value == 280);
            await vm.Encounters.SearchCommand.ExecuteAsync(null);
        }

        // ── 갤럭시 Z 폴드2 접힘 화면 (약 320 x 860dp)
        const double fw = 320, fh = 860;
        await Shot("fold_empty", fw, fh, noSave: true);
        await Shot("fold_box", fw, fh, vm => Pick(vm, 1));
        await Shot("fold_box_gen2", fw, fh, vm => Pick(vm, 3), useSav: gsav);
        await Shot("fold_main", fw, fh, vm => Edit(vm, 1, 0));
        await Shot("fold_stats", fw, fh, vm => Edit(vm, 1, 1));
        await Shot("fold_moves", fw, fh, vm => Edit(vm, 1, 2));
        await Shot("fold_origin", fw, fh, vm => Edit(vm, 1, 3));
        await Shot("fold_extra", fw, fh, vm => Edit(vm, 1, 4));
        await Shot("fold_check_bad", fw, fh, vm => Edit(vm, 14, 5));
        await Shot("fold_gen2_main", fw, fh, vm => Edit(vm, 3, 0), useSav: gsav);
        await Shot("fold_gen2_stats", fw, fh, vm => Edit(vm, 3, 1), useSav: gsav);
        await Shot("fold_picker", fw, fh, async vm => { await Edit(vm, 1, 0); _ = Avalonia.Controls.PickerHelper.Open(vm); });
        await Shot("fold_place", fw, fh, async vm => { await Pick(vm, 2); vm.BeginPlace(); await Pick(vm, 20); });
        await Shot("fold_confirm", fw, fh, async vm => { await Pick(vm, 2); vm.Editor.Level = 77; await Pump(2); _ = vm.Box.TapCommand.ExecuteAsync(vm.Box.Slots[3]); });
        await Shot("fold_create", fw, fh, vm => { vm.Space = Space.Create; vm.Tools.ShowdownText = "Garchomp @ Choice Scarf\nAbility: Rough Skin\nJolly Nature\n- Earthquake"; return Task.CompletedTask; });
        await Shot("fold_enc", fw, fh, Enc);
        await Shot("fold_gift", fw, fh, vm => { vm.Space = Space.Create; vm.CreateTab = 2; return Task.CompletedTask; });
        await Shot("fold_save", fw, fh, vm => { vm.Space = Space.Save; vm.MarkDirty(); return Task.CompletedTask; });
        await Shot("fold_bag", fw, fh, Bag);
        await Shot("fold_dex", fw, fh, vm => { vm.Space = Space.Save; vm.SaveTab = 2; vm.Dex.Rows[3].Caught = true; return Task.CompletedTask; });
        await Shot("fold_live", fw, fh, vm => { vm.Space = Space.Live; return Task.CompletedTask; });
        await Shot("fold_settings", fw, fh, vm => { vm.Space = Space.Settings; return Task.CompletedTask; });
        await Shot("fold_tools", fw, fh, async vm => { await Pick(vm, 1); vm.Box.ShowToolsCommand.Execute(null); });
        await Shot("fold_dark_box", fw, fh, vm => Pick(vm, 4), ThemeVariant.Dark);
        await Shot("fold_dark_main", fw, fh, vm => Edit(vm, 4, 0), ThemeVariant.Dark);
        await Shot("fold_dark_check", fw, fh, vm => Edit(vm, 14, 5), ThemeVariant.Dark);

        // ── 갤럭시 탭 S8 Ultra (가로 1480 x 924dp / 세로 924 x 1480dp)
        await Shot("s8u_land", 1480, 924, vm => Pick(vm, 1));
        await Shot("s8u_land_stats", 1480, 924, async vm => { await Pick(vm, 4); vm.Editor.Tab = 1; });
        await Shot("s8u_land_enc", 1480, 924, Enc);
        await Shot("s8u_land_bag", 1480, 924, Bag);
        await Shot("s8u_land_picker", 1480, 924, async vm => { await Pick(vm, 1); _ = Avalonia.Controls.PickerHelper.Open(vm); });
        await Shot("s8u_land_dark", 1480, 924, async vm => { await Pick(vm, 5); vm.Editor.Tab = 2; }, ThemeVariant.Dark);
        await Shot("s8u_land_gen2", 1480, 924, async vm => { await Pick(vm, 3); vm.Editor.Tab = 1; }, useSav: gsav);
        await Shot("s8u_port", 924, 1480, vm => Pick(vm, 1));
        await Shot("s8u_port_live", 924, 1480, async vm => { await Pick(vm, 2); vm.Space = Space.Live; });
        await Shot("s8u_port_dex", 924, 1480, vm => { vm.Space = Space.Save; vm.SaveTab = 2; vm.Dex.SeenAllCommand.Execute(null); return Task.CompletedTask; });
        await Shot("s8u_port_dark", 924, 1480, async vm => { await Pick(vm, 14); vm.Editor.Tab = 5; }, ThemeVariant.Dark);
        Console.WriteLine("done");
    }
    catch (Exception ex) { Console.WriteLine(ex); }
    finally { done.Cancel(); }
});
Dispatcher.UIThread.MainLoop(done.Token);

namespace Avalonia.Controls
{
    /// <summary>미리보기에서 종류 고르기 시트를 여는 도우미</summary>
    internal static class PickerHelper
    {
        public static System.Threading.Tasks.Task Open(MainViewModel vm) =>
            vm.Picker.OpenAsync(new PKHeX.Mobile.Controls.PickerRequest("포켓몬 고르기", vm.Editor.SpeciesList, vm.Editor.Species, PKHeX.Mobile.Controls.PickerIcon.Species));
    }
}
