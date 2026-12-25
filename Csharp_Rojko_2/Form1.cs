namespace Csharp_Rojko_2;

public partial class Form1 : Form
{
    private readonly string _databaseFile;
    private readonly RaceRepository _repo;
    private readonly BindingSource _bindingSource = new();
    private List<RaceResult> _records = [];

    public Form1()
    {
        InitializeComponent();

        var localDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RaceLogLab2");
        Directory.CreateDirectory(localDir);

        _databaseFile = Path.Combine(localDir, "racelog.db");
        lblStorage.Text = $"БД: {_databaseFile}";
        _repo = new RaceRepository(_databaseFile);

        SetupDropdowns();
        SetupGrid();
        RefreshFromDb();
    }

    private void SetupDropdowns()
    {
        cmbCar.Items.Clear();
        cmbCar.Items.AddRange(RaceRules.Cars);
        cmbCar.SelectedIndex = 0;

        cmbTrack.Items.Clear();
        cmbTrack.Items.AddRange(RaceRules.Tracks);
        cmbTrack.SelectedIndex = 0;

        cmbTrackFilter.Items.Clear();
        cmbTrackFilter.Items.Add("Все трассы");
        cmbTrackFilter.Items.AddRange(RaceRules.Tracks);
        cmbTrackFilter.SelectedIndex = 0;
    }

    private void SetupGrid()
    {
        gridResults.AutoGenerateColumns = false;
        gridResults.ReadOnly = true;
        gridResults.AllowUserToAddRows = false;
        gridResults.MultiSelect = false;
        gridResults.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

        _bindingSource.DataSource = _records;
        gridResults.DataSource = _bindingSource;
    }

    private void RefreshFromDb()
    {
        _records = _repo.GetAll();
        UpdateGridFilter();
    }

    private void UpdateGridFilter()
    {
        var filtered = RaceQuery.Apply(_records, txtSearch.Text, cmbTrackFilter.Text);
        _bindingSource.DataSource = filtered;
        gridResults.ClearSelection();
        lblStatus.Text = $"Показано: {filtered.Count} из {_records.Count}";
    }

    private void ResetInputs()
    {
        txtDriver.Clear();
        txtSeconds.Clear();
        cmbCar.SelectedIndex = 0;
        cmbTrack.SelectedIndex = 0;
        gridResults.ClearSelection();
        txtDriver.Focus();
    }

    private RaceResult BuildEntryFromForm(long id)
    {
        if (!int.TryParse(txtSeconds.Text.Trim(), out var lapSeconds))
            throw new ArgumentException("Время круга должно быть целым числом");

        return new RaceResult
        {
            Id = id,
            Driver = txtDriver.Text.Trim(),
            Car = cmbCar.Text,
            Track = cmbTrack.Text,
            LapSeconds = lapSeconds
        };
    }

    private RaceResult? GetSelectedRecord()
    {
        if (gridResults.SelectedRows.Count == 0)
            return null;

        return gridResults.CurrentRow?.DataBoundItem as RaceResult;
    }

    private bool IsDatabaseFile(string path) =>
        Path.GetFullPath(path).Equals(Path.GetFullPath(_databaseFile), StringComparison.OrdinalIgnoreCase);

    private void ExportData(bool asJson)
    {
        using var dialog = new SaveFileDialog { Filter = asJson ? "JSON|*.json" : "XML|*.xml" };
        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        if (IsDatabaseFile(dialog.FileName))
        {
            lblStatus.Text = "Нельзя перезаписывать файл базы данных";
            return;
        }

        try
        {
            var snapshot = _repo.GetAll();
            if (asJson)
                RaceTransfer.SaveJson(dialog.FileName, snapshot);
            else
                RaceTransfer.SaveXml(dialog.FileName, snapshot);

            lblStatus.Text = $"Экспортировано записей: {snapshot.Count}";
        }
        catch (Exception ex)
        {
            lblStatus.Text = ex.Message;
        }
    }

    private void ImportData(bool asJson)
    {
        using var dialog = new OpenFileDialog { Filter = asJson ? "JSON|*.json" : "XML|*.xml" };
        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        List<RaceResult> loaded;
        try
        {
            loaded = asJson
                ? RaceTransfer.LoadJson(dialog.FileName)
                : RaceTransfer.LoadXml(dialog.FileName);
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"Ошибка чтения файла: {ex.Message}";
            return;
        }

        try
        {
            RaceRules.ValidateImport(loaded);
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"Некорректные данные: {ex.Message}";
            return;
        }

        var prompt = $"Заменить текущий журнал ({_records.Count}) данными из файла ({loaded.Count})?";
        if (MessageBox.Show(prompt, "Импорт", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            _repo.ReplaceAll(loaded);
            txtSearch.Clear();
            cmbTrackFilter.SelectedIndex = 0;
            RefreshFromDb();
            lblStatus.Text = $"Импортировано записей: {loaded.Count}";
        }
        catch (Exception ex)
        {
            lblStatus.Text = ex.Message;
        }
    }

    private void btnAdd_Click(object? sender, EventArgs e)
    {
        try
        {
            var entry = BuildEntryFromForm(0);
            var createdId = _repo.Add(entry);
            RefreshFromDb();
            ResetInputs();
            lblStatus.Text = $"Добавлена запись Id={createdId}. Всего: {_records.Count}";
        }
        catch (Exception ex)
        {
            lblStatus.Text = ex.Message;
        }
    }

    private void btnUpdate_Click(object? sender, EventArgs e)
    {
        var current = GetSelectedRecord();
        if (current is null)
        {
            lblStatus.Text = "Сначала выберите запись";
            return;
        }

        try
        {
            var updated = BuildEntryFromForm(current.Id);
            _repo.Update(updated);
            RefreshFromDb();
            ResetInputs();
            lblStatus.Text = $"Запись Id={updated.Id} обновлена";
        }
        catch (Exception ex)
        {
            lblStatus.Text = ex.Message;
        }
    }

    private void btnDelete_Click(object? sender, EventArgs e)
    {
        var current = GetSelectedRecord();
        if (current is null)
        {
            lblStatus.Text = "Сначала выберите запись";
            return;
        }

        var confirm = MessageBox.Show(
            $"Удалить запись Id={current.Id} ({current.Driver})?",
            "Удаление",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
            return;

        try
        {
            _repo.Delete(current.Id);
            RefreshFromDb();
            ResetInputs();
            lblStatus.Text = $"Удалено. Осталось записей: {_records.Count}";
        }
        catch (Exception ex)
        {
            lblStatus.Text = ex.Message;
        }
    }

    private void btnClear_Click(object? sender, EventArgs e)
    {
        ResetInputs();
        lblStatus.Text = "Поля очищены";
    }

    private void btnReload_Click(object? sender, EventArgs e) => RefreshFromDb();

    private void btnFilter_Click(object? sender, EventArgs e) => UpdateGridFilter();

    private void btnResetFilter_Click(object? sender, EventArgs e)
    {
        txtSearch.Clear();
        cmbTrackFilter.SelectedIndex = 0;
        UpdateGridFilter();
    }

    private void btnSaveJson_Click(object? sender, EventArgs e) => ExportData(true);

    private void btnSaveXml_Click(object? sender, EventArgs e) => ExportData(false);

    private void btnLoadJson_Click(object? sender, EventArgs e) => ImportData(true);

    private void btnLoadXml_Click(object? sender, EventArgs e) => ImportData(false);

    private void gridResults_SelectionChanged(object? sender, EventArgs e)
    {
        if (GetSelectedRecord() is not RaceResult row)
            return;

        txtDriver.Text = row.Driver;
        cmbCar.Text = row.Car;
        cmbTrack.Text = row.Track;
        txtSeconds.Text = row.LapSeconds.ToString();
    }
}
