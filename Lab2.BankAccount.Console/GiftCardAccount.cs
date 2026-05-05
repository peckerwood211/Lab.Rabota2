// Этот файл содержит счет подарочной карты.
// Класс переиспользует поведение BankAccount и добавляет ежемесячное пополнение.

namespace Lab2.BankAccount.App;

// Представляет предоплаченную подарочную карту
//
// Карта используется для оплат как обычный счет без ухода в минус. Если при создании задан
// monthlyDeposit, эта сумма добавляется в конце каждого месяца
public sealed class GiftCardAccount : BankAccount
{
    // Сумма, которая автоматически добавляется при завершении месяца
    private readonly decimal _monthlyDeposit;

    // Создает подарочную карту.
    //
    // monthlyDeposit по умолчанию равен 0, поэтому клиентский код может не указывать его,
    // если автоматическое ежемесячное пополнение не нужно
    public GiftCardAccount(string owner, decimal initialBalance, decimal monthlyDeposit = 0m)
        : base(owner, initialBalance)
    {
        if (monthlyDeposit < 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(monthlyDeposit),
                "Ежемесячное пополнение подарочной карты не может быть отрицательным.");
        }

        _monthlyDeposit = monthlyDeposit;
    }

    // Возвращает название типа счета для меню и отчетов.
    public override string AccountTypeName => "Подарочная карта";

    // Возвращает сумму автоматического пополнения в конце месяца
    public decimal MonthlyDeposit => _monthlyDeposit;

    // Добавляет ежемесячное пополнение, если оно было задано при создании карты
    public override void PerformMonthEndTransactions()
    {
        if (_monthlyDeposit != 0m)
        {
            MakeDeposit(_monthlyDeposit, DateTime.Now, "Ежемесячное пополнение подарочной карты");
        }
    }
}
