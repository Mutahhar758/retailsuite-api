namespace Retailer.Domain.Common.Enums;

public enum OrderStatus
{
    Draft = 0,
    Approved = 1,
    PartiallyFulfilled = 2,
    Completed = 3,
    Closed = 4,
    Cancelled = 5
}

public enum JobOrderStatus
{
    Draft = 0,
    Approved = 1,
    InProgress = 2,
    OnHold = 3,
    Completed = 4,
    Closed = 5,
    Cancelled = 6
}

public enum JobOrderPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Urgent = 3
}
