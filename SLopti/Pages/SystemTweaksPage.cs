namespace SLopti.Pages;

using System.Windows;
using System.Windows.Controls;
using SLopti.Core;
using SLopti.Services;

/// <summary>Вкладка 8: Система и Сеть (Windows &amp; Input Lag Tweaks).</summary>
public class SystemTweaksPage : PageBase
{
    private readonly StackPanel _tweaksPanel = new();
    private readonly List<(TweaksService.TweakInfo tweak, Border badgeHolder, Button button)> _rows = new();
    private readonly TextBlock _backupText;
    private readonly TextBlock _lastResult;
    private readonly StackPanel _adminBody;

    public SystemTweaksPage(MainWindow host) : base(host)
    {
        AddHeader("Система и Сеть", "Твики Windows и сети для снижения задержек ввода и стабильного FPS. Перед каждым изменением реестр автоматически экспортируется в .reg — откат одной кнопкой.");

        // ---- Администратор + откат ----
        _adminBody = new StackPanel();
        _backupText = Ui.Sub("Резервных копий реестра пока нет.");
        _backupText.Margin = new Thickness(0, 8, 0, 0);
        _lastResult = Ui.Sub("");
        _lastResult.Margin = new Thickness(0, 8, 0, 0);
        var rollbackBtn = Ui.Btn("Откатить последние изменения реестра", (_, _) => Rollback(), "Btn.Secondary", "refresh");
        rollbackBtn.Margin = new Thickness(0, 10, 0, 0);
        rollbackBtn.HorizontalAlignment = HorizontalAlignment.Left;

        var adminCard = Ui.Card(_adminBody, 16);
        Add(adminCard, bottom: 14);

        // ---- Твики ----
        Add(Ui.Section("Твики производительности и задержки ввода", "Статус обновляется автоматически после применения. Твики, требующие прав администратора, помечены.", _tweaksPanel));

        foreach (var t in TweaksService.All())
        {
            var body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
            left.Children.Add(Ui.H2(t.Title));
            var desc = Ui.Sub(t.Description);
            desc.Margin = new Thickness(0, 4, 0, 0);
            left.Children.Add(desc);
            var badgeHolder = new Border { Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            left.Children.Add(badgeHolder);
            Grid.SetColumn(left, 0);
            body.Children.Add(left);

            var tweak = t;
            var btn = Ui.Btn("Применить", null, "Btn.Primary", "check");
            btn.VerticalAlignment = VerticalAlignment.Center;
            btn.Click += (_, _) => ApplyTweak(tweak);
            Grid.SetColumn(btn, 1);
            body.Children.Add(btn);

            var card = Ui.Card(body, 14);
            card.Margin = new Thickness(0, 0, 0, 10);
            _tweaksPanel.Children.Add(card);
            _rows.Add((t, badgeHolder, btn));
        }

        // добавляем элементы управления в карточку администратора после инициализации полей
        RefreshAdminCard();

        var rollback = Ui.Btn("Откатить последние изменения реестра", (_, _) => Rollback(), "Btn.Secondary", "refresh");
        rollback.Margin = new Thickness(0, 10, 0, 0);
        rollback.HorizontalAlignment = HorizontalAlignment.Left;
        _adminBody.Children.Add(rollback);
        _adminBody.Children.Add(_backupText);
        _adminBody.Children.Add(_lastResult);

        RefreshStates();
    }

    private void RefreshAdminCard()
    {
        _adminBody.Children.Clear();
        var row = new WrapPanel();
        if (AdminHelper.IsAdmin)
        {
            row.Children.Add(Ui.Badge("ПРАВА АДМИНИСТРАТОРА: ЕСТЬ", "Brush.Success", "Brush.SuccessSoft"));
        }
        else
        {
            var b = Ui.Badge("ПРАВА АДМИНИСТРАТОРА: НЕТ", "Brush.Warn", "Brush.WarnSoft");
            b.Margin = new Thickness(0, 0, 10, 6);
            row.Children.Add(b);
            var restart = Ui.Btn("Перезапустить от имени администратора", (_, _) =>
            {
                if (AdminHelper.RestartElevated()) Host.Close();
            }, "Btn.Secondary", "shield");
            restart.Margin = new Thickness(0, 0, 0, 6);
            row.Children.Add(restart);
        }
        _adminBody.Children.Add(row);
        _adminBody.Children.Add(Ui.Sub("Твики схемы питания, HAGS, приоритета RustClient.exe, Win32PrioritySeparation и отключения алгоритма Нейгла требуют прав администратора. Остальные применяются без них."));
        _backupText.Text = "Последняя резервная копия реестра: " + (TweaksService.GetLatestRegistryBackupDir() ?? "нет");
        var prev = TweaksService.GetLatestRegistryBackupDir();
        if (prev != null)
        {
            // _backupText и _lastResult могли быть удалены из визуального дерева — возвращаем
        }
    }

    public override void OnActivated()
    {
        RefreshStates();
    }

    private void RefreshStates()
    {
        foreach (var (tweak, badgeHolder, button) in _rows)
        {
            bool applied = false;
            try { applied = tweak.IsApplied(); } catch { }
            badgeHolder.Child = applied
                ? Ui.Badge("ПРИМЕНЕНО", "Brush.Success", "Brush.SuccessSoft")
                : tweak.RequiresAdmin && !AdminHelper.IsAdmin
                    ? Ui.Badge("ТРЕБУЮТСЯ ПРАВА АДМИНИСТРАТОРА", "Brush.Warn", "Brush.WarnSoft")
                    : Ui.Badge("НЕ ПРИМЕНЕНО", "Brush.Muted", "Brush.Hover");
            button.Content = applied ? "Применить снова" : "Применить";
            button.Style = Ui.SysStyle(applied ? "Btn.Secondary" : "Btn.Primary");
        }
    }

    private void ApplyTweak(TweaksService.TweakInfo t)
    {
        if (t.RequiresAdmin && !AdminHelper.IsAdmin)
        {
            SetResult($"Твик «{t.Title}» требует прав администратора. Перезапустите SLopti от имени администратора и повторите.", true);
            return;
        }
        string backupDir = TweaksService.BackupRegistryKeys(t);
        var (ok, msg) = t.Apply();
        SetResult(msg, !ok);
        RefreshStates();
        RefreshBackupText();
        Host.SetStatus(msg);
    }

    private void RefreshBackupText()
    {
        var dir = TweaksService.GetLatestRegistryBackupDir();
        _backupText.Text = "Последняя резервная копия реестра: " + (dir ?? "нет");
    }

    private void SetResult(string text, bool error)
    {
        _lastResult.Text = text;
        _lastResult.SetResourceReference(TextBlock.ForegroundProperty, error ? "Brush.Danger" : "Brush.Success");
    }

    private void Rollback()
    {
        if (AdminHelper.IsAdmin == false)
        {
            SetResult("Для импорта веток реестра (HKLM) нужны права администратора. Изменения HKCU будут восстановлены.", false);
        }
        var (ok, msg) = TweaksService.RestoreLatestRegistryBackup();
        SetResult(msg, !ok);
        RefreshStates();
        Host.SetStatus(msg);
    }
}
