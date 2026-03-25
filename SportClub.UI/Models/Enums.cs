namespace SportClub.UI.Models
{
    public enum UserRole
    {
        Admin,
        Receptionist
    }

    public enum PackageStatus
    {
        Discontinued = 0,
        OnSale = 1
    }

    public enum PackageType
    {
        Independent,
        WithAssignedPt
    }

    public enum ScheduleStatus
    {
        Draft,
        ReadyForCheckIn,
        CheckingIn,
        CheckedOut,
        Closed,
        Voided
    }

    public enum ScheduleMemberStatus
    {
        Booked,
        CheckedIn,
        CheckedOut,
        Absent,
        Cancelled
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
}

