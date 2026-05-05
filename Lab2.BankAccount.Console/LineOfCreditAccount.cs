// Этот файл содержит кредитную линию
// Класс показывает, как наследник меняет минимальный баланс и правило перерасхода

namespace Lab2.BankAccount.App;

// Представляет кредитную линию с отрицательным балансом и ежемесячными процентами
//
// Счет открывается с кредитным лимитом. При списании сверх лимита операция принимается,
// но к журналу добавляется комиссия, как требует руководство
public sealed class LineOfCreditAccount : BankAccount
{
    private const decimal MonthlyInterestRate = 0.07m;
    private const decimal OverdraftFee = 20m;

    // Создает кредитную линию с указанным лимитом.
    //
    // creditLimit должен быть положительным. В базовый класс передается отрицательное значение,
    // потому что minimumBalance хранит нижнюю границу допустимого баланса
    public LineOfCreditAccount(string owner, decimal initialBalance, decimal creditLimit)
        : base(owner, initialBalance, -NormalizeCreditLimit(creditLimit))
    {
        CreditLimit = creditLimit;
    }

    // Возвращает кредитный лимит в положительном виде
    public decimal CreditLimit { get; }

    // Возвращает название типа счета для меню и отчетов.
    public override string AccountTypeName => "Кредитная линия";

    // В конце месяца списывает 7% с величины задолженности, если баланс отрицательный
    public override void PerformMonthEndTransactions()
    {
        if (Balance < 0m)
        {
            decimal interest = -Balance * MonthlyInterestRate;
            MakeWithdrawal(interest, DateTime.Now, "Списание ежемесячных процентов по кредиту");
        }
    }

    // Возвращает комиссию при превышении кредитного лимита вместо отклонения операции
    protected override Transaction? CheckWithdrawalLimit(bool isOverdrawn)
    {
        return isOverdrawn
            ? new Transaction(-OverdraftFee, DateTime.Now, "Комиссия за превышение кредитного лимита")
            : default;
    }

    // Проверяет лимит до вызова конструктора базового класса
    private static decimal NormalizeCreditLimit(decimal creditLimit)
    {
        if (creditLimit <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(creditLimit),
                "Кредитный лимит должен быть положительным.");
        }

        return creditLimit;
    }
}
