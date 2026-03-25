namespace SportClub.Backend.Models;

public enum PackageStatus
{
    Discontinued = 0,
    OnSale = 1
}

public enum PackageType
{
    Independent = 0,
    WithAssignedPt = 1
}

public enum ScheduleStatus
{
    Draft = 0,
    ReadyForCheckIn = 1,
    CheckingIn = 2,
    CheckedOut = 3,
    Closed = 4,
    Voided = 5
}

public enum ScheduleMemberStatus
{
    Booked = 0,
    CheckedIn = 1,
    CheckedOut = 2,
    Absent = 3,
    Cancelled = 4
}

public enum PaymentStatus
{
    Pending = 0,
    Processing = 1,
    Paid = 2,
    Failed = 3,
    Cancelled = 4,
    RefundPending = 5,
    Refunded = 6
}

public enum PaymentMethod
{
    Cash = 0,
    Transfer = 1,
    Card = 2,
    EWallet = 3
}

public enum MemberPackageStatus
{
    PendingActivation = 0,
    Active = 1,
    Paused = 2,
    Completed = 3,
    Expired = 4,
    Cancelled = 5,
    Refunded = 6
}

public enum PaymentTransactionDirection
{
    In = 0,
    Out = 1
}

public enum PaymentTransactionStatus
{
    Initiated = 0,
    Success = 1,
    Failed = 2
}

public enum PayrollStatus
{
    Draft = 0,
    Confirmed = 1,
    Paid = 2
}
