namespace GatherUp.Core.Exceptions
{
    // רשומה לא קיימת
    public class NotFoundException : Exception
    {
        public NotFoundException(string entityName, int id)
            : base($"{entityName} with id {id} was not found.") { }
    }

    // ניסיון עריכה/מחיקה של קבלה נעולה
    public class LockedReceiptException : Exception
    {
        public LockedReceiptException()
            : base("A receipt cannot be edited or deleted after creation.") { }
    }

    // קלט לא תקין מהלקוח
    public class ValidationException : Exception
    {
        public ValidationException(string message) : base(message) { }
    }

    // גישה לא מורשית לאירוע ספציפי
    public class ForbiddenException : Exception
    {
        public ForbiddenException(string message) : base(message) { }
    }

    // ניסיון כניסה עם פרטים שגויים
    public class UnauthorizedException : Exception
    {
        public UnauthorizedException() : base("Invalid email or password.") { }
    }
}
