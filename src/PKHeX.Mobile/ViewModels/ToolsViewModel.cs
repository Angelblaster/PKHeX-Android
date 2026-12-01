using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PKHeX.Core;
using PKHeX.Core.AutoMod;
using PKHeX.Mobile.Services;

namespace PKHeX.Mobile.ViewModels;

/// <summary>ALM(Auto Legality Mod) 도구: 쇼다운 세트 가져오기, 박스 일괄 적법화, 내보내기</summary>
public sealed partial class ToolsViewModel(MainViewModel main) : ViewModelBase
{
    [ObservableProperty] private string _showdownText = "";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _progress = "";

    public string AlmVersion => $"ALM {typeof(APILegality).Assembly.GetName().Version} · PKHeX.Core {typeof(SaveFile).Assembly.GetName().Version}";

    [RelayCommand]
    private async Task Paste()
    {
        var text = await main.Files.GetClipboardAsync();
        if (!string.IsNullOrWhiteSpace(text))
            ShowdownText = text;
    }

    [RelayCommand]
    private async Task Import()
    {
        if (main.Sav is not { } sav)
        {
            main.Toast("먼저 세이브를 열거나 새로 만들어 주세요.", true);
            return;
        }
        var sets = ShowdownParsing.GetShowdownSets(ShowdownText).Where(s => s.Species != 0).ToList();
        if (sets.Count == 0)
        {
            main.Toast("쇼다운 세트를 찾지 못했어요. (영어/한국어 쇼다운 형식)", true);
            return;
        }

        IsBusy = true;
        try
        {
            if (sets.Count == 1)
            {
                Progress = "생성 중…";
                var res = await Task.Run(() => sav.GetLegalFromSet(sets[0]));
                main.Editor.Load(res.Created);
                main.ShowEditor();
                main.Toast(Describe(res.Status));
                return;
            }

            // 여러 마리: 현재 박스의 빈 칸부터 채움
            int box = main.Box.CurrentBox, placed = 0, failed = 0;
            int slot = 0;
            foreach (var set in sets)
            {
                while (slot < sav.BoxSlotCount && sav.GetBoxSlotAtIndex(box, slot).Species != 0)
                    slot++;
                if (slot >= sav.BoxSlotCount)
                    break;
                Progress = $"{placed + failed + 1} / {sets.Count} 생성 중…";
                var res = await Task.Run(() => sav.GetLegalFromSet(set));
                if (res.Status is LegalizationResult.Regenerated)
                {
                    sav.SetBoxSlotAtIndex(res.Created, box, slot++);
                    placed++;
                }
                else
                {
                    failed++;
                }
            }
            main.MarkDirty();
            main.Box.Refresh();
            main.Toast(failed == 0 ? $"{placed}마리를 박스에 넣었어요." : $"{placed}마리 성공, {failed}마리 실패");
        }
        catch (Exception ex)
        {
            main.Toast("가져오기 실패: " + ex.Message, true);
        }
        finally
        {
            IsBusy = false;
            Progress = "";
        }
    }

    private static string Describe(LegalizationResult r) => r switch
    {
        LegalizationResult.Regenerated => "적법한 포켓몬을 만들었어요!",
        LegalizationResult.Timeout => "시간 초과 — 일부 항목이 부적법할 수 있어요.",
        LegalizationResult.VersionMismatch => "PKHeX 와 ALM 버전이 맞지 않아요.",
        _ => "적법한 조합을 찾지 못했어요. 세트를 확인해 주세요.",
    };

    [RelayCommand]
    private async Task LegalizeBox()
    {
        if (main.Sav is not { } sav) return;
        IsBusy = true;
        Progress = "박스 적법화 중…";
        try
        {
            int box = main.Box.CurrentBox;
            var count = await Task.Run(() => sav.LegalizeBox(box));
            main.MarkDirty();
            main.Box.Refresh();
            main.Toast(count > 0 ? $"{count}마리를 적법화했어요." : "적법화가 필요한 포켓몬이 없어요.");
        }
        catch (Exception ex)
        {
            main.Toast("적법화 실패: " + ex.Message, true);
        }
        finally
        {
            IsBusy = false;
            Progress = "";
        }
    }

    [RelayCommand]
    private async Task ExportBox()
    {
        var settings = new BattleTemplateExportSettings(PKHeXRuntime.Language);
        var sb = new StringBuilder();
        foreach (var pk in main.Box.CurrentEntities)
            sb.AppendLine(ShowdownParsing.GetShowdownText(pk, settings)).AppendLine();
        if (sb.Length == 0)
        {
            main.Toast("박스가 비어 있어요.");
            return;
        }
        await main.Files.SetClipboardAsync(sb.ToString().Trim());
        main.Toast("박스 전체를 쇼다운 형식으로 복사했어요.");
    }
}
