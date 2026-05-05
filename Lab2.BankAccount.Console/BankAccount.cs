// Этот файл содержит базовый тип BankAccount.
// Класс хранит общие правила банковского счета и предоставляет точки расширения для наследников.

using System.Text;

namespace Lab2.BankAccount.App;

// Представляет общий банковский счет, от которого наследуются специализированные типы счетов
//
// BankAccount инкапсулирует владельца, уникальный номер, минимальный баланс и журнал операций
// Производные классы переопределяют операции конца месяца и реакцию на превышение лимита
// списания, не дублируя базовый код пополнений, списаний и отчета по истории
public class BankAccount
{
    // Определяет первый номер счета в текущем запуске приложения
    private const long FirstAccountNumber = 1234567890L;

    // Используется как стандартное пояснение для первой операции по счету
    private const string InitialBalanceNote = "Начальный баланс";

    // Хранит следующий свободный номер. Поле статическое, потому что номера должны быть
    // уникальными для всех типов счетов, созданных в одном запуске программы.
    private static long s_nextAccountNumber = FirstAccountNumber;

    // Минимальный разрешенный баланс. Для обычных счетов это 0, для кредитной линии
    // отрицательное значение, равное кредитному лимиту со знаком минус
    private readonly decimal _minimumBalance;

    // Хранит имя владельца и позволяет централизованно проверять значение в сеттере Owner
    private string _owner = string.Empty;

    // Хранит полный журнал операций. Баланс намеренно вычисляется по журналу, чтобы история
    // оставалась единственным источником истины
    private readonly List<Transaction> _allTransactions = new();

    // Открывает счет с минимальным балансом 0.
    //
    // Этот конструктор оставлен для обычных счетов и наследников, которым не нужен кредитный
    // лимит. Он использует цепочку конструкторов, чтобы логика инициализации была в одном месте
    public BankAccount(string owner, decimal initialBalance)
        : this(owner, initialBalance, 0m)
    {
    }

    // Открывает счет с заданным минимальным балансом.
    //
    // owner не должен быть пустым. initialBalance может быть равен 0, что нужно для кредитной
    // линии из задания. minimumBalance задает нижнюю границу баланса для базовой проверки.
    public BankAccount(string owner, decimal initialBalance, decimal minimumBalance)
    {
        if (initialBalance < minimumBalance)
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialBalance),
                "Начальный баланс не должен быть меньше минимального разрешенного баланса.");
        }

        Owner = owner;
        Number = GenerateAccountNumber();
        _minimumBalance = minimumBalance;

        if (initialBalance > 0m)
        {
            MakeDeposit(initialBalance, DateTime.Now, InitialBalanceNote);
        }
        else if (initialBalance < 0m)
        {
            AddTransaction(initialBalance, DateTime.Now, "Начальная задолженность");
        }
    }

    // Возвращает уникальный 10-значный номер, присвоенный счету при создании
    public string Number { get; }

    // Возвращает название типа счета для меню и отчетов
    public virtual string AccountTypeName => "Обычный счет";

    // Возвращает имя владельца счета.
    //
    // При изменении свойства значение проверяется на пустую строку, чтобы объект не переходил
    // в некорректное состояние.
    public string Owner
    {
        get => _owner;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(
                    "Имя владельца счета не должно быть пустым.",
                    nameof(value));
            }

            _owner = value.Trim();
        }
    }

    // Возвращает количество операций, зарегистрированных по счету
    public int TransactionCount => _allTransactions.Count;

    // Вычисляет текущий баланс суммированием всех записей журнала
    //
    // Сложность свойства линейная относительно количества транзакций
    public decimal Balance
    {
        get
        {
            decimal balance = 0m;

            foreach (Transaction transaction in _allTransactions)
            {
                balance += transaction.Amount;
            }

            return balance;
        }
    }

    // Регистрирует пополнение счета.
    //
    // amount должен быть больше 0. date записывается в историю без преобразования
    // note должен быть непустым пояснением к операции
    public void MakeDeposit(decimal amount, DateTime date, string note)
    {
        EnsurePositiveAmount(
            amount,
            nameof(amount),
            "Сумма пополнения должна быть положительной.");

        AddTransaction(amount, date, note);
    }

    // Регистрирует списание со счета.
    //
    // Базовая реализация запрещает списание ниже minimumBalance. Производные классы могут
    // изменить это поведение через CheckWithdrawalLimit, не переписывая весь алгоритм списания
    public void MakeWithdrawal(decimal amount, DateTime date, string note)
    {
        EnsurePositiveAmount(
            amount,
            nameof(amount),
            "Сумма списания должна быть положительной.");

        Transaction? overdraftTransaction = CheckWithdrawalLimit(Balance - amount < _minimumBalance);
        Transaction withdrawal = new(-amount, date, note);

        _allTransactions.Add(withdrawal);

        if (overdraftTransaction is not null)
        {
            _allTransactions.Add(overdraftTransaction);
        }
    }

    // Выполняет действия, которые должны произойти в конце месяца
    //
    // Базовый счет не имеет специальных операций. Производные классы переопределяют метод
    // для начисления процентов, списания процентов или ежемесячного пополнения
    public virtual void PerformMonthEndTransactions()
    {
    }

    // Формирует многострочный отчет по всем операциям счета
    //
    // Метод пересчитывает баланс после каждой записи, поэтому в таблице видно состояние счета
    // сразу после конкретной операции
    public string GetAccountHistory()
    {
        StringBuilder report = new();
        decimal runningBalance = 0m;

        report.AppendLine($"Счет: {Number}");
        report.AppendLine($"Тип: {AccountTypeName}");
        report.AppendLine($"Владелец: {Owner}");
        report.AppendLine();
        report.AppendLine("Дата и время         Сумма         Баланс        Описание");
        report.AppendLine(new string('-', 72));

        foreach (Transaction transaction in _allTransactions)
        {
            runningBalance += transaction.Amount;

            report.AppendLine(
                $"{transaction.Date:dd.MM.yyyy HH:mm}  " +
                $"{transaction.Amount,12:F2}  " +
                $"{runningBalance,12:F2}  " +
                $"{transaction.Notes}");
        }

        return report.ToString();
    }

    // Возвращает строку с краткими сведениями о счете для списков в меню
    public override string ToString()
    {
        return $"{Number} | {AccountTypeName} | {Owner} | Баланс: {Balance:F2} | Операций: {TransactionCount}";
    }

    // Определяет поведение при попытке выйти за минимальный баланс
    //
    // Метод protected, потому что он является частью механизма наследования, а не публичного
    // интерфейса приложения. Базовый счет отклоняет операцию, кредитная линия добавляет комиссию
    protected virtual Transaction? CheckWithdrawalLimit(bool isOverdrawn)
    {
        if (isOverdrawn)
        {
            throw new InvalidOperationException(
                "Списание отклонено: операция нарушает минимально допустимый баланс счета.");
        }

        return default;
    }

    // Добавляет новую запись в журнал. Метод объединяет создание Transaction и запись в список
    protected void AddTransaction(decimal amount, DateTime date, string note)
    {
        Transaction transaction = new(amount, date, note);
        _allTransactions.Add(transaction);
    }

    // Проверяет, что денежная величина больше нуля
    private static void EnsurePositiveAmount(decimal amount, string parameterName, string errorMessage)
    {
        if (amount <= 0m)
        {
            throw new ArgumentOutOfRangeException(parameterName, errorMessage);
        }
    }

    // Генерирует очередной 10-значный номер счета
    private static string GenerateAccountNumber()
    {
        const long maxTenDigitNumber = 9999999999L;

        if (s_nextAccountNumber > maxTenDigitNumber)
        {
            throw new InvalidOperationException(
                "Создание новых счетов невозможно: диапазон 10-значных номеров исчерпан.");
        }

        long accountNumber = s_nextAccountNumber;
        s_nextAccountNumber++;

        return accountNumber.ToString("D10");
    }
}
