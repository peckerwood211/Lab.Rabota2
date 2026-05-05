// Этот файл содержит консольный интерфейс лабораторной работы #2
// Меню позволяет создавать разные типы счетов и проверять полиморфное поведение

using System.Globalization;
using System.Text;

namespace Lab2.BankAccount.App;

// Управляет интерактивным сценарием работы с банковскими счетами
//
// Класс хранит счета, созданные в текущем запуске, выбранный активный счет и состояние
// последней операции. Доменные правила остаются в BankAccount и производных классах
internal sealed class BankAccountApplication
{
    // Хранит все счета, созданные в текущем сеансе программы
    private readonly List<BankAccount> _accounts = new();

    // Указывает на счет, к которому применяются операции пополнения, списания и конца месяца.
    private BankAccount? _selectedAccount;

    // Содержит результат предыдущего действия, который выводится в главном меню
    private string _statusMessage = "Приложение запущено. Создайте счет или выберите существующий.";

    // Определяет цвет строки состояния, чтобы успехи и ошибки различались визуально
    private ConsoleColor _statusColor = ConsoleColor.Gray;

    // Запускает основной цикл меню.
    public void Run()
    {
        bool isRunning = true;

        while (isRunning)
        {
            DrawMainMenu();
            int menuChoice = ReadMenuChoice(0, 10);
            isRunning = ExecuteMenuChoice(menuChoice);
        }

        ClearScreen();
        DrawHeader("Работа завершена");
        Console.WriteLine("Приложение корректно завершило работу.");
    }

    // Отрисовывает главный экран. Перед выводом консоль очищается, поэтому прошлый экран
    // не смешивается с новым состоянием меню.
    private void DrawMainMenu()
    {
        ClearScreen();
        DrawHeader("Программа \"Банковский счет\"");

        Console.WriteLine("Лабораторная работа №2. Создание разных типов счетов.");
        Console.WriteLine($"Всего счетов в памяти: {_accounts.Count}");
        Console.WriteLine();

        if (_selectedAccount is null)
        {
            Console.WriteLine("Активный счет: не выбран.");
        }
        else
        {
            Console.WriteLine($"Активный счет: {_selectedAccount.Number}");
            Console.WriteLine($"Тип: {_selectedAccount.AccountTypeName}");
            Console.WriteLine($"Владелец: {_selectedAccount.Owner}");
            Console.WriteLine($"Баланс: {_selectedAccount.Balance:F2}");
            Console.WriteLine($"Операций: {_selectedAccount.TransactionCount}");
        }

        Console.WriteLine();
        Console.WriteLine("1. Открыть новый счет");
        Console.WriteLine("2. Выбрать активный счет");
        Console.WriteLine("3. Показать сведения об активном счете");
        Console.WriteLine("4. Выполнить пополнение");
        Console.WriteLine("5. Выполнить списание");
        Console.WriteLine("6. Выполнить операции конца месяца для активного счета");
        Console.WriteLine("7. Выполнить операции конца месяца для всех счетов");
        Console.WriteLine("8. Показать историю активного счета");
        Console.WriteLine("9. Показать список всех счетов");
        Console.WriteLine("10. Запустить демонстрацию из методички");
        Console.WriteLine("0. Выход");
        Console.WriteLine();

        WriteStatusLine();
        Console.Write("Выберите пункт меню: ");
    }

    // Считывает пункт меню и не позволяет выйти за заданный диапазон
    private int ReadMenuChoice(int minValue, int maxValue)
    {
        while (true)
        {
            string? input = Console.ReadLine();

            if (int.TryParse(input, out int menuChoice) &&
                menuChoice >= minValue &&
                menuChoice <= maxValue)
            {
                return menuChoice;
            }

            SetStatus($"Неверный пункт меню. Введите число от {minValue} до {maxValue}.", ConsoleColor.Red);
            DrawMainMenu();
        }
    }

    // Выполняет действие, соответствующее выбранному пункту меню
    private bool ExecuteMenuChoice(int menuChoice)
    {
        switch (menuChoice)
        {
            case 1:
                OpenNewAccount();
                return true;
            case 2:
                SelectActiveAccount();
                return true;
            case 3:
                ShowActiveAccountInformation();
                return true;
            case 4:
                MakeDeposit();
                return true;
            case 5:
                MakeWithdrawal();
                return true;
            case 6:
                PerformMonthEndForActiveAccount();
                return true;
            case 7:
                PerformMonthEndForAllAccounts();
                return true;
            case 8:
                ShowActiveAccountHistory();
                return true;
            case 9:
                ShowAllAccounts();
                return true;
            case 10:
                RunRequiredDemonstration();
                return true;
            case 0:
                return false;
            default:
                SetStatus("Получен неподдерживаемый пункт меню.", ConsoleColor.Red);
                return true;
        }
    }

    // Открывает новый счет выбранного пользователем типа
    private void OpenNewAccount()
    {
        int? accountKind = ReadAccountKind();
        if (accountKind is null)
        {
            SetStatus("Открытие счета отменено.", ConsoleColor.Yellow);
            return;
        }

        string? errorMessage = null;

        while (true)
        {
            ClearScreen();
            DrawHeader("Открытие нового счета");
            Console.WriteLine($"Выбранный тип: {GetAccountKindName(accountKind.Value)}");
            Console.WriteLine("Оставьте имя пустым и нажмите Enter, чтобы вернуться в меню.");
            Console.WriteLine();

            if (!string.IsNullOrWhiteSpace(errorMessage))
            {
                WriteColoredLine(errorMessage, ConsoleColor.Red);
                Console.WriteLine();
            }

            Console.Write("Введите имя владельца: ");
            string? owner = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(owner))
            {
                SetStatus("Открытие счета отменено.", ConsoleColor.Yellow);
                return;
            }

            Console.Write("Введите начальный баланс: ");
            string? balanceText = Console.ReadLine();

            if (!TryParseDecimal(balanceText, out decimal initialBalance))
            {
                errorMessage = "Начальный баланс должен быть числом. Допустимы запятая и точка.";
                continue;
            }

            BankAccount? account = CreateAccountFromInput(accountKind.Value, owner, initialBalance, out errorMessage);
            if (account is null)
            {
                continue;
            }

            _accounts.Add(account);
            _selectedAccount = account;

            SetStatus($"Счет {account.Number} открыт и выбран активным.", ConsoleColor.Green);
            ShowMessageScreen(
                "Счет открыт",
                BuildAccountDetails(account));
            return;
        }
    }

    // Считывает тип создаваемого счета
    private int? ReadAccountKind()
    {
        string? errorMessage = null;

        while (true)
        {
            ClearScreen();
            DrawHeader("Выбор типа счета");
            Console.WriteLine("1. Обычный счет");
            Console.WriteLine("2. Счет для начисления процентов");
            Console.WriteLine("3. Кредитная линия");
            Console.WriteLine("4. Подарочная карта");
            Console.WriteLine();
            Console.WriteLine("Нажмите Enter без ввода, чтобы вернуться в меню.");
            Console.WriteLine();

            if (!string.IsNullOrWhiteSpace(errorMessage))
            {
                WriteColoredLine(errorMessage, ConsoleColor.Red);
                Console.WriteLine();
            }

            Console.Write("Выберите тип счета: ");
            string? input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
            {
                return null;
            }

            if (int.TryParse(input, out int accountKind) && accountKind >= 1 && accountKind <= 4)
            {
                return accountKind;
            }

            errorMessage = "Тип счета должен быть числом от 1 до 4.";
        }
    }

    // Создает конкретный тип счета и считывает дополнительные параметры, если они нужны
    private static BankAccount? CreateAccountFromInput(
        int accountKind,
        string owner,
        decimal initialBalance,
        out string? errorMessage)
    {
        errorMessage = null;

        try
        {
            switch (accountKind)
            {
                case 1:
                    return new BankAccount(owner, initialBalance);
                case 2:
                    return new InterestEarningAccount(owner, initialBalance);
                case 3:
                    Console.Write("Введите кредитный лимит: ");
                    if (!TryParseDecimal(Console.ReadLine(), out decimal creditLimit))
                    {
                        errorMessage = "Кредитный лимит должен быть числом.";
                        return null;
                    }

                    return new LineOfCreditAccount(owner, initialBalance, creditLimit);
                case 4:
                    Console.Write("Введите ежемесячное пополнение карты [0]: ");
                    string? monthlyDepositText = Console.ReadLine();
                    decimal monthlyDeposit = 0m;

                    if (!string.IsNullOrWhiteSpace(monthlyDepositText) &&
                        !TryParseDecimal(monthlyDepositText, out monthlyDeposit))
                    {
                        errorMessage = "Ежемесячное пополнение должно быть числом.";
                        return null;
                    }

                    return new GiftCardAccount(owner, initialBalance, monthlyDeposit);
                default:
                    errorMessage = "Получен неизвестный тип счета.";
                    return null;
            }
        }
        catch (Exception exception) when (
            exception is ArgumentException ||
            exception is ArgumentOutOfRangeException ||
            exception is InvalidOperationException)
        {
            errorMessage = exception.Message;
            return null;
        }
    }

    // Позволяет выбрать активный счет из списка уже созданных
    private void SelectActiveAccount()
    {
        if (_accounts.Count == 0)
        {
            SetStatus("Список счетов пуст. Сначала откройте хотя бы один счет.", ConsoleColor.Yellow);
            ShowMessageScreen("Выбор счета невозможен", "В памяти еще нет ни одного счета.");
            return;
        }

        string? errorMessage = null;

        while (true)
        {
            ClearScreen();
            DrawHeader("Выбор активного счета");
            Console.WriteLine(BuildAccountsTable());
            Console.WriteLine("Введите номер строки из первой колонки.");
            Console.WriteLine("Нажмите Enter без ввода, чтобы вернуться в меню.");
            Console.WriteLine();

            if (!string.IsNullOrWhiteSpace(errorMessage))
            {
                WriteColoredLine(errorMessage, ConsoleColor.Red);
                Console.WriteLine();
            }

            Console.Write("Выберите счет: ");
            string? selectionText = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(selectionText))
            {
                SetStatus("Выбор счета отменен.", ConsoleColor.Yellow);
                return;
            }

            if (!int.TryParse(selectionText, out int rowNumber))
            {
                errorMessage = "Номер строки должен быть целым числом.";
                continue;
            }

            if (rowNumber < 1 || rowNumber > _accounts.Count)
            {
                errorMessage = "Указан номер строки вне диапазона списка.";
                continue;
            }

            _selectedAccount = _accounts[rowNumber - 1];
            SetStatus($"Активным выбран счет {_selectedAccount.Number}.", ConsoleColor.Green);
            ShowMessageScreen("Активный счет изменен", BuildAccountDetails(_selectedAccount));
            return;
        }
    }

    // Показывает подробные сведения об активном счете
    private void ShowActiveAccountInformation()
    {
        if (!EnsureSelectedAccount("Просмотр сведений недоступен"))
        {
            return;
        }

        ClearScreen();
        DrawHeader("Сведения об активном счете");
        Console.WriteLine(BuildAccountDetails(_selectedAccount!));
        WaitForReturnToMenu();
    }

    // Выполняет пополнение активного счета.
    private void MakeDeposit()
    {
        if (!EnsureSelectedAccount("Пополнение недоступно"))
        {
            return;
        }

        BankAccount account = _selectedAccount!;
        string? errorMessage = null;

        while (true)
        {
            ClearScreen();
            DrawHeader("Пополнение счета");
            Console.WriteLine(BuildAccountDetails(account));
            Console.WriteLine("Оставьте сумму пустой и нажмите Enter, чтобы вернуться в меню.");
            Console.WriteLine();

            if (!string.IsNullOrWhiteSpace(errorMessage))
            {
                WriteColoredLine(errorMessage, ConsoleColor.Red);
                Console.WriteLine();
            }

            Console.Write("Введите сумму пополнения: ");
            string? amountText = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(amountText))
            {
                SetStatus("Пополнение отменено.", ConsoleColor.Yellow);
                return;
            }

            if (!TryParseDecimal(amountText, out decimal amount))
            {
                errorMessage = "Сумма пополнения должна быть числом. Допустимы запятая и точка.";
                continue;
            }

            Console.Write("Введите пояснение к операции: ");
            string? note = Console.ReadLine();

            try
            {
                account.MakeDeposit(amount, DateTime.Now, note ?? string.Empty);
                SetStatus($"Пополнение на сумму {amount:F2} выполнено.", ConsoleColor.Green);
                ShowMessageScreen("Пополнение выполнено", BuildAccountDetails(account));
                return;
            }
            catch (Exception exception) when (
                exception is ArgumentException ||
                exception is ArgumentOutOfRangeException)
            {
                errorMessage = exception.Message;
            }
        }
    }

    // Выполняет списание с активного счета
    private void MakeWithdrawal()
    {
        if (!EnsureSelectedAccount("Списание недоступно"))
        {
            return;
        }

        BankAccount account = _selectedAccount!;
        string? errorMessage = null;

        while (true)
        {
            ClearScreen();
            DrawHeader("Списание со счета");
            Console.WriteLine(BuildAccountDetails(account));
            Console.WriteLine("Оставьте сумму пустой и нажмите Enter, чтобы вернуться в меню.");
            Console.WriteLine();

            if (!string.IsNullOrWhiteSpace(errorMessage))
            {
                WriteColoredLine(errorMessage, ConsoleColor.Red);
                Console.WriteLine();
            }

            Console.Write("Введите сумму списания: ");
            string? amountText = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(amountText))
            {
                SetStatus("Списание отменено.", ConsoleColor.Yellow);
                return;
            }

            if (!TryParseDecimal(amountText, out decimal amount))
            {
                errorMessage = "Сумма списания должна быть числом. Допустимы запятая и точка.";
                continue;
            }

            Console.Write("Введите пояснение к операции: ");
            string? note = Console.ReadLine();

            try
            {
                account.MakeWithdrawal(amount, DateTime.Now, note ?? string.Empty);
                SetStatus($"Списание на сумму {amount:F2} выполнено.", ConsoleColor.Green);
                ShowMessageScreen("Списание выполнено", BuildAccountDetails(account));
                return;
            }
            catch (Exception exception) when (
                exception is ArgumentException ||
                exception is ArgumentOutOfRangeException ||
                exception is InvalidOperationException)
            {
                errorMessage = exception.Message;
            }
        }
    }

    // Выполняет полиморфные операции конца месяца для активного счета
    private void PerformMonthEndForActiveAccount()
    {
        if (!EnsureSelectedAccount("Операции конца месяца недоступны"))
        {
            return;
        }

        BankAccount account = _selectedAccount!;
        int transactionCountBefore = account.TransactionCount;

        account.PerformMonthEndTransactions();

        int addedTransactions = account.TransactionCount - transactionCountBefore;
        SetStatus(
            $"Операции конца месяца выполнены. Добавлено операций: {addedTransactions}.",
            ConsoleColor.Green);
        ShowMessageScreen("Операции конца месяца", BuildMonthEndResult(account, addedTransactions));
    }

    // Выполняет операции конца месяца для всех счетов через общий тип BankAccount
    private void PerformMonthEndForAllAccounts()
    {
        if (_accounts.Count == 0)
        {
            SetStatus("Операции конца месяца недоступны: список счетов пуст.", ConsoleColor.Yellow);
            ShowMessageScreen("Нет счетов", "Сначала откройте хотя бы один счет.");
            return;
        }

        StringBuilder report = new();
        int totalAddedTransactions = 0;

        foreach (BankAccount account in _accounts)
        {
            int transactionCountBefore = account.TransactionCount;
            account.PerformMonthEndTransactions();
            int addedTransactions = account.TransactionCount - transactionCountBefore;
            totalAddedTransactions += addedTransactions;

            report.AppendLine(BuildMonthEndResult(account, addedTransactions));
            report.AppendLine();
        }

        SetStatus(
            $"Операции конца месяца выполнены для всех счетов. Добавлено операций: {totalAddedTransactions}.",
            ConsoleColor.Green);
        ShowMessageScreen("Операции конца месяца для всех счетов", report.ToString());
    }

    // Показывает историю активного счета
    private void ShowActiveAccountHistory()
    {
        if (!EnsureSelectedAccount("Просмотр истории недоступен"))
        {
            return;
        }

        ClearScreen();
        DrawHeader("История активного счета");
        Console.WriteLine(_selectedAccount!.GetAccountHistory());
        WaitForReturnToMenu();
    }

    // Показывает список всех счетов, созданных в текущем сеансе
    private void ShowAllAccounts()
    {
        ClearScreen();
        DrawHeader("Список всех счетов");

        if (_accounts.Count == 0)
        {
            Console.WriteLine("Счета еще не созданы.");
        }
        else
        {
            Console.WriteLine(BuildAccountsTable());
        }

        WaitForReturnToMenu();
    }

    // Запускает демонстрационный сценарий
    //
    // Метод специально создает все три производных типа и вызывает PerformMonthEndTransactions,
    // чтобы было видно различное поведение одного virtual-метода
    private void RunRequiredDemonstration()
    {
        StringBuilder report = new();

        GiftCardAccount giftCard = new("gift card", 100m, 50m);
        giftCard.MakeWithdrawal(20m, DateTime.Now, "get expensive coffee");
        giftCard.MakeWithdrawal(50m, DateTime.Now, "buy groceries");
        giftCard.PerformMonthEndTransactions();
        giftCard.MakeDeposit(27.50m, DateTime.Now, "add some additional spending money");

        report.AppendLine("Подарочная карта");
        report.AppendLine(giftCard.GetAccountHistory());
        report.AppendLine();

        InterestEarningAccount savings = new("savings account", 10000m);
        savings.MakeDeposit(750m, DateTime.Now, "save some money");
        savings.MakeDeposit(1250m, DateTime.Now, "Add more savings");
        savings.MakeWithdrawal(250m, DateTime.Now, "Needed to pay monthly bills");
        savings.PerformMonthEndTransactions();

        report.AppendLine("Счет для начисления процентов");
        report.AppendLine(savings.GetAccountHistory());
        report.AppendLine();

        LineOfCreditAccount lineOfCredit = new("line of credit", 0m, 2000m);
        lineOfCredit.MakeWithdrawal(1000m, DateTime.Now, "Take out monthly advance");
        lineOfCredit.MakeDeposit(50m, DateTime.Now, "Pay back small amount");
        lineOfCredit.MakeWithdrawal(5000m, DateTime.Now, "Emergency funds for repairs");
        lineOfCredit.MakeDeposit(150m, DateTime.Now, "Partial restoration on repairs");
        lineOfCredit.PerformMonthEndTransactions();

        report.AppendLine("Кредитная линия");
        report.AppendLine(lineOfCredit.GetAccountHistory());

        SetStatus("Демонстрация из методички выполнена.", ConsoleColor.Green);
        ShowMessageScreen("Демонстрация требований ЛР2", report.ToString());
    }

    // Проверяет, что активный счет выбран.
    private bool EnsureSelectedAccount(string title)
    {
        if (_selectedAccount is not null)
        {
            return true;
        }

        SetStatus("Сначала выберите активный счет.", ConsoleColor.Yellow);
        ShowMessageScreen(title, "Для выполнения этой операции необходимо выбрать активный счет.");
        return false;
    }

    // Формирует подробные сведения о счете.
    private static string BuildAccountDetails(BankAccount account)
    {
        StringBuilder details = new();

        details.AppendLine($"Номер счета: {account.Number}");
        details.AppendLine($"Тип счета: {account.AccountTypeName}");
        details.AppendLine($"Владелец: {account.Owner}");
        details.AppendLine($"Текущий баланс: {account.Balance:F2}");
        details.AppendLine($"Количество операций: {account.TransactionCount}");

        if (account is LineOfCreditAccount lineOfCreditAccount)
        {
            details.AppendLine($"Кредитный лимит: {lineOfCreditAccount.CreditLimit:F2}");
        }
        else if (account is GiftCardAccount giftCardAccount)
        {
            details.AppendLine($"Ежемесячное пополнение: {giftCardAccount.MonthlyDeposit:F2}");
        }

        return details.ToString();
    }

    // Формирует краткий отчет о результате операций конца месяца
    private static string BuildMonthEndResult(BankAccount account, int addedTransactions)
    {
        return
            $"Счет: {account.Number}{Environment.NewLine}" +
            $"Тип: {account.AccountTypeName}{Environment.NewLine}" +
            $"Владелец: {account.Owner}{Environment.NewLine}" +
            $"Добавлено операций: {addedTransactions}{Environment.NewLine}" +
            $"Текущий баланс: {account.Balance:F2}";
    }

    // Формирует табличное представление списка счетов
    private string BuildAccountsTable()
    {
        StringBuilder table = new();

        table.AppendLine("№  Активный  Тип счета                 Номер счета   Владелец                  Баланс      Операций");
        table.AppendLine(new string('-', 96));

        for (int index = 0; index < _accounts.Count; index++)
        {
            BankAccount account = _accounts[index];
            string isSelectedMarker = ReferenceEquals(account, _selectedAccount) ? "Да" : "Нет";

            table.AppendLine(
                $"{index + 1,2}  " +
                $"{isSelectedMarker,-8}  " +
                $"{TruncateForTable(account.AccountTypeName, 23),-23}  " +
                $"{account.Number,-11}  " +
                $"{TruncateForTable(account.Owner, 24),-24}  " +
                $"{account.Balance,10:F2}  " +
                $"{account.TransactionCount,8}");
        }

        return table.ToString();
    }

    // Возвращает название типа счета по номеру пункта
    private static string GetAccountKindName(int accountKind)
    {
        return accountKind switch
        {
            1 => "Обычный счет",
            2 => "Счет для начисления процентов",
            3 => "Кредитная линия",
            4 => "Подарочная карта",
            _ => "Неизвестный тип счета"
        };
    }

    // Ограничивает длину строки в таблице, чтобы длинные имена не разрушали выравнивание
    private static string TruncateForTable(string value, int maxLength)
    {
        if (value.Length <= maxLength)
        {
            return value;
        }

        return value[..(maxLength - 3)] + "...";
    }

    // Пытается разобрать денежную величину. Метод принимает и запятую, и точку
    private static bool TryParseDecimal(string? text, out decimal value)
    {
        value = 0m;

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string normalizedText = text.Trim().Replace(',', '.');

        return decimal.TryParse(
            normalizedText,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out value);
    }

    // Показывает экран результата отдельным сообщением
    private void ShowMessageScreen(string title, string message)
    {
        ClearScreen();
        DrawHeader(title);
        Console.WriteLine(message);
        WaitForReturnToMenu();
    }

    // Обновляет строку состояния для главного меню
    private void SetStatus(string message, ConsoleColor color)
    {
        _statusMessage = message;
        _statusColor = color;
    }

    // Выводит строку состояния в цвете последней операции
    private void WriteStatusLine()
    {
        Console.Write("Статус: ");

        ConsoleColor previousColor = Console.ForegroundColor;
        Console.ForegroundColor = _statusColor;
        Console.WriteLine(_statusMessage);
        Console.ForegroundColor = previousColor;
    }

    // Рисует заголовок экрана в едином стиле
    private static void DrawHeader(string title)
    {
        ConsoleColor previousColor = Console.ForegroundColor;

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(new string('=', 96));
        Console.WriteLine(title);
        Console.WriteLine(new string('=', 96));
        Console.ForegroundColor = previousColor;
        Console.WriteLine();
    }

    private static void ClearScreen()
    {
        try
        {
            Console.Clear();
        }
        catch (IOException)
        {
            Console.WriteLine();
            Console.WriteLine(new string('-', 96));
            Console.WriteLine();
        }
    }

    // Выводит одну строку выбранным цветом и восстанавливает предыдущий цвет консоли
    private static void WriteColoredLine(string text, ConsoleColor color)
    {
        ConsoleColor previousColor = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.WriteLine(text);
        Console.ForegroundColor = previousColor;
    }

    // Приостанавливает экран до нажатия Enter
    private static void WaitForReturnToMenu()
    {
        Console.WriteLine();
        Console.Write("Нажмите Enter для возврата в меню...");
        Console.ReadLine();
    }
}
