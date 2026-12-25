namespace Csharp_Rojko_1;

public partial class Form1 : Form
{
    private const int MinSecondsAllowed = 30;
    private const int MaxSecondsAllowed = 600;

    public Form1()
    {
        InitializeComponent();
        ResetFormFields();
    }

    private void btnAdd_Click(object? sender, EventArgs e)
    {
        var pilotName = txtDriver.Text.Trim();
        if (string.IsNullOrEmpty(pilotName))
        {
            SetStatusMessage("Укажите имя пилота");
            txtDriver.Focus();
            return;
        }

        if (cmbCar.SelectedIndex is < 0 || cmbTrack.SelectedIndex is < 0)
        {
            SetStatusMessage("Нужно выбрать машину и трассу");
            return;
        }

        if (!TryReadLapSeconds(out var lapSeconds))
        {
            return;
        }

        var entry = $"{pilotName} | {cmbCar.Text} | {cmbTrack.Text} | {lapSeconds} с";
        lstResults.Items.Add(entry);
        ResetFormFields();
        SetStatusMessage($"Запись добавлена. Всего: {lstResults.Items.Count}");
    }

    private void btnDelete_Click(object? sender, EventArgs e)
    {
        var selectedIndex = lstResults.SelectedIndex;
        if (selectedIndex < 0)
        {
            SetStatusMessage("Выберите запись для удаления");
            return;
        }

        lstResults.Items.RemoveAt(selectedIndex);
        SetStatusMessage($"Запись удалена. Осталось: {lstResults.Items.Count}");
    }

    private void btnClear_Click(object? sender, EventArgs e)
    {
        ResetFormFields();
        SetStatusMessage("Поля ввода очищены");
    }

    private bool TryReadLapSeconds(out int lapSeconds)
    {
        if (!int.TryParse(txtTime.Text.Trim(), out lapSeconds))
        {
            SetStatusMessage("Введите целое число секунд");
            txtTime.Focus();
            return false;
        }

        if (lapSeconds is < MinSecondsAllowed or > MaxSecondsAllowed)
        {
            SetStatusMessage($"Допустимое время: от {MinSecondsAllowed} до {MaxSecondsAllowed} сек.");
            txtTime.Focus();
            return false;
        }

        return true;
    }

    private void ResetFormFields()
    {
        txtDriver.Clear();
        txtTime.Clear();
        cmbCar.SelectedIndex = 0;
        cmbTrack.SelectedIndex = 0;
        txtDriver.Focus();
    }

    private void SetStatusMessage(string text) => lblStatus.Text = text;
}
