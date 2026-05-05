// Этот файл содержит точку входа консольного приложения лабораторной работы #2
// Основная логика вынесена в BankAccountApplication, чтобы Main оставался коротким

using System.Text;

namespace Lab2.BankAccount.App;

internal static class Program
{
    // Запускает интерактивное меню приложения.
    //
    // Консоль переводится в UTF-8, чтобы русские сообщения и таблицы отображались
    // одинаково при запуске из Visual Studio 2022 и обычного терминала.
    private static void Main()
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;

        BankAccountApplication application = new();
        application.Run();
    }
}
