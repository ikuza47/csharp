using System.Diagnostics;

namespace Csharp_Rojko_4;

public partial class Form1 : Form
{
    private readonly RaceTransfer _service = new();
    private readonly BindingSource _gridSource = new();
    private List<RaceResult> _loadedRows = [];
    private CancellationTokenSource? _currentCts;
    private int _clickCounter;

    public Form1()
    {
        InitializeComponent();

        cmbTrack.Items.Clear();
        cmbTrack.Items.Add("Все трассы");
        cmbTrack.Items.AddRange(RaceRules.Tracks);
        cmbTrack.SelectedIndex = 0;

        gridResults.AutoGenerateColumns = false;
        gridResults.ReadOnly = true;
        gridResults.AllowUserToAddRows = false;
        gridResults.MultiSelect = false;
        gridResults.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

        _gridSource.DataSource = _loadedRows;
        gridResults.DataSource = _gridSource;

        lblCount.Text = "Показано: 0. Всего: 0";
        lblPing.Text = "Нажатий: 0";
        lblStatus.Text = "Выберите файл базы данных";
        lblTime.Text = string.Empty;
        btnCancel.Enabled = false;
    }

    private CancellationTokenSource? StartBusyState()
    {
        if (_currentCts is not null)
            return null;

        _currentCts = new CancellationTokenSource();
        ToggleControls(isBusy: true);
        bar.Value = 0;
        bar.Style = ProgressBarStyle.Continuous;
        lblStatus.Text = string.Empty;
        lblTime.Text = string.Empty;
        return _currentCts;
    }

    private void FinishBusyState(Stopwatch timer, string statusText, int barValue)
    {
        timer.Stop();
        _currentCts?.Dispose();
        _currentCts = null;

        bar.Style = ProgressBarStyle.Continuous;
        bar.Value = barValue;
        ToggleControls(isBusy: false);
        lblTime.Text = $"Время: {timer.Elapsed.TotalSeconds:F2} с";
        lblStatus.Text = statusText;
    }

    private void ToggleControls(bool isBusy)
    {
        btnLoad.Enabled = !isBusy;
        btnExport.Enabled = !isBusy;
        btnChoose.Enabled = !isBusy;
        chkSlow.Enabled = !isBusy;
        btnCancel.Enabled = isBusy;
    }

    private IProgress<WorkProgress> CreateProgressReporter(CancellationTokenSource runCts, bool hideZeroTotal)
    {
        return new Progress<WorkProgress>(info =>
        {
            if (_currentCts != runCts || runCts.IsCancellationRequested)
                return;

            bar.Style = info.Total == 0 ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
            if (info.Total > 0)
                bar.Value = Math.Clamp(info.Percent, 0, 100);

            lblStatus.Text = hideZeroTotal && info.Total == 0
                ? info.Stage
                : $"{info.Stage}: {info.Done} из {info.Total}";
        });
    }

    private void UpdateFilteredView()
    {
        var trackFilter = cmbTrack.Text;
        var filtered = string.IsNullOrEmpty(trackFilter) || trackFilter == "Все трассы"
            ? _loadedRows
            : _loadedRows.Where(row => row.Track == trackFilter).ToList();

        _gridSource.DataSource = filtered;
        gridResults.ClearSelection();
        lblCount.Text = $"Показано: {filtered.Count}. Всего: {_loadedRows.Count}";
    }

    private async void btnLoad_Click(object? sender, EventArgs e)
    {
        if (_currentCts is not null)
            return;

        var dbPath = txtSource.Text.Trim();
        if (string.IsNullOrEmpty(dbPath))
        {
            lblStatus.Text = "Укажите путь к файлу базы данных";
            return;
        }

        var useDelay = chkSlow.Checked;
        var runCts = StartBusyState();
        if (runCts is null)
            return;

        var timer = Stopwatch.StartNew();
        var reporter = CreateProgressReporter(runCts, hideZeroTotal: false);

        try
        {
            var rows = await _service.LoadAsync(dbPath, useDelay, reporter, runCts.Token);
            runCts.Token.ThrowIfCancellationRequested();
            _loadedRows = rows;
            UpdateFilteredView();
            FinishBusyState(timer, $"Загружено записей: {rows.Count}", 100);
        }
        catch (OperationCanceledException)
        {
            FinishBusyState(timer, "Загрузка отменена", 0);
        }
        catch (Exception ex)
        {
            FinishBusyState(timer, $"Ошибка: {ex.Message}", 0);
        }
    }

    private async void btnExport_Click(object? sender, EventArgs e)
    {
        if (_currentCts is not null)
            return;

        var dbPath = txtSource.Text.Trim();
        if (string.IsNullOrEmpty(dbPath))
        {
            lblStatus.Text = "Укажите путь к файлу базы данных";
            return;
        }

        using var saveDialog = new SaveFileDialog { Filter = "JSON|*.json" };
        if (saveDialog.ShowDialog() != DialogResult.OK)
        {
            lblStatus.Text = "Экспорт отменён";
            return;
        }

        var useDelay = chkSlow.Checked;
        var runCts = StartBusyState();
        if (runCts is null)
            return;

        var timer = Stopwatch.StartNew();
        var reporter = CreateProgressReporter(runCts, hideZeroTotal: true);

        try
        {
            var count = await _service.ExportAsync(dbPath, saveDialog.FileName, useDelay, reporter, runCts.Token);
            FinishBusyState(timer, $"Экспортировано записей: {count}", 100);
        }
        catch (OperationCanceledException)
        {
            FinishBusyState(timer, "Экспорт отменён", 0);
        }
        catch (Exception ex)
        {
            FinishBusyState(timer, $"Ошибка: {ex.Message}", 0);
        }
    }

    private void btnCancel_Click(object? sender, EventArgs e)
    {
        _currentCts?.Cancel();
        btnCancel.Enabled = false;
        lblStatus.Text = "Выполняется отмена...";
    }

    private void btnPing_Click(object? sender, EventArgs e)
    {
        _clickCounter++;
        lblPing.Text = $"Нажатий: {_clickCounter}";
    }

    private void btnShow_Click(object? sender, EventArgs e) => UpdateFilteredView();

    private void btnChoose_Click(object? sender, EventArgs e)
    {
        using var openDialog = new OpenFileDialog { Filter = "SQLite|*.db" };
        var sampleDir = ResolveSampleDataDirectory();
        if (sampleDir is not null)
            openDialog.InitialDirectory = sampleDir;

        if (openDialog.ShowDialog() == DialogResult.OK)
            txtSource.Text = openDialog.FileName;
    }

    private static string? ResolveSampleDataDirectory()
    {
        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "Данные"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Данные")),
            Path.Combine(Directory.GetCurrentDirectory(), "Данные")
        ];

        return candidates.FirstOrDefault(Directory.Exists);
    }

    private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_currentCts is null)
            return;

        e.Cancel = true;
        _currentCts.Cancel();
        btnCancel.Enabled = false;
        lblStatus.Text = "Дождитесь завершения отмены и повторите закрытие";
    }
}
