using System.Diagnostics.CodeAnalysis;
namespace HRManager.Domain.Entities;

public class BaseSalary : Entity
{
    [ExcludeFromCodeCoverage]
    private BaseSalary()
    {
    }

    public BaseSalary(Guid employeeId, Guid contractId, decimal money)
    {
        if (employeeId == Guid.Empty)
            throw new ArgumentException("Employee identifier is required.", nameof(employeeId));

        if (contractId == Guid.Empty)
            throw new ArgumentException("Contract identifier is required.", nameof(contractId));

        ChangeMoney(money);
        EmployeeId = employeeId;
        ContractId = contractId;
    }

    public decimal Money { get; private set; }

    public Guid EmployeeId { get; private set; }
    public Employee Employee { get; private set; } = null!;
    public Guid ContractId { get; private set; }
    public Contract Contract { get; private set; } = null!;

    public void ChangeMoney(decimal money)
    {
        if (money < 0)
            throw new ArgumentOutOfRangeException(nameof(money), "Salary cannot be negative.");

        Money = money;
    }
}
