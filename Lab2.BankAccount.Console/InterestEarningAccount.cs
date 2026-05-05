// Этот файл содержит счет с начислением процентов в конце месяца
// Класс демонстрирует наследование от BankAccount и переопределение virtual-метода

namespace Lab2.BankAccount.App;

// Представляет счет, который начисляет 2% от текущего баланса в конце месяца
//
// По примеру из методички процент добавляется только при балансе больше 500. Остальные
// операции счета выполняются базовым классом BankAccount
public sealed class InterestEarningAccount : BankAccount
{
    private const decimal InterestRate = 0.02m;
    private const decimal MinimumBalanceForInterest = 500m;

    // Создает счет для начисления процентов
    public InterestEarningAccount(string owner, decimal initialBalance)
        : base(owner, initialBalance)
    {
    }

    // Возвращает название типа счета для меню и отчетов
    public override string AccountTypeName => "Счет с процентами";

    // Начисляет 2% от баланса в конце месяца, если баланс превышает порог
    public override void PerformMonthEndTransactions()
    {
        if (Balance > MinimumBalanceForInterest)
        {
            decimal interest = Balance * InterestRate;
            MakeDeposit(interest, DateTime.Now, "Начисление ежемесячных процентов");
        }
    }
}
