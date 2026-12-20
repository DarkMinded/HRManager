namespace HRManager.Application.Commands;

public class CreateEmployeeCommand
{
    public string Name { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }

    public bool IsValid(out List<string> errors)
    {
        errors = [];

        if (string.IsNullOrWhiteSpace(Name))
            errors.Add("Name is required.");

        if (BirthDate > DateTime.Today)
            errors.Add("Birth date cannot be in the future.");

        return errors.Count == 0;
    }
}
