namespace Inventory.SharedKernel;

public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    BusinessRule,
    PreconditionFailed,
    PreconditionRequired,
}
