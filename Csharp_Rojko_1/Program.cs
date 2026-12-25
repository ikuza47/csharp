namespace Csharp_Rojko_1;

static class Program
{
    /// <summary>
    ///  Главная точка входа для приложения.
    /// </summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new Form1());
    }
}
